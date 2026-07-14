$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot

function Assert-Command([string]$Name) {
    if (-not (Get-Command $Name -ErrorAction SilentlyContinue)) {
        throw "Required command '$Name' was not found in PATH."
    }
}

function Initialize-FlutterApp(
    [string]$RelativePath,
    [string]$ProjectName,
    [string]$Organization
) {
    $appPath = Join-Path $root $RelativePath
    if (-not (Test-Path $appPath)) {
        throw "Flutter app path '$appPath' does not exist."
    }

    Push-Location $appPath
    try {
        if (-not (Test-Path 'android')) {
            $backupPath = Join-Path ([System.IO.Path]::GetTempPath()) ("kaifac-" + [Guid]::NewGuid())
            New-Item -ItemType Directory -Path $backupPath | Out-Null
            Copy-Item 'lib' (Join-Path $backupPath 'lib') -Recurse
            Copy-Item 'pubspec.yaml' (Join-Path $backupPath 'pubspec.yaml')
            Copy-Item 'analysis_options.yaml' (Join-Path $backupPath 'analysis_options.yaml')
            if (Test-Path 'README.md') {
                Copy-Item 'README.md' (Join-Path $backupPath 'README.md')
            }

            try {
                flutter create `
                    --platforms=android,ios,web `
                    --org $Organization `
                    --project-name $ProjectName `
                    .

                Remove-Item 'lib' -Recurse -Force
                Copy-Item (Join-Path $backupPath 'lib') 'lib' -Recurse
                Copy-Item (Join-Path $backupPath 'pubspec.yaml') 'pubspec.yaml' -Force
                Copy-Item (Join-Path $backupPath 'analysis_options.yaml') 'analysis_options.yaml' -Force
                if (Test-Path (Join-Path $backupPath 'README.md')) {
                    Copy-Item (Join-Path $backupPath 'README.md') 'README.md' -Force
                }

                # The generated widget test targets Flutter's default MyApp class.
                # Remove it because each application supplies its own GetX root widget.
                if (Test-Path 'test') {
                    Remove-Item 'test' -Recurse -Force
                }
            }
            finally {
                if (Test-Path $backupPath) {
                    Remove-Item $backupPath -Recurse -Force
                }
            }
        }

        $androidGradle = Join-Path $appPath 'android/app/build.gradle.kts'
        if (Test-Path $androidGradle) {
            $content = Get-Content $androidGradle -Raw
            $content = $content -replace 'minSdk\s*=\s*flutter\.minSdkVersion', 'minSdk = 23'
            [System.IO.File]::WriteAllText(
                $androidGradle,
                $content,
                [System.Text.UTF8Encoding]::new($false))
        }

        flutter pub get
        flutter analyze
        flutter build web --debug
    }
    finally {
        Pop-Location
    }
}

Assert-Command 'flutter'
Assert-Command 'node'
Assert-Command 'npm'

Initialize-FlutterApp `
    'apps/kaifac_salon_customer' `
    'kaifac_salon_customer' `
    'com.keifac.salon'

Initialize-FlutterApp `
    'apps/kaifac_salon_owner' `
    'kaifac_salon_owner' `
    'com.keifac.salon'

Push-Location (Join-Path $root 'pos')
try {
    npm install
    npm run lint
    npm run build
}
finally {
    Pop-Location
}

Write-Host 'Phase 1 customer app, owner app and POS foundations bootstrapped and verified.'
