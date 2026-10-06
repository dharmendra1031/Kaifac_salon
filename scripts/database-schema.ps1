Set-StrictMode -Version Latest

function Get-ConnectionStringFromEnvironmentFile {
    param([Parameter(Mandatory = $true)][string]$Path)

    $values = @{}
    foreach ($rawLine in Get-Content -LiteralPath $Path) {
        $line = $rawLine.Trim()
        if ([string]::IsNullOrWhiteSpace($line) -or $line.StartsWith("#")) { continue }
        $separator = $line.IndexOf("=")
        if ($separator -le 0) { continue }
        $key = $line.Substring(0, $separator).Trim()
        $value = $line.Substring($separator + 1).Trim()
        if ($value.Length -ge 2 -and
            (($value.StartsWith('"') -and $value.EndsWith('"')) -or
             ($value.StartsWith("'") -and $value.EndsWith("'")))) {
            $value = $value.Substring(1, $value.Length - 2)
        }
        $values[$key] = $value
    }

    $configured = [Environment]::GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
    if ([string]::IsNullOrWhiteSpace($configured)) {
        if (-not $values.ContainsKey("ConnectionStrings__DefaultConnection")) {
            throw "ConnectionStrings__DefaultConnection is missing from '$Path'."
        }
        $configured = [string]$values["ConnectionStrings__DefaultConnection"]
    }

    for ($pass = 0; $pass -lt 10; $pass++) {
        $before = $configured
        foreach ($key in $values.Keys) {
            $replacement = [Environment]::GetEnvironmentVariable([string]$key)
            if ([string]::IsNullOrWhiteSpace($replacement)) { $replacement = [string]$values[$key] }
            $configured = $configured.Replace(('${' + [string]$key + '}'), $replacement)
        }
        if ($configured -eq $before) { break }
    }
    if ($configured -match '\$\{[A-Za-z_][A-Za-z0-9_]*\}') {
        throw "The database connection string contains unresolved environment placeholders."
    }
    return $configured
}

function New-SqlConnectionStringBuilder {
    param([Parameter(Mandatory = $true)][string]$ConnectionString)

    try {
        return [System.Data.SqlClient.SqlConnectionStringBuilder]::new($ConnectionString)
    }
    catch {
        throw "The SQL Server connection string could not be parsed: $($_.Exception.Message)"
    }
}

function Get-SalonDatabaseSchemaState {
    param([Parameter(Mandatory = $true)][string]$ConnectionString)

    $builder = New-SqlConnectionStringBuilder -ConnectionString $ConnectionString
    $databaseName = $builder.InitialCatalog
    if ([string]::IsNullOrWhiteSpace($databaseName)) {
        throw "The SQL Server connection string must contain Database or Initial Catalog."
    }

    $masterBuilder = New-SqlConnectionStringBuilder -ConnectionString $ConnectionString
    $masterBuilder["Initial Catalog"] = "master"
    $connection = [System.Data.SqlClient.SqlConnection]::new($masterBuilder.ConnectionString)
    try {
        $connection.Open()
        $command = $connection.CreateCommand()
        $command.CommandText = "SELECT CASE WHEN DB_ID(@databaseName) IS NULL THEN 0 ELSE 1 END;"
        [void]$command.Parameters.Add("@databaseName", [System.Data.SqlDbType]::NVarChar, 128)
        $command.Parameters["@databaseName"].Value = $databaseName
        $databaseExists = [int]$command.ExecuteScalar() -eq 1
    }
    finally {
        $connection.Dispose()
    }

    if (-not $databaseExists) {
        return [pscustomobject]@{ State = "Missing"; DatabaseName = $databaseName; IdDataType = $null }
    }

    $connection = [System.Data.SqlClient.SqlConnection]::new($builder.ConnectionString)
    try {
        $connection.Open()
        $command = $connection.CreateCommand()
        $command.CommandText = @"
SELECT TOP (1) DATA_TYPE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_SCHEMA = 'dbo' AND TABLE_NAME = 'salons' AND COLUMN_NAME = 'id';
"@
        $result = $command.ExecuteScalar()
    }
    finally {
        $connection.Dispose()
    }

    if ($null -eq $result -or $result -is [System.DBNull]) {
        return [pscustomobject]@{ State = "Empty"; DatabaseName = $databaseName; IdDataType = $null }
    }

    $idDataType = ([string]$result).ToLowerInvariant()
    if ($idDataType -eq "bigint") {
        $historyConnection = [System.Data.SqlClient.SqlConnection]::new($builder.ConnectionString)
        try {
            $historyConnection.Open()
            $historyCommand = $historyConnection.CreateCommand()
            $historyCommand.CommandText = @"
SELECT CASE
    WHEN OBJECT_ID(N'dbo.__EFMigrationsHistory', N'U') IS NULL THEN 0
    WHEN EXISTS (
        SELECT 1
        FROM dbo.__EFMigrationsHistory
        WHERE MigrationId = N'20260902101735_InitialNumericIds'
    ) THEN 1
    ELSE 0
END;
"@
            $hasCurrentBaseline = [int]$historyCommand.ExecuteScalar() -eq 1
        }
        finally {
            $historyConnection.Dispose()
        }

        if (-not $hasCurrentBaseline) {
            return [pscustomobject]@{
                State = "LegacyNumeric"
                DatabaseName = $databaseName
                IdDataType = $idDataType
            }
        }

        return [pscustomobject]@{
            State = "Numeric"
            DatabaseName = $databaseName
            IdDataType = $idDataType
        }
    }

    $state = switch ($idDataType) {
        "uniqueidentifier" { "LegacyGuid" }
        default { "Unsupported" }
    }
    return [pscustomobject]@{ State = $state; DatabaseName = $databaseName; IdDataType = $idDataType }
}

