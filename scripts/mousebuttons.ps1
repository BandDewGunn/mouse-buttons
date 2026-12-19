#Requires -Version 5.1
[CmdletBinding()]
param(
    [Parameter(Position = 0)]
    [string]$Command = 'help'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$install = Join-Path $root 'install.ps1'
if (-not (Test-Path $install)) {
    Write-Host 'Не найден install.ps1 рядом с командой mousebuttons.' -ForegroundColor Red
    exit 1
}

switch -Regex ($Command.ToLowerInvariant()) {
    '^(check|check-update|status)$' {
        & $install -CheckUpdate
        break
    }
    '^(update|upgrade)$' {
        & $install -Update
        break
    }
    '^(uninstall|remove)$' {
        & $install -Uninstall
        break
    }
    '^(version|ver)$' {
        & $install -ShowVersion
        break
    }
    default {
        Write-Host ''
        Write-Host '  Кнопки мыши' -ForegroundColor Cyan
        Write-Host '  mousebuttons check      проверить обновление' -ForegroundColor Gray
        Write-Host '  mousebuttons update     скачать и установить обновление' -ForegroundColor Gray
        Write-Host '  mousebuttons version    показать установленную версию' -ForegroundColor Gray
        Write-Host '  mousebuttons uninstall  удалить программу' -ForegroundColor Gray
        Write-Host ''
    }
}
