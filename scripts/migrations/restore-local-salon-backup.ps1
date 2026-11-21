[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string]$BackupPath,
    [Parameter(Mandatory)]
    [ValidatePattern('^[A-Za-z][A-Za-z0-9_]{0,109}_Audit_[A-Za-z0-9_]{1,10}$')]
    [string]$Database,
    [ValidateRange(1, 2147483647)]
    [int]$BackupSet = 1,
    [string]$DataDirectory
)

$ErrorActionPreference = 'Stop'
$backup = Get-Item -LiteralPath $BackupPath
if ($backup.PSIsContainer -or $backup.Extension -ne '.bak') {
    throw 'Supply a SQL Server .bak file.'
}

& sqllocaldb start MSSQLLocalDB
if ($LASTEXITCODE -ne 0) { throw 'Could not start MSSQLLocalDB.' }

$connection = New-Object System.Data.SqlClient.SqlConnection(
    'Server=(localdb)\MSSQLLocalDB;Database=master;Integrated Security=True;Pooling=False'
)
try {
    $connection.Open()
    $command = $connection.CreateCommand()
    $command.CommandTimeout = 0
    $command.CommandText = 'SELECT DB_ID(@database)'
    [void]$command.Parameters.AddWithValue('@database', $Database)
    if ($command.ExecuteScalar() -ne [DBNull]::Value) {
        throw "Database $Database already exists. Choose a new audit database name."
    }

    $command.Parameters.Clear()
    [void]$command.Parameters.AddWithValue('@backup', $backup.FullName)
    [void]$command.Parameters.AddWithValue('@backupSet', $BackupSet)
    $command.CommandText = 'RESTORE VERIFYONLY FROM DISK = @backup WITH FILE = @backupSet'
    [void]$command.ExecuteNonQuery()
    $command.CommandText = 'RESTORE FILELISTONLY FROM DISK = @backup WITH FILE = @backupSet'
    $files = New-Object System.Data.DataTable
    $reader = $command.ExecuteReader()
    try { $files.Load($reader) } finally { $reader.Dispose() }

    if ($DataDirectory) {
        $directory = (Get-Item -LiteralPath $DataDirectory).FullName
    } else {
        $command.CommandText = "SELECT CONVERT(nvarchar(4000), SERVERPROPERTY('InstanceDefaultDataPath'))"
        $directory = [string]$command.ExecuteScalar()
    }
    if (-not (Test-Path -LiteralPath $directory -PathType Container)) {
        throw 'Restore data directory is unavailable.'
    }

    $moves = foreach ($file in $files.Rows) {
        $extension = switch ($file.Type.Trim()) {
            D { 'mdf' }
            L { 'ldf' }
            default { throw "Unsupported backup file type $($file.Type)." }
        }
        $target = Join-Path $directory "${Database}_$($file.FileId).$extension"
        if (Test-Path -LiteralPath $target) { throw "Restore file already exists: $target" }
        $logical = $file.LogicalName.Replace("'", "''")
        $target = $target.Replace("'", "''")
        "MOVE N'$logical' TO N'$target'"
    }
    if (-not $moves) { throw 'No database files found in the backup set.' }

    $command.CommandText = "RESTORE DATABASE [$Database] FROM DISK = @backup WITH FILE = @backupSet, " +
        ($moves -join ', ') + ', RECOVERY'
    [void]$command.ExecuteNonQuery()
    Write-Output "Restored $Database on (localdb)\MSSQLLocalDB."
} finally {
    $connection.Dispose()
}
