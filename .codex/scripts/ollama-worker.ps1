[CmdletBinding()]
param(
    [Parameter(Mandatory = $true, Position = 0)]
    [ValidateNotNullOrEmpty()]
    [string]$Prompt,

    [Parameter()]
    [ValidateNotNullOrEmpty()]
    [string]$Model = 'gpt-oss:20b',

    [Parameter()]
    [ValidateRange(1, 3600)]
    [int]$TimeoutSeconds = 300,

    [Parameter()]
    [ValidateRange(1, 3650)]
    [int]$LogRetentionDays = 30,

    [Parameter()]
    [ValidateRange(1, 10000)]
    [int]$MaxLogFiles = 100,

    [Parameter()]
    [switch]$NoLog
)

Set-StrictMode -Version 2.0
$ErrorActionPreference = 'Stop'

$apiUri = 'http://localhost:11434/api/chat'
$logDirectory = Join-Path $PSScriptRoot '..\logs'
$logPattern = 'ollama-worker-*.json'

function Write-WorkerLog {
    param([Parameter(Mandatory = $true)][object]$Record)

    if (-not (Test-Path -LiteralPath $logDirectory -PathType Container)) {
        New-Item -ItemType Directory -Path $logDirectory -Force | Out-Null
    }

    $stamp = Get-Date -Format 'yyyyMMdd-HHmmss-fff'
    $suffix = [Guid]::NewGuid().ToString('N').Substring(0, 8)
    $logPath = Join-Path $logDirectory ("ollama-worker-{0}-{1}.json" -f $stamp, $suffix)
    $json = ConvertTo-Json -InputObject $Record -Depth 8
    $utf8NoBom = New-Object System.Text.UTF8Encoding($false)
    [System.IO.File]::WriteAllText($logPath, $json, $utf8NoBom)

    # Retain only this worker's logs. Prune by age first, then by count.
    $logs = @(Get-ChildItem -LiteralPath $logDirectory -Filter $logPattern -File -ErrorAction SilentlyContinue |
        Sort-Object LastWriteTimeUtc -Descending)
    $cutoff = (Get-Date).ToUniversalTime().AddDays(-$LogRetentionDays)
    foreach ($oldLog in @($logs | Where-Object { $_.LastWriteTimeUtc -lt $cutoff })) {
        Remove-Item -LiteralPath $oldLog.FullName -Force
    }

    $logs = @(Get-ChildItem -LiteralPath $logDirectory -Filter $logPattern -File -ErrorAction SilentlyContinue |
        Sort-Object LastWriteTimeUtc -Descending)
    if ($logs.Count -gt $MaxLogFiles) {
        foreach ($excessLog in @($logs | Select-Object -Skip $MaxLogFiles)) {
            Remove-Item -LiteralPath $excessLog.FullName -Force
        }
    }
}

function Get-ResponseBodyFromError {
    param([Parameter(Mandatory = $true)][System.Management.Automation.ErrorRecord]$ErrorRecord)

    if ($ErrorRecord.ErrorDetails -and $ErrorRecord.ErrorDetails.Message) {
        return [string]$ErrorRecord.ErrorDetails.Message
    }

    $exception = $ErrorRecord.Exception
    $response = $exception.Response
    if ($response) {
        $contentProperty = $response.GetType().GetProperty('Content')
        if ($contentProperty) {
            try {
                $content = $contentProperty.GetValue($response, $null)
                $readMethod = $content.GetType().GetMethod('ReadAsStringAsync')
                if ($readMethod) {
                    $task = $readMethod.Invoke($content, @())
                    return $task.GetAwaiter().GetResult()
                }
            }
            catch { }
        }
    }

    if ($response -and $response.GetType().GetMethod('GetResponseStream')) {
        $stream = $null
        $reader = $null
        try {
            $stream = $response.GetResponseStream()
            if ($stream) {
                $reader = New-Object System.IO.StreamReader($stream)
                return $reader.ReadToEnd()
            }
        }
        catch {
            return ''
        }
        finally {
            if ($reader) { $reader.Dispose() }
            elseif ($stream) { $stream.Dispose() }
        }
    }

    return ''
}

