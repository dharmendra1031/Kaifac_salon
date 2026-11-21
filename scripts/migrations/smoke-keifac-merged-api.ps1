[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidatePattern('^KeifacSalonDB_Merge_Audit_[0-9a-fA-F]{8}$')]
    [string]$Database,
    [string]$Login,
    [ValidateRange(1024, 65535)][int]$Port = 5099
)

# Read-only business-API smoke (plus optional login POST) on an isolated Keifac database.
# Never uses the original KeifacSalonDB; never seeds or writes sales/bookings.
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$apiDir = Join-Path $root 'backend/src/Salon.Api'
$project = Join-Path $apiDir 'Salon.Api.csproj'
$dll = Join-Path $apiDir 'bin/Release/net8.0/Salon.Api.dll'
$server = '(localdb)\MSSQLLocalDB'
$url = "http://127.0.0.1:$Port"
$reportDir = Join-Path $HOME ("Documents/SalonServiceMergeRehearsals/" + ($Database -split '_')[-1])
[void](New-Item -ItemType Directory -Path $reportDir -Force)
$scratch = Join-Path $env:TEMP ("KeifacApiSmoke_" + [Guid]::NewGuid().ToString('N'))
[void](New-Item -ItemType Directory -Path $scratch -Force)
$api = $null

