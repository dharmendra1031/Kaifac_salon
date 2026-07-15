$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot

function Assert-Command([string]$Name) {
    if (-not (Get-Command $Name -ErrorAction SilentlyContinue)) {
        throw "Required command '$Name' was not found in PATH."
    }
}

function Invoke-Checked(
    [string]$Command,
    [string[]]$Arguments,
    [string]$Description
) {
    & $Command @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "$Description failed with exit code $LASTEXITCODE."
    }
}

function Install-NodeDependencies {
    if (Test-Path 'package-lock.json') {
        Invoke-Checked 'npm' @('ci') 'npm ci'
    }
    else {
        Invoke-Checked 'npm' @('install') 'npm install'
    }
}

function Get-MissingFlutterPlatforms {
    $missingPlatforms = @()

    $androidComplete =
        (Test-Path 'android/app/src/main/AndroidManifest.xml') -and
        ((Test-Path 'android/app/build.gradle.kts') -or (Test-Path 'android/app/build.gradle')) -and
        ((Test-Path 'android/settings.gradle.kts') -or (Test-Path 'android/settings.gradle'))
    if (-not $androidComplete) {
        $missingPlatforms += 'android'
    }

    $iosComplete =
        (Test-Path 'ios/Runner/Info.plist') -and
        (Test-Path 'ios/Runner.xcodeproj/project.pbxproj')
    if (-not $iosComplete) {
        $missingPlatforms += 'ios'
    }

    $webComplete =
        (Test-Path 'web/index.html') -and
        (Test-Path 'web/manifest.json')
    if (-not $webComplete) {
        $missingPlatforms += 'web'
    }

    return $missingPlatforms
}

function Restore-FlutterSource([string]$BackupPath) {
    if (-not (Test-Path $BackupPath)) {
        return
    }

    if (Test-Path (Join-Path $BackupPath 'lib')) {
        if (Test-Path 'lib') {
            Remove-Item 'lib' -Recurse -Force
        }
        Copy-Item (Join-Path $BackupPath 'lib') 'lib' -Recurse
    }
    if (Test-Path (Join-Path $BackupPath 'pubspec.yaml')) {
        Copy-Item (Join-Path $BackupPath 'pubspec.yaml') 'pubspec.yaml' -Force
    }
    if (Test-Path (Join-Path $BackupPath 'analysis_options.yaml')) {
        Copy-Item (Join-Path $BackupPath 'analysis_options.yaml') 'analysis_options.yaml' -Force
    }
    if (Test-Path (Join-Path $BackupPath 'README.md')) {
        Copy-Item (Join-Path $BackupPath 'README.md') 'README.md' -Force
    }
}

