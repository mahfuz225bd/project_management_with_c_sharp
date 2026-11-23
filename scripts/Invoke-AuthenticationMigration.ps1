param([switch]$Apply)

$ErrorActionPreference = "Stop"
$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$databaseName = "project_management"
$mysqlExe = "C:\xampp\mysql\bin\mysql.exe"
$dumpExe = "C:\xampp\mysql\bin\mysqldump.exe"
$migrationPath = Join-Path $repositoryRoot "db\migrations\001_authentication_state.sql"
$projectMigrationPath = Join-Path $repositoryRoot "db\migrations\002_project_task_foundation.sql"
$settings = Get-Content -Raw -LiteralPath (Join-Path $repositoryRoot "src\Server\appsettings.Development.json") | ConvertFrom-Json
$connectionBuilder = [System.Data.Common.DbConnectionStringBuilder]::new()
$connectionBuilder.ConnectionString = $settings.MySql.ConnectionString

function Get-Setting([string[]]$keys, [string]$defaultValue) {
    foreach ($key in $keys) {
        if ($connectionBuilder.ContainsKey($key)) { return [string]$connectionBuilder[$key] }
    }
    return $defaultValue
}

$mysqlHost = Get-Setting @('Server','Host','Data Source') '127.0.0.1'
$mysqlPort = Get-Setting @('Port') '3306'
$mysqlUser = Get-Setting @('User ID','Uid','User') 'root'
$mysqlPassword = Get-Setting @('Password','Pwd') ''
$configuredDatabase = Get-Setting @('Database','Initial Catalog') $databaseName
if ($configuredDatabase -ne $databaseName) { throw "This reviewed migration targets database project_management, but configuration names a different database. No SQL was run." }
if (!(Test-Path -LiteralPath $mysqlExe) -or !(Test-Path -LiteralPath $dumpExe)) { throw "XAMPP mysql.exe/mysqldump.exe was not found under C:\xampp\mysql\bin." }

$backupDirectory = Join-Path $env:LOCALAPPDATA "ProjectManagement\backups"
New-Item -ItemType Directory -Force -Path $backupDirectory | Out-Null
$identity = [Security.Principal.WindowsIdentity]::GetCurrent().Name
& icacls.exe $backupDirectory /inheritance:r /grant:r ("{0}:(OI)(CI)F" -f $identity) | Out-Null
if ($LASTEXITCODE -ne 0) { throw "Could not restrict access to the local database backup directory." }

$timestamp = Get-Date -Format "yyyyMMdd-HHmmss"
$backupPath = Join-Path $backupDirectory "project_management-before-auth-$timestamp.sql"
$clientOptionsPath = Join-Path $backupDirectory "mysql-client-$([Guid]::NewGuid().ToString('N')).cnf"
$testDatabase = "pm_auth_verify_$([Guid]::NewGuid().ToString('N').Substring(0,8))"
$testDatabaseCreated = $false

