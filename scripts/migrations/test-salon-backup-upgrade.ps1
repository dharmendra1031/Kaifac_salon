[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string]$BackupPath,
    [Parameter(Mandatory)]
    [ValidatePattern('^[A-Za-z][A-Za-z0-9_]{0,100}$')]
    [string]$Name,
    [ValidateRange(1, 2147483647)]
    [int]$BackupSet = 1,
    [string]$DataDirectory
)

$ErrorActionPreference = 'Stop'
$backup = (Get-Item -LiteralPath $BackupPath).FullName
$runId = [Guid]::NewGuid().ToString('N').Substring(0, 8)
$before = "${Name}_Before_Audit_$runId"
$after = "${Name}_After_Audit_$runId"
$server = '(localdb)\MSSQLLocalDB'
$connection = "Server=$server;Database=$after;Integrated Security=True;TrustServerCertificate=True"
$root = Resolve-Path (Join-Path $PSScriptRoot '../..')
$restoreOptions = @{ BackupPath = $backup; BackupSet = $BackupSet }
if ($DataDirectory) { $restoreOptions.DataDirectory = (Get-Item -LiteralPath $DataDirectory).FullName }

Push-Location $root
try {
    & dotnet build backend/src/Salon.Api/Salon.Api.csproj --nologo
    if ($LASTEXITCODE -ne 0) { throw 'Backend build failed before the rehearsal.' }

    & "$PSScriptRoot/restore-local-salon-backup.ps1" @restoreOptions -Database $before
    & "$PSScriptRoot/restore-local-salon-backup.ps1" @restoreOptions -Database $after

    & dotnet ef database update --no-build --project backend/src/Salon.Infrastructure --startup-project backend/src/Salon.Api --connection $connection
    if ($LASTEXITCODE -ne 0) { throw "EF update failed on $after." }

    & sqlcmd -S $server -d $after -E -b -W -i "$PSScriptRoot/audit-salon-service-storage.sql"
    if ($LASTEXITCODE -ne 0) { throw "Service audit failed on $after." }

    & sqlcmd -S $server -d master -E -b -W -i "$PSScriptRoot/compare-salon-history.sql" -v "BeforeDatabase=$before" "AfterDatabase=$after"
    if ($LASTEXITCODE -ne 0) { throw "Historical comparison failed for $before and $after." }

    Write-Output "Verified historical records in $before and $after."
} finally {
    Pop-Location
}