function Pass([string]$What) { Write-Host "PASS: $What" -ForegroundColor Green }
function GetApi([string]$Path, [hashtable]$Headers = @{}) {
    try {
        Invoke-RestMethod -Uri ($url + $Path) -Method Get -Headers $Headers -TimeoutSec 30 -ErrorAction Stop
    }
    catch {
        Write-Host "FAILED API GET: $Path" -ForegroundColor Red
        $response = $_.Exception.Response
        if ($null -ne $response) {
            Write-Host ("HTTP status: " + [int]$response.StatusCode)
            try {
                $stream = $response.GetResponseStream()
                if ($null -ne $stream) {
                    $reader = New-Object System.IO.StreamReader($stream)
                    try {
                        $body = $reader.ReadToEnd()
                        if ($body.Length -gt 2500) { $body = $body.Substring(0, 2500) }
                        if ($body) { Write-Host "Server response: $body" }
                    }
                    finally { $reader.Dispose() }
                }
            }
            catch { Write-Warning "Could not read HTTP error body." }
        }
        throw
    }
}
function RandomSecret {
    $bytes = New-Object byte[] 48
    $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }
    [Convert]::ToBase64String($bytes)
}
try {
    & sqlcmd -S $server -d $Database -E -b -W -Q "SET NOCOUNT ON; IF DB_NAME() <> N'$Database' THROW 51230, 'Wrong database', 1; IF NOT EXISTS (SELECT 1 FROM dbo.service_report_aliases) THROW 51231, 'Not merged', 1; IF EXISTS (SELECT 1 FROM dbo.invoice_lines_temp) OR EXISTS (SELECT 1 FROM dbo.pos_held_bills WHERE status='ACTIVE') THROW 51232, 'Open POS work', 1; SELECT DB_NAME() AS candidate, COUNT(*) AS active_services FROM dbo.services WHERE is_active=1 AND deleted_at_utc IS NULL;"
    if ($LASTEXITCODE -ne 0) { throw 'Merged candidate SQL preflight failed.' }
    Pass 'Candidate database SQL preflight'

    & dotnet build $project --configuration Release --nologo
    if ($LASTEXITCODE -ne 0) { throw 'API Release build failed.' }
    if (-not (Test-Path $dll)) { throw "Missing API DLL: $dll" }
    if (Test-Path (Join-Path (Split-Path $dll) '.env')) { throw 'API output .env would override the clone connection.' }

    # EnvironmentFileLoader walks parent directories. Run from an isolated
    # temporary directory and reject any .env on its ancestry.
    $cursor = Get-Item $scratch
    while ($null -ne $cursor) {
        if (Test-Path (Join-Path $cursor.FullName '.env')) { throw 'Scratch directory inherits .env, refusing to start.' }
        $cursor = $cursor.Parent
    }

    $portCheck = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, $Port)
    try { $portCheck.Start() } catch { throw "Port $Port is in use. Choose another -Port." }
    finally { $portCheck.Stop() }

    $vars = @{
        'ConnectionStrings__DefaultConnection' = "Server=$server;Database=$Database;Integrated Security=True;TrustServerCertificate=True;MultipleActiveResultSets=True"
        'ASPNETCORE_ENVIRONMENT' = 'Development'
        'DOTNET_ENVIRONMENT' = 'Development'
        'ASPNETCORE_URLS' = $url
        'Jwt__Issuer' = 'keifac-clone-smoke'
        'Jwt__Audience' = 'keifac-clone-smoke-client'
        'Jwt__Key' = (RandomSecret)
        'Jwt__AccessTokenMinutes' = '60'
        'InitialSetup__Key' = (RandomSecret)
        'Cors__AllowedOrigins__0' = 'http://127.0.0.1:5173'
    }
    $old = @{}
    try {
        foreach ($key in $vars.Keys) {
            $old[$key] = [Environment]::GetEnvironmentVariable($key, 'Process')
            [Environment]::SetEnvironmentVariable($key, $vars[$key], 'Process')
        }
        $arguments = ('"{0}" --urls "{1}" --contentRoot "{2}"' -f $dll, $url, $apiDir)
        $api = Start-Process -FilePath 'dotnet' -ArgumentList $arguments -WorkingDirectory $scratch -RedirectStandardOutput (Join-Path $reportDir '07_api_stdout.txt') -RedirectStandardError (Join-Path $reportDir '07_api_stderr.txt') -PassThru
    }
    finally {
        foreach ($key in $vars.Keys) { [Environment]::SetEnvironmentVariable($key, $old[$key], 'Process') }
    }

    $ready = $false
    for ($i = 0; $i -lt 70; $i++) {
        if ($api.HasExited) { break }
        try {
            $health = GetApi '/health/ready'
            if ($health.database -eq 'sqlserver-connected') { $ready = $true; break }
        }
        catch { Start-Sleep -Milliseconds 400 }
    }
    if (-not $ready) {
        Get-Content (Join-Path $reportDir '07_api_stderr.txt') -Tail 40 -ErrorAction SilentlyContinue
        throw "API failed to start; see $reportDir"
    }
    Pass 'ASP.NET Core connected to SQL'

    $branding = GetApi '/api/public/branding'
    if (-not $branding.salonId) { throw 'No existing salon branding.' }
    Pass 'Branding GET'

    $public = GetApi '/api/customer-app/catalog'
    if (-not $public.selectedBranchId) { throw 'Customer catalog has no branch.' }
    $customerBookableBranchIds = @{}
    foreach ($branch in @($public.branches)) {
        $catalog = GetApi ("/api/customer-app/catalog?branchId=$($branch.id)")
        $services = @($catalog.categories | ForEach-Object { $_.services })
        if ($catalog.selectedBranchId -ne $branch.id -or $services.Count -eq 0) {
            throw "Customer catalog invalid for branch $($branch.id)."
        }
        $hasBookableService = @($services | Where-Object { $_.isBookable -eq $true }).Count -gt 0
        $customerBookableBranchIds[[long]$branch.id] = $hasBookableService
        Pass "Customer app branch $($branch.id): $($services.Count) services, bookable=$hasBookableService"
    }

    if ($Login) {
        if ($Login -eq 'YOUR_EXISTING_KEIFAC_LOGIN') {
            throw 'Replace YOUR_EXISTING_KEIFAC_LOGIN with your actual user login, or omit -Login for public-only checks.'
        }
        $secure = Read-Host 'Existing Keifac user password (entered locally)' -AsSecureString
        $cred = New-Object System.Management.Automation.PSCredential($Login, $secure)
        $body = @{ login=$Login; password=$cred.GetNetworkCredential().Password } | ConvertTo-Json -Compress
        $auth = Invoke-RestMethod -Uri ($url + '/api/auth/login') -Method Post -ContentType 'application/json' -Body $body -TimeoutSec 30
        $body = $null
        if (-not $auth.accessToken) { throw 'Login did not return JWT.' }
        $headers = @{ Authorization = "Bearer $($auth.accessToken)" }
        $me = GetApi '/api/auth/me' $headers
        if (-not $me.userId) { throw 'Session read failed.' }
        Pass 'Existing account login and session'

        $services = GetApi '/api/services?page=1&pageSize=100' $headers
        if ($services.totalCount -ne 29) { throw "Expected 29 active services in this clone; got $($services.totalCount)." }
        Pass 'Admin service master list: 29 active services'

        foreach ($branch in @($auth.user.branches)) {
            $id = $branch.branchId
            [void](GetApi "/api/pos/workspace?branchId=$id" $headers)
            $pos = GetApi "/api/pos/catalog?branchId=$id&limit=100" $headers
            if (@($pos).Count -lt 1) { throw "POS catalog empty in branch $id." }
            # Appointment options intentionally reject branches with the
            # APPOINTMENTS module disabled. Public service catalog must still work.
            # No bookable public services also means no booking smoke is required.
            if ($customerBookableBranchIds.ContainsKey([long]$id) -and $customerBookableBranchIds[[long]$id]) {
                [void](GetApi "/api/appointments/options?branchId=$id" $headers)
                Pass "Appointment options for bookable branch $id"
            }
            else {
                Write-Host "SKIP appointment options for branch $id (no bookable public services)."
            }
            $held = GetApi "/api/pos/held-bills?branchId=$id" $headers
            if (@($held).Count -gt 0) { throw "Held bills still active in branch $id." }
            Pass "POS/catalog/held bills branch $id"
        }

        [void](GetApi '/api/reports/catalog' $headers)
        [void](GetApi '/api/reports/filter-options?reportKey=daily-sales&from=2026-11-01&to=2026-11-21' $headers)
        Pass 'Reports catalog and Daily Sales filters'
    }
    else {
        Write-Warning 'Authenticated checks SKIPPED. Supply -Login with an existing account to check Admin/POS/Appointments/Reports.'
    }
    Write-Host 'READ-ONLY API SMOKE COMPLETE. No POS sale or booking was created.' -ForegroundColor Green
}
catch {
    # Logs are captured even when an early anonymous GET (e.g. customer catalog)
    # fails; the original script only printed the generic HTTP 500 message.
    Write-Host "Smoke failed: $($_.Exception.Message)" -ForegroundColor Red
    foreach ($file in @('07_api_stderr.txt', '07_api_stdout.txt')) {
        $log = Join-Path $reportDir $file
        if (Test-Path -LiteralPath $log) {
            Write-Host "Last 75 lines of $file"
            Get-Content -LiteralPath $log -Tail 75 -ErrorAction SilentlyContinue
        }
    }
    throw
}
finally {
    if ($null -ne $api) {
        if (-not $api.HasExited) { Stop-Process -Id $api.Id -Force -ErrorAction SilentlyContinue }
        $api.Dispose()
    }
    Write-Host "API logs: $reportDir"
}
