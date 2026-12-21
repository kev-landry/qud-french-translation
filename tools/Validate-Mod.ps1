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
$routePatchesPath = Join-Path $translationRoot 'CODE\RoutePatches.fr.cs'
$routeRulesPath = Join-Path $translationRoot 'ROUTES\rules.tsv'
$routeMapsPath = Join-Path $translationRoot 'ROUTES\maps.tsv'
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
      $frenchPostProcessor = [regex]'\|(?:le|de|au)(?=[|=])'
      foreach ($node in $root.SelectNodes('string')) {
        $source = $node.GetAttribute('ID')
        $translation = if ($node.HasAttribute('Value')) { $node.GetAttribute('Value') } else { $node.InnerText }
        $sourceTokens = [regex]::Matches($source, '(?<!=)=[A-Za-z^][^=]*?=(?!=)') | ForEach-Object { Get-CanonicalToken $_.Value } | Sort-Object -Unique
        # The French post-processors |le, |de and |au may be added to a token: =object.the.name|de=.
        # Translated verb and plural parameters are allowed, see token-equivalences.json.
        # Same rules as T1 in tools/check_tables.py.
        $translatedTokens = [regex]::Matches($translation, '(?<!=)=[A-Za-z^][^=]*?=(?!=)') |
          Where-Object { -not (Test-FrenchOnlyToken $_.Value) } |
          ForEach-Object { Get-CanonicalToken $frenchPostProcessor.Replace($_.Value, '') } | Sort-Object -Unique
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

# Route rules (docs/route-rules.md): the game compiles CODE\RoutePatches.fr.cs with
# the rest of the mod, and the rules are data. No binary is shipped.
foreach ($required in @($routePatchesPath, $routeRulesPath, $routeMapsPath)) {
  if (-not (Test-Path -LiteralPath $required -PathType Leaf)) {
    $errors.Add("$($required.Substring($translationRoot.Length + 1)) : fichier manquant")
  }
}
Get-ChildItem -LiteralPath (Join-Path $ProjectRoot 'languages') -Recurse -File -Filter '*.dll' | ForEach-Object {
  $errors.Add("$($_.FullName.Substring($ProjectRoot.Length + 1)) : binaire dans le dossier du mod")
}

$routeRuleCount = 0
if (Test-Path -LiteralPath $routeRulesPath -PathType Leaf) {
  $seenRuleIds = @{}
  $lineNumber = 0
  foreach ($line in Get-Content -LiteralPath $routeRulesPath -Encoding UTF8) {
    $lineNumber++
    $line = $line.Trim()
    if ($line.Length -eq 0 -or $line.StartsWith('#')) { continue }
    $fields = @($line.Split("`t") | ForEach-Object { $_.Trim() })
    if ($fields.Count -ne 4 -or ($fields | Where-Object { $_.Length -eq 0 })) {
      $errors.Add("ROUTES\rules.tsv:$lineNumber : 4 champs non vides attendus, séparés par une tabulation")
      continue
    }
    $routeRuleCount++
    if ($seenRuleIds.ContainsKey($fields[0])) {
      $errors.Add("ROUTES\rules.tsv:$lineNumber : identifiant dupliqué : $($fields[0])")
    }
    $seenRuleIds[$fields[0]] = $true
    if (-not ($fields[2].StartsWith('^') -and $fields[2].EndsWith('$'))) {
      $errors.Add("ROUTES\rules.tsv:$lineNumber : le motif de $($fields[0]) doit commencer par ^ et finir par `$")
    }
    try {
      [void][regex]::new($fields[2])
    }
    catch {
      $errors.Add("ROUTES\rules.tsv:$lineNumber : regex invalide pour $($fields[0]) : $($_.Exception.Message)")
    }
  }
  if ($routeRuleCount -lt 1) {
    $errors.Add('ROUTES\rules.tsv : aucune règle')
  }
}

if ($errors.Count -gt 0) {
  Write-Host 'Validation échouée :' -ForegroundColor Red
  $errors | ForEach-Object { Write-Host "  - $_" -ForegroundColor Red }
  exit 1
}

Write-Host "Mod valide : $($xmlFiles.Count) fichier(s) XML et $routeRuleCount règle(s) de route contrôlés." -ForegroundColor Green
