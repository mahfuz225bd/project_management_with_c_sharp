param(
    [string]$ApiUrl
)

$ErrorActionPreference = "Stop"
$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$localEnvFile = Join-Path $repositoryRoot ".env"

if (Test-Path -LiteralPath $localEnvFile) {
    foreach ($line in Get-Content -LiteralPath $localEnvFile) {
        $trimmed = $line.Trim()
        if (!$trimmed -or $trimmed.StartsWith('#')) { continue }
        $separator = $trimmed.IndexOf('=')
        if ($separator -lt 1) { continue }
        $name = $trimmed.Substring(0, $separator).Trim()
        $value = $trimmed.Substring($separator + 1).Trim()
        if ($value.Length -ge 2 -and (($value.StartsWith('"') -and $value.EndsWith('"')) -or ($value.StartsWith("'") -and $value.EndsWith("'")))) {
            $value = $value.Substring(1, $value.Length - 2)
        }
        Set-Item -Path "Env:$name" -Value $value
    }
}

if ([string]::IsNullOrWhiteSpace($ApiUrl)) {
    $ApiUrl = $env:PROJECT_MANAGEMENT_API_URL
}
if ([string]::IsNullOrWhiteSpace($ApiUrl)) {
    $ApiUrl = "https://localhost:7051"
}
$env:PROJECT_MANAGEMENT_API_URL = $ApiUrl
$apiUri = [Uri]$ApiUrl
if ($apiUri.Scheme -notin @('http', 'https') -or $apiUri.AbsolutePath -ne '/') {
    throw "ApiUrl must be an HTTP or HTTPS origin without a path."
}
$apiStartedByScript = $false
$server = $null
$startupLogDirectory = Join-Path $env:LOCALAPPDATA "ProjectManagement\logs"
New-Item -ItemType Directory -Force -Path $startupLogDirectory | Out-Null
$startupTimestamp = Get-Date -Format "yyyyMMdd-HHmmss"
$serverOutputLog = Join-Path $startupLogDirectory "api-startup-$startupTimestamp.log"
$serverErrorLog = Join-Path $startupLogDirectory "api-startup-errors-$startupTimestamp.log"

function Test-ApiReadiness {
    try {
        $response = Invoke-RestMethod -Uri "$($apiUri.AbsoluteUri.TrimEnd('/'))/health/ready" -TimeoutSec 2
        return $response.status -eq 'ready' -and $response.database -eq 'available'
    }
    catch {
        return $false
    }
}

try {
    # Reuse an already healthy API instead of starting a duplicate that collides on 7051.
    $ready = Test-ApiReadiness
    if (!$ready) {
        try {
            $health = Invoke-RestMethod -Uri "$($apiUri.AbsoluteUri.TrimEnd('/'))/health" -TimeoutSec 2
            if ($health.status -eq 'ok') {
                throw "An API is already responding at $ApiUrl, but its database readiness check failed. Start XAMPP MySQL and inspect MySql:ConnectionString."
            }
        }
        catch {
            if ($_.Exception.Message -like 'An API is already responding*') { throw }
        }

        $listeners = @(Get-NetTCPConnection -State Listen -LocalPort $apiUri.Port -ErrorAction SilentlyContinue)
        if ($listeners.Count -gt 0) {
            $processIds = ($listeners.OwningProcess | Sort-Object -Unique) -join ', '
            throw "Port $($apiUri.Port) is occupied by process ID(s) $processIds, but the API readiness endpoint is not healthy. Stop or inspect that process; no alternate port was selected."
        }

        # Use the same explicit address for Kestrel and the desktop; do not pick random ports.
        $env:ASPNETCORE_ENVIRONMENT = 'Development'
        $env:ASPNETCORE_URLS = $ApiUrl
        $server = Start-Process -FilePath dotnet -ArgumentList @("run", "--project", "src/Server/Server.csproj", "--no-launch-profile") -WorkingDirectory $repositoryRoot -WindowStyle Hidden -PassThru -RedirectStandardOutput $serverOutputLog -RedirectStandardError $serverErrorLog
        $apiStartedByScript = $true

        for ($attempt = 0; $attempt -lt 40; $attempt++) {
            if ($server.HasExited) {
                throw "The API process exited during startup. Review local logs at $startupLogDirectory."
            }
            if (Test-ApiReadiness) { $ready = $true; break }
            Start-Sleep -Milliseconds 500
        }
    }

    if (!$ready) { throw "The API did not become ready at $($apiUri.AbsoluteUri.TrimEnd('/'))/health/ready. Review local logs at $startupLogDirectory." }
    dotnet run --project src/Desktop/Desktop.csproj
}
finally {
    if ($apiStartedByScript -and $server -and !$server.HasExited) { Stop-Process -Id $server.Id }
}