function Escape-OptionValue([string]$value) {
    return $value.Replace('\','\\').Replace('"','\"')
}

function Invoke-MySqlScript([string]$scriptText, [string]$targetDatabase) {
    $process = [System.Diagnostics.Process]::new()
    $process.StartInfo.FileName = $mysqlExe
    $arguments = "--defaults-extra-file=`"$clientOptionsPath`" --batch --raw --skip-column-names"
    if ($targetDatabase) { $arguments += " --database=`"$targetDatabase`"" }
    $process.StartInfo.Arguments = $arguments
    $process.StartInfo.UseShellExecute = $false
    $process.StartInfo.RedirectStandardInput = $true
    $process.StartInfo.RedirectStandardOutput = $true
    $process.StartInfo.RedirectStandardError = $true
    if (!$process.Start()) { throw "Could not start the MySQL client." }
    $stdoutTask = $process.StandardOutput.ReadToEndAsync()
    $stderrTask = $process.StandardError.ReadToEndAsync()
    $process.StandardInput.Write($scriptText)
    $process.StandardInput.Close()
    $process.WaitForExit()
    $stdout = $stdoutTask.GetAwaiter().GetResult()
    $stderr = $stderrTask.GetAwaiter().GetResult()
    if ($process.ExitCode -ne 0) {
        throw "MySQL script failed with exit code $($process.ExitCode). The source database was not reset; inspect the migration error and restore the verified backup if the live migration had begun."
    }
    return $stdout
}

try {
    $clientOptions = @"
[client]
protocol=tcp
host=$(Escape-OptionValue $mysqlHost)
port=$(Escape-OptionValue $mysqlPort)
user=$(Escape-OptionValue $mysqlUser)
password=$(Escape-OptionValue $mysqlPassword)
"@
    [IO.File]::WriteAllText($clientOptionsPath, $clientOptions, [Text.Encoding]::ASCII)
    & icacls.exe $clientOptionsPath /inheritance:r /grant:r ("{0}:F" -f $identity) | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Could not restrict access to temporary MySQL client credentials." }

    $migrationHash = (Get-FileHash -Algorithm SHA256 -LiteralPath $migrationPath).Hash.ToLowerInvariant()
    $projectMigrationHash = (Get-FileHash -Algorithm SHA256 -LiteralPath $projectMigrationPath).Hash.ToLowerInvariant()
    $probeSql = @"
SELECT COUNT(*) FROM information_schema.tables WHERE table_schema=DATABASE() AND table_name IN ('project_categories','project_task_statuses','currencies','project_task_audit_events','sync_operations');
SELECT COUNT(DISTINCT CONCAT(table_name,'.',column_name)) FROM information_schema.columns WHERE table_schema=DATABASE() AND ((table_name='projects' AND column_name IN ('category_id','percentage_of_completion','location','currency_code','is_archived','record_version')) OR (table_name='tasks' AND column_name IN ('is_archived','record_version')));
SELECT COUNT(*) FROM information_schema.columns WHERE table_schema=DATABASE() AND table_name='employees' AND column_name IN ('role','is_enabled','failed_login_attempts','lockout_end_time');
SELECT COUNT(*) FROM information_schema.tables WHERE table_schema=DATABASE() AND table_name IN ('auth_sessions','password_reset_tokens','schema_migrations');
SELECT CONCAT((SELECT COUNT(*) FROM employees),':',(SELECT COUNT(*) FROM projects),':',(SELECT COUNT(*) FROM tasks));
"@
    $probe = (Invoke-MySqlScript $probeSql $databaseName) -split '\r?\n' | Where-Object { $_ -ne '' }
    if ($probe.Count -lt 5 -or $probe[0] -ne '5' -or $probe[1] -ne '8' -or $probe[2] -ne '0' -or $probe[3] -ne '0') {
        throw "Live schema does not match the inspected pre-migration state. Observed read-only schema counts: $($probe -join ','). No migration was applied."
    }

    & $dumpExe "--defaults-extra-file=$clientOptionsPath" --single-transaction --routines --triggers --events --hex-blob --databases $databaseName "--result-file=$backupPath" 2>$null
    if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $backupPath) -or (Get-Item -LiteralPath $backupPath).Length -lt 1024) {
        throw "Central database backup failed or is unexpectedly small; live migration was not applied."
    }
    & icacls.exe $backupPath /inheritance:r /grant:r ("{0}:F" -f $identity) | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Backup was created but its access permissions could not be restricted; live migration was not applied." }
    $backupHash = (Get-FileHash -Algorithm SHA256 -LiteralPath $backupPath).Hash

    $migrationLedgerSql = @"
