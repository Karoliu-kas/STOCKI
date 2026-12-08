<#
.SYNOPSIS
    Pasiekiamumo (patikimumo) bandymas – Windows PowerShell versija (veikia su PowerShell 5.1 ir 7).

.DESCRIPTION
    Kas sekundę kreipiasi į /health ir į prisijungusio vartotojo GET /api/feed, rašo rezultatus į CSV
    ir gale išveda: užklausų skaičių, sėkmingų %, ilgiausią neveikimo trukmę (s).
    Sėkmės kriterijus: >= 99 % sėkmingų užklausų ir ilgiausias neveikimas < 15 s.

.EXAMPLE
    # Iš Prototipas katalogo, kai sistema paleista su "docker compose up -d --build"
    powershell -ExecutionPolicy Bypass -File .\scripts\availability-test.ps1
    powershell -ExecutionPolicy Bypass -File .\scripts\availability-test.ps1 -DurationMinutes 5 -CrashAtSecond 120
#>
param(
    [int]$DurationMinutes = 10,
    [string]$BaseUrl = "http://localhost:8080",
    [string]$Username = "vu-viewer",
    [string]$Password = "Stocki2026!",
    # Po tiek sekundžių automatiškai įvykdoma "docker compose exec stocki sh -c 'kill 1'" (0 – neimituoti)
    [int]$CrashAtSecond = 0
)

Add-Type -AssemblyName System.Net.Http

$projectDir = Split-Path -Parent $PSScriptRoot
$resultsDir = Join-Path $PSScriptRoot "results"
$runId = Get-Date -Format "yyyyMMdd-HHmmss"
$csvFile = Join-Path $resultsDir "availability-$runId-ps.csv"
$summaryFile = Join-Path $resultsDir "availability-$runId-ps-summary.txt"
New-Item -ItemType Directory -Force $resultsDir | Out-Null

# Vienas HttpClient su slapukų konteineriu – kaip naršyklė
$cookies = New-Object System.Net.CookieContainer
$handler = New-Object System.Net.Http.HttpClientHandler
$handler.CookieContainer = $cookies
$client = New-Object System.Net.Http.HttpClient($handler)
$client.Timeout = [TimeSpan]::FromSeconds(2)

# Grąžina HTTP statusą (0 – nėra ryšio arba viršytas 2 s laukimas)
function Get-HttpStatus([string]$path) {
    try {
        $response = $client.GetAsync("$BaseUrl$path").GetAwaiter().GetResult()
        $status = [int]$response.StatusCode
        $response.Dispose()
        return $status
    } catch {
        return 0
    }
}

function Invoke-Login {
    try {
        $body = "{`"username`":`"$Username`",`"password`":`"$Password`"}"
        $content = New-Object System.Net.Http.StringContent($body, [System.Text.Encoding]::UTF8, "application/json")
        $response = $client.PostAsync("$BaseUrl/api/auth/login", $content).GetAwaiter().GetResult()
        return [int]$response.StatusCode
    } catch {
        return 0
    }
}

if ((Invoke-Login) -ne 200) {
    Write-Error "Nepavyko prisijungti prie $BaseUrl kaip $Username. Ar sistema paleista?"
    exit 1
}

"timestamp,elapsed_s,health_status,feed_status,ok" | Out-File -Encoding utf8 $csvFile
Write-Host "Bandymas: $DurationMinutes min., $BaseUrl, vartotojas $Username"
Write-Host "CSV: $csvFile"
if ($CrashAtSecond -gt 0) {
    Write-Host "Proceso nulūžimas bus imituotas po $CrashAtSecond s."
} else {
    Write-Host "Proceso nulūžimui imituoti kitame terminale paleiskite: docker compose exec stocki sh -c 'kill 1'"
}

$stopwatch = [System.Diagnostics.Stopwatch]::StartNew()
$endSeconds = $DurationMinutes * 60
$totalRequests = 0
$successfulRequests = 0
$outageStart = $null
$longestOutage = 0.0
$crashDone = $false
$culture = [System.Globalization.CultureInfo]::InvariantCulture

while ($stopwatch.Elapsed.TotalSeconds -lt $endSeconds) {
    $tickStart = $stopwatch.Elapsed.TotalSeconds
    $elapsed = [Math]::Round($tickStart, 1)

    if ($CrashAtSecond -gt 0 -and -not $crashDone -and $tickStart -ge $CrashAtSecond) {
        Write-Host "[$elapsed s] Imituojamas proceso nulūžimas (kill 1)..."
        Start-Process -NoNewWindow -WorkingDirectory $projectDir -FilePath "docker" `
            -ArgumentList "compose", "exec", "-T", "stocki", "sh", "-c", "`"kill 1`""
        $crashDone = $true
    }

    $health = Get-HttpStatus "/health"
    $feed = Get-HttpStatus "/api/feed"

    # 401 reikštų, kad po perkrovimo slapukas nebegalioja – skaičiuojama kaip klaida, bet prisijungiama iš naujo
    if ($feed -eq 401) {
        Invoke-Login | Out-Null
    }

    $totalRequests += 2
    if ($health -eq 200) { $successfulRequests++ }
    if ($feed -eq 200) { $successfulRequests++ }

    if ($health -eq 200 -and $feed -eq 200) {
        $ok = 1
        if ($null -ne $outageStart) {
            $duration = [Math]::Round($tickStart - $outageStart, 1)
            Write-Host "[$elapsed s] Sistema vėl pasiekiama po $duration s"
            if ($duration -gt $longestOutage) { $longestOutage = $duration }
            $outageStart = $null
        }
    } else {
        $ok = 0
        if ($null -eq $outageStart) {
            $outageStart = $tickStart
            Write-Host "[$elapsed s] Neveikia: /health=$health, /api/feed=$feed"
        }
    }

    $timestamp = (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ")
    "$timestamp,$($elapsed.ToString($culture)),$health,$feed,$ok" | Out-File -Append -Encoding utf8 $csvFile

    # Laukiama iki kitos sekundės pradžios
    $remaining = 1 - ($stopwatch.Elapsed.TotalSeconds - $tickStart)
    if ($remaining -gt 0) { Start-Sleep -Milliseconds ([int]($remaining * 1000)) }
}

if ($null -ne $outageStart) {
    $duration = [Math]::Round($stopwatch.Elapsed.TotalSeconds - $outageStart, 1)
    if ($duration -gt $longestOutage) { $longestOutage = $duration }
}

$successPercent = if ($totalRequests -gt 0) { [Math]::Round(100 * $successfulRequests / $totalRequests, 2) } else { 0 }
$verdict = if ($successPercent -ge 99 -and $longestOutage -lt 15) { "PASIEKTAS" } else { "NEPASIEKTAS" }
$crashText = if ($CrashAtSecond -gt 0) { "po $CrashAtSecond s" } else { "rankinis / nebuvo" }

$summary = @(
    "Pasiekiamumo bandymo rezultatai ($runId)",
    "Adresas: $BaseUrl, trukmė: $DurationMinutes min., nulūžimas: $crashText",
    "Užklausų skaičius: $totalRequests",
    "Sėkmingų užklausų: $successfulRequests ($($successPercent.ToString($culture)) %)",
    "Ilgiausias neveikimas: $($longestOutage.ToString($culture)) s",
    "Sėkmės kriterijus (>= 99 % ir < 15 s): $verdict",
    "CSV: $csvFile"
)
$summary | Tee-Object -FilePath $summaryFile
$client.Dispose()