function Assert-LocalSqlServerConnection {
    param([Parameter(Mandatory = $true)][string]$ConnectionString)

    $builder = New-SqlConnectionStringBuilder -ConnectionString $ConnectionString
    $server = $builder.DataSource.Trim()
    $machineName = [Environment]::MachineName
    $localPatterns = @(
        "(local)", ".", "localhost", "127.0.0.1", "::1",
        $machineName, "(localdb)\MSSQLLocalDB", ".\SQLEXPRESS"
    )
    $isLocal = $localPatterns | Where-Object {
        $server.Equals($_, [System.StringComparison]::OrdinalIgnoreCase) -or
        $server.StartsWith(($_ + "\"), [System.StringComparison]::OrdinalIgnoreCase)
    }
    if (-not $isLocal) {
        throw "Refusing to recreate database on non-local SQL Server '$server'. Recreate shared databases through a reviewed migration/backup process."
    }
}

function Remove-LegacyGuidDatabase {
    param(
        [Parameter(Mandatory = $true)][string]$ConnectionString,
        [Parameter(Mandatory = $true)][string]$ExpectedDatabaseName
    )

    Assert-LocalSqlServerConnection -ConnectionString $ConnectionString
    $builder = New-SqlConnectionStringBuilder -ConnectionString $ConnectionString
    $databaseName = $builder.InitialCatalog
    if (-not $databaseName.Equals($ExpectedDatabaseName, [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Configured database '$databaseName' does not match confirmed database '$ExpectedDatabaseName'."
    }
    if (@("master", "model", "msdb", "tempdb") -contains $databaseName.ToLowerInvariant()) {
        throw "Refusing to drop SQL Server system database '$databaseName'."
    }

    $masterBuilder = New-SqlConnectionStringBuilder -ConnectionString $ConnectionString
    $masterBuilder["Initial Catalog"] = "master"
    $escapedDatabaseName = $databaseName.Replace("]", "]]" )
    $connection = [System.Data.SqlClient.SqlConnection]::new($masterBuilder.ConnectionString)
    try {
        $connection.Open()
        $command = $connection.CreateCommand()
        $command.CommandTimeout = 60
        $command.CommandText = "ALTER DATABASE [$escapedDatabaseName] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$escapedDatabaseName];"
        [void]$command.ExecuteNonQuery()
    }
    finally {
        $connection.Dispose()
    }
}