CREATE TABLE schema_migrations (
    migration_id VARCHAR(100) NOT NULL PRIMARY KEY,
    checksum_sha256 CHAR(64) NOT NULL,
    state VARCHAR(32) NOT NULL,
    recorded_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
INSERT INTO schema_migrations (migration_id, checksum_sha256, state) VALUES
('002_project_task_foundation', '$projectMigrationHash', 'adopted_verified');
"@
    $migrationSql = [IO.File]::ReadAllText($migrationPath).Replace('USE project_management;', "USE $testDatabase;")
    $databaseIdentifier = ([string][char]96) + $databaseName + ([string][char]96)
    $testIdentifier = ([string][char]96) + $testDatabase + ([string][char]96)
    $backupSql = [IO.File]::ReadAllText($backupPath).Replace($databaseIdentifier, $testIdentifier)
    Invoke-MySqlScript "CREATE DATABASE ``$testDatabase`` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;" $databaseName | Out-Null
    $testDatabaseCreated = $true
    Invoke-MySqlScript $backupSql '' | Out-Null
    $cloneCountsBefore = (Invoke-MySqlScript "USE ``$testDatabase``; SELECT CONCAT((SELECT COUNT(*) FROM employees),':',(SELECT COUNT(*) FROM projects),':',(SELECT COUNT(*) FROM tasks));" $testDatabase) -split '\r?\n' | Where-Object { $_ -ne '' } | Select-Object -Last 1
    $cloneMigrationSql = [IO.File]::ReadAllText($migrationPath).Replace('USE project_management;', "USE $testDatabase;")
    Invoke-MySqlScript ($migrationLedgerSql.Replace('USE project_management;', "USE $testDatabase;")) $testDatabase | Out-Null
    Invoke-MySqlScript $cloneMigrationSql $testDatabase | Out-Null
    $testCounts = (Invoke-MySqlScript "SELECT CONCAT((SELECT COUNT(*) FROM employees),':',(SELECT COUNT(*) FROM projects),':',(SELECT COUNT(*) FROM tasks)); SELECT role FROM employees WHERE employee_id=0;" $testDatabase) -split '\r?\n' | Where-Object { $_ -ne '' }
    if ($testCounts[0] -ne $cloneCountsBefore -or $testCounts[1] -ne 'Administrator') { throw "Disposable backup restore/migration verification failed; live database was not changed." }

    if (!$Apply) {
        Write-Output "Backup restore and migration passed on disposable database. Live migration not applied. Backup: $backupPath"
        return
    }

    $liveLedger = @"
USE $databaseName;
CREATE TABLE schema_migrations (
    migration_id VARCHAR(100) NOT NULL PRIMARY KEY,
    checksum_sha256 CHAR(64) NOT NULL,
    state VARCHAR(32) NOT NULL,
    recorded_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
INSERT INTO schema_migrations (migration_id, checksum_sha256, state) VALUES
('002_project_task_foundation', '$projectMigrationHash', 'adopted_verified');
"@
    Invoke-MySqlScript $liveLedger $databaseName | Out-Null
    $liveMigrationSql = [IO.File]::ReadAllText($migrationPath)
    Invoke-MySqlScript $liveMigrationSql $databaseName | Out-Null
    Invoke-MySqlScript "INSERT INTO schema_migrations (migration_id, checksum_sha256, state) VALUES ('001_authentication_state','$migrationHash','applied');" $databaseName | Out-Null

    $afterCounts = (Invoke-MySqlScript "SELECT CONCAT((SELECT COUNT(*) FROM employees),':',(SELECT COUNT(*) FROM projects),':',(SELECT COUNT(*) FROM tasks)); SELECT COUNT(*) FROM information_schema.columns WHERE table_schema=DATABASE() AND table_name='employees' AND column_name IN ('role','is_enabled','failed_login_attempts','lockout_end_time'); SELECT COUNT(*) FROM information_schema.tables WHERE table_schema=DATABASE() AND table_name IN ('auth_sessions','password_reset_tokens');" $databaseName) -split '\r?\n' | Where-Object { $_ -ne '' }
    if ($afterCounts[0] -ne $probe[4] -or $afterCounts[1] -ne '4' -or $afterCounts[2] -ne '2') {
        throw "Migration completed but post-migration verification failed. Preserve backup $backupPath (SHA-256 $backupHash) and stop the API for recovery review."
    }
    Write-Output "Migration 001 applied; employee/project/task row counts preserved. Verified backup: $backupPath (SHA-256 $backupHash)."
}
finally {
    if ($testDatabaseCreated) {
        try {
            # This is only the uniquely named disposable restore used for rehearsal;
            # the configured project_management database is never dropped or reset.
            Invoke-MySqlScript "DROP DATABASE ``$testDatabase``;" $databaseName | Out-Null
        }
        catch {
            Write-Warning "Could not remove disposable migration-rehearsal schema $testDatabase. It was not the source database; remove that uniquely named test schema after review."
        }
    }
    if (Test-Path -LiteralPath $clientOptionsPath) { Remove-Item -LiteralPath $clientOptionsPath -Force }
}
