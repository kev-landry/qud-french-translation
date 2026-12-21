[CmdletBinding()]
param(
  [string]$ProjectRoot = ''
)

$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($ProjectRoot)) {
  $ProjectRoot = Split-Path -Parent $PSScriptRoot
}
$errors = [System.Collections.Generic.List[string]]::new()

$manifestPath = Join-Path $ProjectRoot 'manifest.json'
$languagesPath = Join-Path $ProjectRoot 'languages\languages.xml'
$translationRoot = Join-Path $ProjectRoot 'languages\lang-fr'
$historyPath = Join-Path $translationRoot 'HistorySpice.jsonc'
$runtimeSourcePath = Join-Path $translationRoot 'CODE\FrenchRuntimePostprocessor.cs'
$runtimePatternsPath = Join-Path $translationRoot 'COQFR\Patterns.json'
$runtimeBootstrapPath = Join-Path $translationRoot 'COQFR\Bootstrap.cs'
$runtimeAssemblyPath = Join-Path $translationRoot 'COQFR\COQFR.dll'
$tokenRulesPath = Join-Path $PSScriptRoot 'token-equivalences.json'

# Token differences a translation may have with its English source: same rules and
# same file as tools/token_equivalence.py (T1 in tools/check_tables.py).
$tokenRules = Get-Content -LiteralPath $tokenRulesPath -Raw -Encoding UTF8 | ConvertFrom-Json

function Test-TokenKey([string]$Name, [object[]]$Keys) {
  $segments = $Name.Split('.')
  foreach ($key in $Keys) {
    $keySegments = ([string]$key).Split('.')
    if ($segments.Count -lt $keySegments.Count) { continue }
    $tail = @($segments[($segments.Count - $keySegments.Count)..($segments.Count - 1)])
    if ($tail[0].Length -gt 0) { $tail[0] = $tail[0].Substring(0, 1).ToLowerInvariant() + $tail[0].Substring(1) }
    if (($tail -join '.') -ceq ($keySegments -join '.')) { return $true }
  }
  return $false
}

function Split-Token([string]$Token) {
  $body = $Token.Substring(1, $Token.Length - 2)
  $end = $body.IndexOfAny([char[]]':#|')
  if ($end -lt 0) { $end = $body.Length }
  $segments = @([regex]::Matches($body.Substring($end), '[:#|][^:#|]*') | ForEach-Object Value)
  return @{ Name = $body.Substring(0, $end); Segments = $segments }
}

function Test-FrenchOnlyToken([string]$Token) {
  return Test-TokenKey (Split-Token $Token).Name $tokenRules.french_only
}

function Get-CanonicalToken([string]$Token) {
  $parts = Split-Token $Token
  $segments = [System.Collections.Generic.List[string]]::new()
  foreach ($segment in $parts.Segments) { $segments.Add($segment) }
  # The token's own parameters: those before any post-processor.
  $own = [System.Collections.Generic.List[int]]::new()
  for ($i = 0; $i -lt $segments.Count; $i++) {
    if ($segments[$i][0] -eq '|') { break }
    if ($segments[$i][0] -eq ':') { $own.Add($i) }
  }
  if ((Test-TokenKey $parts.Name $tokenRules.free_parameters) -and -not (Test-TokenKey $parts.Name $tokenRules.not_free)) {
    foreach ($i in $own) {
      if ($segments[$i].Substring(1) -cnotin $tokenRules.flags) { $segments[$i] = ':*' }
    }
  }
  elseif ((Test-TokenKey $parts.Name $tokenRules.possessive_forms.keys) -and $own.Count -eq 1 `
      -and $segments[$own[0]].Substring(1) -cin $tokenRules.possessive_forms.forms) {
    $segments.RemoveAt($own[0])
  }
  return '=' + $parts.Name + ($segments -join '') + '='
}

try {
  $manifest = Get-Content -LiteralPath $manifestPath -Raw -Encoding UTF8 | ConvertFrom-Json
  foreach ($field in @('id', 'title', 'version', 'author')) {
    if (-not $manifest.$field) {
      $errors.Add("manifest.json : champ obligatoire manquant : $field")
    }
  }
}
catch {
  $errors.Add("manifest.json invalide : $($_.Exception.Message)")
}

try {
  [xml]$languages = Get-Content -LiteralPath $languagesPath -Raw -Encoding UTF8
  $french = $languages.languages.lang | Where-Object { $_.Code -eq 'fr' }
  if (-not $french) {
    $errors.Add("languages.xml : la langue fr n’est pas déclarée")
  }
}
catch {
  $errors.Add("languages.xml invalide : $($_.Exception.Message)")
}

$xmlFiles = Get-ChildItem -LiteralPath $translationRoot -Filter '*.xml' -File
if (-not $xmlFiles) {
  $errors.Add('Aucun fichier de traduction *.fr.xml trouvé')
}

foreach ($file in $xmlFiles) {
  if ($file.Name -notmatch '\.fr\.xml$') {
    $errors.Add("$($file.Name) : le nom doit se terminer par .fr.xml")
  }

  try {
    [xml]$document = Get-Content -LiteralPath $file.FullName -Raw -Encoding UTF8
    $root = $document.DocumentElement
    if ($root.GetAttribute('Lang') -ne 'fr') {
      $errors.Add("$($file.Name) : la racine doit contenir Lang=`"fr`"")
    }

    if ($document.OuterXml.Contains('▶')) {
      $errors.Add("$($file.Name) : contient encore le marqueur ▶ d’un modèle non traduit")
    }

    if ($root.Name -eq 'strings') {
      $frenchPostProcessor = [regex]'\|(?:de|au)(?=[|=])'
      foreach ($node in $root.SelectNodes('string')) {
        $source = $node.GetAttribute('ID')
        $translation = if ($node.HasAttribute('Value')) { $node.GetAttribute('Value') } else { $node.InnerText }
        $sourceTokens = [regex]::Matches($source, '(?<!=)=[A-Za-z^][^=]*?=(?!=)') | ForEach-Object { Get-CanonicalToken $_.Value } | Sort-Object -Unique
        # One French post-processor, |de or |au, may be added to a token: =object.the.name|de=.
        # Translated verb and plural parameters are allowed, see token-equivalences.json.
        # Same rules as T1 in tools/check_tables.py.
        $translatedTokens = [regex]::Matches($translation, '(?<!=)=[A-Za-z^][^=]*?=(?!=)') |
          Where-Object { -not (Test-FrenchOnlyToken $_.Value) } |
          ForEach-Object { Get-CanonicalToken $frenchPostProcessor.Replace($_.Value, '', 1) } | Sort-Object -Unique
        foreach ($token in $sourceTokens) {
          if ($token -notin $translatedTokens) {
            $errors.Add("$($file.Name) : jeton $token absent de la traduction de '$source'")
          }
        }
      }
    }
  }
  catch {
    $errors.Add("$($file.Name) invalide : $($_.Exception.Message)")
  }
}