function Configure-AndroidNetworking([string]$AppPath) {
    $mainManifest = Join-Path $AppPath 'android/app/src/main/AndroidManifest.xml'
    if (-not (Test-Path $mainManifest)) {
        throw "Android main manifest '$mainManifest' does not exist."
    }

    $mainContent = Get-Content $mainManifest -Raw
    if ($mainContent -notmatch 'android\.permission\.INTERNET') {
        $updatedMain = [System.Text.RegularExpressions.Regex]::Replace(
            $mainContent,
            '(<manifest\b[^>]*>)',
            '$1' + "`r`n    <uses-permission android:name=`"android.permission.INTERNET`" />",
            1)
        if ($updatedMain -eq $mainContent) {
            throw "Unable to add INTERNET permission to '$mainManifest'."
        }
        [System.IO.File]::WriteAllText(
            $mainManifest,
            $updatedMain,
            [System.Text.UTF8Encoding]::new($false))
    }

    $debugManifest = Join-Path $AppPath 'android/app/src/debug/AndroidManifest.xml'
    $debugDirectory = Split-Path -Parent $debugManifest
    if (-not (Test-Path $debugDirectory)) {
        New-Item -ItemType Directory -Path $debugDirectory -Force | Out-Null
    }

    $debugContent = @'
<manifest xmlns:android="http://schemas.android.com/apk/res/android">
    <application android:usesCleartextTraffic="true" />
</manifest>
'@
    [System.IO.File]::WriteAllText(
        $debugManifest,
        $debugContent,
        [System.Text.UTF8Encoding]::new($false))
}

function Configure-IosLocalNetworking([string]$AppPath) {
    $infoPlist = Join-Path $AppPath 'ios/Runner/Info.plist'
    if (-not (Test-Path $infoPlist)) {
        return
    }

    $content = Get-Content $infoPlist -Raw
    if ($content -match '<key>NSAllowsLocalNetworking</key>') {
        return
    }

    $ats = @'
	<key>NSAppTransportSecurity</key>
	<dict>
		<key>NSAllowsLocalNetworking</key>
		<true/>
	</dict>
'@
    $updated = [System.Text.RegularExpressions.Regex]::Replace(
        $content,
        '\s*</dict>\s*</plist>\s*$',
        "`r`n$ats`r`n</dict>`r`n</plist>`r`n")
    if ($updated -eq $content) {
        throw "Unable to add local-network settings to '$infoPlist'."
    }

    [System.IO.File]::WriteAllText(
        $infoPlist,
        $updated,
        [System.Text.UTF8Encoding]::new($false))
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
        $missingPlatforms = @(Get-MissingFlutterPlatforms)
        if ($missingPlatforms.Count -gt 0) {
            $backupPath = Join-Path ([System.IO.Path]::GetTempPath()) ("kaifac-" + [Guid]::NewGuid())
            New-Item -ItemType Directory -Path $backupPath | Out-Null
            Copy-Item 'lib' (Join-Path $backupPath 'lib') -Recurse
            Copy-Item 'pubspec.yaml' (Join-Path $backupPath 'pubspec.yaml')
            Copy-Item 'analysis_options.yaml' (Join-Path $backupPath 'analysis_options.yaml')
            if (Test-Path 'README.md') {
                Copy-Item 'README.md' (Join-Path $backupPath 'README.md')
            }

            try {
                Invoke-Checked 'flutter' @(
                    'create',
                    "--platforms=$($missingPlatforms -join ',')",
                    '--org',
                    $Organization,
                    '--project-name',
                    $ProjectName,
                    '.'
                ) "Flutter platform generation for $ProjectName"
            }
            finally {
                $restoreSucceeded = $false
                try {
                    Restore-FlutterSource $backupPath
                    $restoreSucceeded = $true
                }
                finally {
                    if ($restoreSucceeded -and (Test-Path $backupPath)) {
                        Remove-Item $backupPath -Recurse -Force
                    }
                    elseif (Test-Path $backupPath) {
                        Write-Warning "Flutter source restore failed. Backup preserved at '$backupPath'."
                    }
                }
            }
        }

        # Generated widget tests target Flutter's default MyApp class and are not valid
        # for these GetX application roots. Remove them even after partial regeneration.
        if (Test-Path 'test/widget_test.dart') {
            Remove-Item 'test/widget_test.dart' -Force
        }
        if ((Test-Path 'test') -and -not (Get-ChildItem 'test' -Force | Select-Object -First 1)) {
            Remove-Item 'test' -Force
        }

        $androidGradleKts = Join-Path $appPath 'android/app/build.gradle.kts'
        if (Test-Path $androidGradleKts) {
            $content = Get-Content $androidGradleKts -Raw
            $content = $content -replace 'minSdk\s*=\s*flutter\.minSdkVersion', 'minSdk = 23'
            [System.IO.File]::WriteAllText(
                $androidGradleKts,
                $content,
                [System.Text.UTF8Encoding]::new($false))
        }

        $androidGradleGroovy = Join-Path $appPath 'android/app/build.gradle'
        if (Test-Path $androidGradleGroovy) {
            $content = Get-Content $androidGradleGroovy -Raw
            $content = $content -replace 'minSdkVersion\s+flutter\.minSdkVersion', 'minSdkVersion 23'
            $content = $content -replace 'minSdk\s*=\s*flutter\.minSdkVersion', 'minSdk = 23'
            [System.IO.File]::WriteAllText(
                $androidGradleGroovy,
                $content,
                [System.Text.UTF8Encoding]::new($false))
        }

        Configure-AndroidNetworking $appPath
        Configure-IosLocalNetworking $appPath

        Invoke-Checked 'flutter' @('pub', 'get') "Flutter pub get for $ProjectName"
        Invoke-Checked 'flutter' @('analyze') "Flutter analyze for $ProjectName"
        Invoke-Checked 'flutter' @('build', 'web', '--debug') "Flutter web debug build for $ProjectName"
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
    Install-NodeDependencies
    Invoke-Checked 'npm' @('run', 'lint') 'POS lint'
    Invoke-Checked 'npm' @('run', 'build') 'POS production build'
}
finally {
    Pop-Location
}

Write-Host 'Phase 1 customer app, owner app and POS foundations bootstrapped and verified.'
