[CmdletBinding()]
param(
    [string]$CollectionRoot
)

$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($CollectionRoot)) {
    $CollectionRoot = Join-Path $PSScriptRoot '..\postman\postman\collections\Kaifac Salon API - Complete Test Collection'
}
$resolvedRoot = (Resolve-Path -LiteralPath $CollectionRoot).Path
$files = @(Get-ChildItem -LiteralPath $resolvedRoot -Recurse -File -Filter '*.yaml')
$requestFiles = @($files | Where-Object Name -Like '*.request.yaml')
$definitionFiles = @($files | Where-Object Name -EQ 'definition.yaml')
$errors = [System.Collections.Generic.List[string]]::new()
$postmanRoot = (Resolve-Path -LiteralPath (Join-Path $resolvedRoot '..\..\..')).Path

if ($files.Count -ne 236) {
    $errors.Add("Expected 236 YAML artifacts but found $($files.Count).")
}
if ($requestFiles.Count -ne 219) {
    $errors.Add("Expected 219 HTTP request artifacts but found $($requestFiles.Count).")
}
if ($definitionFiles.Count -ne 17) {
    $errors.Add("Expected 17 collection/folder definitions but found $($definitionFiles.Count).")
}

$allowedMethods = @('GET', 'POST', 'PUT', 'PATCH', 'DELETE')
$requestKeys = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)

foreach ($file in $requestFiles) {
    $content = Get-Content -LiteralPath $file.FullName -Raw
    $relative = $file.FullName.Substring($resolvedRoot.Length + 1)
    if ($content -notmatch '(?m)^\$kind:\s*http-request\s*$') {
        $errors.Add("$relative does not declare `$kind: http-request.")
    }
    if ($content -notmatch '(?m)^url:\s*"?(.+?)"?\s*$') {
        $errors.Add("$relative has no URL.")
        continue
    }
    $url = $Matches[1]
    if ($content -notmatch '(?m)^method:\s*(GET|POST|PUT|PATCH|DELETE)\s*$') {
        $errors.Add("$relative has no supported HTTP method.")
        continue
    }
    $method = $Matches[1].ToUpperInvariant()
    if ($allowedMethods -notcontains $method) {
        $errors.Add("$relative uses unsupported method $method.")
    }
    if ($content -notmatch '(?m)^scripts:\s*$' -or
        $content -notmatch '(?m)^\s+- type:\s*afterResponse\s*$' -or
        $content -notmatch 'pm\.test\(') {
        $errors.Add("$relative has no executable after-response assertion.")
    }
    if ($content -notmatch '(?m)^order:\s*\d+\s*$') {
        $errors.Add("$relative has no numeric execution order.")
    }
    $key = "$method $url"
    if (-not $requestKeys.Add($key)) {
        # Repeated routes are valid when they represent different positive or negative scenarios.
        Write-Verbose "Repeated request contract: $key"
    }
}

foreach ($file in $definitionFiles) {
    $content = Get-Content -LiteralPath $file.FullName -Raw
    $relative = $file.FullName.Substring($resolvedRoot.Length + 1)
    if ($content -notmatch '(?m)^\$kind:\s*(collection|folder)\s*$') {
        $errors.Add("$relative is not a collection or folder definition.")
    }
}

$jsonEnvironmentPath = Join-Path $postmanRoot 'KaifacSalon.local.postman_environment.json'
if (-not (Test-Path -LiteralPath $jsonEnvironmentPath)) {
    $errors.Add('Generated JSON environment is missing.')
}
else {
    $environment = Get-Content -LiteralPath $jsonEnvironmentPath -Raw | ConvertFrom-Json
    foreach ($key in @('ownerPassword', 'accessToken', 'token', 'setupKey')) {
        $variable = @($environment.values | Where-Object key -EQ $key)
        if ($variable.Count -ne 1) {
            $errors.Add("Expected exactly one JSON environment variable named '$key'.")
            continue
        }
        if (-not [string]::IsNullOrEmpty([string]$variable[0].value)) {
            $errors.Add("Sensitive JSON environment variable '$key' must be empty.")
        }
        if ($variable[0].type -ne 'secret') {
            $errors.Add("Sensitive JSON environment variable '$key' must use type 'secret'.")
        }
    }
}

$yamlEnvironmentPath = Join-Path $postmanRoot 'postman\environments\Kaifac Salon - Local.environment.yaml'
if (-not (Test-Path -LiteralPath $yamlEnvironmentPath)) {
    $errors.Add('Postman workspace YAML environment is missing.')
}
else {
    $yamlEnvironment = Get-Content -LiteralPath $yamlEnvironmentPath -Raw
    foreach ($key in @('ownerPassword', 'accessToken', 'token', 'setupKey')) {
        $pattern = '(?ms)^\s*- key:\s*' + [regex]::Escape($key) + '\s*$\r?\n\s+value:\s*''?''?\s*$'
        if ($yamlEnvironment -notmatch $pattern) {
            $errors.Add("Sensitive YAML environment variable '$key' must exist with an empty value.")
        }
    }
}

$result = [pscustomobject]@{
    TotalYamlArtifacts = $files.Count
    RequestArtifacts = $requestFiles.Count
    DefinitionArtifacts = $definitionFiles.Count
    UniqueMethodUrlContracts = $requestKeys.Count
    ValidationErrors = $errors.Count
}
$result | Format-List

if ($errors.Count -gt 0) {
    $errors | ForEach-Object { Write-Error $_ }
    exit 1
}

Write-Host 'Postman workspace artifact validation passed (236/236).' -ForegroundColor Green