try {
  $history = Get-Content -LiteralPath $historyPath -Raw -Encoding UTF8 | ConvertFrom-Json
  if (-not $history.spice) {
    $errors.Add('HistorySpice.jsonc : racine spice manquante')
  }
}
catch {
  $errors.Add("HistorySpice.jsonc invalide : $($_.Exception.Message)")
}

if (-not (Test-Path -LiteralPath $runtimeSourcePath -PathType Leaf)) {
  $errors.Add('CODE\FrenchRuntimePostprocessor.cs : post-traitement dynamique manquant')
}
if (-not (Test-Path -LiteralPath $runtimeBootstrapPath -PathType Leaf)) {
  $errors.Add('COQFR\Bootstrap.cs : chargeur dynamique manquant')
}
if (-not (Test-Path -LiteralPath $runtimeAssemblyPath -PathType Leaf)) {
  $errors.Add('COQFR\COQFR.dll : composant dynamique non compilé')
}

try {
  $runtimePatterns = Get-Content -LiteralPath $runtimePatternsPath -Raw -Encoding UTF8 | ConvertFrom-Json
  if ($runtimePatterns.version -ne 1) {
    $errors.Add('COQFR\Patterns.json : version attendue = 1')
  }
  if (-not $runtimePatterns.patterns -or @($runtimePatterns.patterns).Count -lt 1) {
    $errors.Add('COQFR\Patterns.json : aucune règle dynamique')
  }
  $seenPatternIds = @{}
  foreach ($pattern in @($runtimePatterns.patterns)) {
    if ([string]::IsNullOrWhiteSpace([string]$pattern.id)) {
      $errors.Add('COQFR\Patterns.json : identifiant de règle manquant')
    }
    elseif ($seenPatternIds.ContainsKey([string]$pattern.id)) {
      $errors.Add("COQFR\Patterns.json : identifiant dupliqué : $($pattern.id)")
    }
    else {
      $seenPatternIds[[string]$pattern.id] = $true
    }
    if (-not $pattern.routes -or @($pattern.routes).Count -lt 1) {
      $errors.Add("COQFR\Patterns.json : route manquante pour $($pattern.id)")
    }
    try {
      [void][regex]::new([string]$pattern.pattern)
    }
    catch {
      $errors.Add("COQFR\Patterns.json : regex invalide pour $($pattern.id) : $($_.Exception.Message)")
    }
    if ([string]::IsNullOrWhiteSpace([string]$pattern.replacement)) {
      $errors.Add("COQFR\Patterns.json : remplacement vide pour $($pattern.id)")
    }
  }
}
catch {
  $errors.Add("COQFR\Patterns.json invalide ou manquant : $($_.Exception.Message)")
}

if ($errors.Count -gt 0) {
  Write-Host 'Validation échouée :' -ForegroundColor Red
  $errors | ForEach-Object { Write-Host "  - $_" -ForegroundColor Red }
  exit 1
}

Write-Host "Mod valide : $($xmlFiles.Count) fichier(s) XML et $(@($runtimePatterns.patterns).Count) règle(s) dynamique(s) contrôlés." -ForegroundColor Green