function Get-FriendlyRequestError {
    param([Parameter(Mandatory = $true)][System.Management.Automation.ErrorRecord]$ErrorRecord)

    $exception = $ErrorRecord.Exception
    $body = Get-ResponseBodyFromError -ErrorRecord $ErrorRecord
    $serverMessage = ''
    if ($body) {
        try {
            $errorPayload = ConvertFrom-Json -InputObject $body -ErrorAction Stop
            if ($errorPayload.error) { $serverMessage = [string]$errorPayload.error }
        }
        catch {
            $serverMessage = $body.Trim()
        }
    }

    $combined = (($exception.Message, $serverMessage) -join ' ').Trim()
    $statusCode = $null
    if ($exception.Response) {
        $statusProperty = $exception.Response.GetType().GetProperty('StatusCode')
        if ($statusProperty) {
            try { $statusCode = [int]$statusProperty.GetValue($exception.Response, $null) } catch { }
        }
    }

    if (($combined -match '(?i)timed out|timeout|operation has timed out') -or
        ($exception.InnerException -is [System.Threading.Tasks.TaskCanceledException])) {
        return "Ollama request timed out after $TimeoutSeconds seconds. Increase -TimeoutSeconds and retry."
    }
    if (($statusCode -eq 404) -or ($combined -match '(?i)model .*not found|model not found')) {
        return "Ollama model '$Model' is unavailable. Confirm it is installed with 'ollama list' or pull it before retrying."
    }
    if ($combined -match '(?i)actively refused|connection refused|unable to connect|failed to connect|no connection could be made') {
        return "Could not connect to Ollama at $apiUri. Start Ollama and confirm the API is listening."
    }
    if ($combined -match '(?i)invalid json|error parsing|unexpected character|additional text encountered') {
        return "Ollama returned an invalid response. Check the Ollama server output and retry."
    }
    if ($statusCode) {
        $detail = if ($serverMessage) { $serverMessage } else { $exception.Message }
        return "Ollama API returned HTTP $statusCode`: $detail"
    }

    return "Ollama request failed: $combined"
}

$requestRecord = [ordered]@{
    timestampUtc = [DateTime]::UtcNow.ToString('o')
    model = $Model
    prompt = $Prompt
    stream = $false
    timeoutSeconds = $TimeoutSeconds
    response = $null
    error = $null
    elapsedMilliseconds = $null
}
$timer = [System.Diagnostics.Stopwatch]::StartNew()

try {
    $payload = @{
        model = $Model
        messages = @(@{ role = 'user'; content = $Prompt })
        stream = $false
    }
    $body = ConvertTo-Json -InputObject $payload -Depth 8
    $result = Invoke-RestMethod -Uri $apiUri -Method Post -ContentType 'application/json' `
        -Body $body -TimeoutSec $TimeoutSeconds -ErrorAction Stop

    if ($null -eq $result -or $null -eq $result.message -or
        $null -eq $result.message.content -or $result.message.content -isnot [string]) {
        throw 'Ollama returned an invalid response: expected message.content as text.'
    }

    $answer = [string]$result.message.content
    if ([string]::IsNullOrWhiteSpace($answer)) {
        throw 'Ollama returned an invalid response: message.content was empty.'
    }

    $timer.Stop()
    $requestRecord.response = $answer
    $requestRecord.elapsedMilliseconds = $timer.ElapsedMilliseconds
    if (-not $NoLog) {
        try { Write-WorkerLog -Record $requestRecord }
        catch { Write-Warning ("Could not write Ollama log: {0}" -f $_.Exception.Message) }
    }

    Write-Output $answer
}
catch {
    $timer.Stop()
    $friendlyError = if ($_.Exception.Message -like 'Ollama returned an invalid response:*') {
        $_.Exception.Message
    }
    else {
        Get-FriendlyRequestError -ErrorRecord $_
    }
    $requestRecord.error = $friendlyError
    $requestRecord.elapsedMilliseconds = $timer.ElapsedMilliseconds
    if (-not $NoLog) {
        try { Write-WorkerLog -Record $requestRecord }
        catch { Write-Warning ("Could not write Ollama error log: {0}" -f $_.Exception.Message) }
    }
    throw $friendlyError
}
