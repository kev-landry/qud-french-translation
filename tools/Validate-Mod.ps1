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
    $errors.Add('languages.xml : la langue fr n’est pas déclarée')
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
        $sourceTokens = [regex]::Matches($source, '(?<!=)=[A-Za-z^][^=]*?=(?!=)') | ForEach-Object Value | Sort-Object -Unique
        # One French post-processor, |de or |au, may be added to a token: =object.the.name|de=.
        # Same rule as T1 in tools/check_tables.py.
        $translatedTokens = [regex]::Matches($translation, '(?<!=)=[A-Za-z^][^=]*?=(?!=)') | ForEach-Object { $frenchPostProcessor.Replace($_.Value, '', 1) } | Sort-Object -Unique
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
