#Requires -Version 5.1
<#
.SYNOPSIS
    Проверка и установка обновления «Кнопки мыши» из GitHub.

.EXAMPLE
    irm https://raw.githubusercontent.com/BandDewGunn/mouse-buttons/main/update.ps1 | iex
#>
[CmdletBinding()]
param(
    [switch]$Check
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repo = 'BandDewGunn/mouse-buttons'
$local = Join-Path $PSScriptRoot 'install.ps1'
if (-not $PSScriptRoot -or -not (Test-Path $local)) {
    $local = Join-Path $env:TEMP 'mousebuttons-install.ps1'
    $response = Invoke-WebRequest -Uri "https://raw.githubusercontent.com/$repo/main/install.ps1" -UseBasicParsing -Headers @{ 'User-Agent' = 'MouseButtons-Installer' }
    $text = $response.Content
    if ($text -is [byte[]]) {
        $text = [Text.Encoding]::UTF8.GetString($text)
    }
    $text = ([string]$text).TrimStart([char]0xFEFF)
    [IO.File]::WriteAllText($local, $text, (New-Object System.Text.UTF8Encoding $true))
}

if ($Check) {
    & $local -CheckUpdate
}
else {
    & $local -Update
}
