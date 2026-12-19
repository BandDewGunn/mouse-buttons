#Requires -Version 5.1
<#
.SYNOPSIS
    Установка, проверка обновлений и обновление «Кнопки мыши» из GitHub.

.EXAMPLE
    irm https://raw.githubusercontent.com/BandDewGunn/mouse-buttons/main/install.ps1 | iex
#>
[CmdletBinding()]
param(
    [switch]$Update,
    [switch]$CheckUpdate,
    [switch]$Uninstall,
    [switch]$ShowVersion,
    [switch]$NonInteractive,
    [ValidateSet('User', 'Machine', '')]
    [string]$Scope = '',
    [string]$TargetUser = '',
    [string]$SourceDir = '',
    [string]$ResumeFile = '',
    [string]$Version = ''
)

$script:PreviousErrorAction = $ErrorActionPreference
$script:PreviousProgress = $ProgressPreference
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'

$script:RepoOwner = 'BandDewGunn'
$script:RepoName = 'mouse-buttons'
$script:Repo = "$($script:RepoOwner)/$($script:RepoName)"
$script:AppName = 'Кнопки мыши'
$script:AppId = 'MouseButtons'
$script:ExeName = 'MouseButtons.exe'
$script:ZipName = 'MouseButtons-win-x64.zip'
$script:CliName = 'mousebuttons'
$script:InstallMarker = 'install.json'
$script:GitHubApi = "https://api.github.com/repos/$($script:Repo)"
$script:RawBase = "https://raw.githubusercontent.com/$($script:Repo)/main"
$script:UserAgent = 'MouseButtons-Installer'
$script:Ansi = $false
$script:Esc = [char]27
$script:PackageSource = $SourceDir

function Enable-InstallerConsole {
    try {
        $utf8 = New-Object System.Text.UTF8Encoding $false
        [Console]::OutputEncoding = $utf8
        $script:OutputEncoding = $utf8
    }
    catch {
    }

    try {
        if (-not ('MouseButtons.NativeConsole' -as [type])) {
            Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
namespace MouseButtons {
    public static class NativeConsole {
        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr GetStdHandle(int nStdHandle);
        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool GetConsoleMode(IntPtr hConsoleHandle, out uint lpMode);
        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool SetConsoleMode(IntPtr hConsoleHandle, uint dwMode);
    }
}
'@
        }

        $handle = [MouseButtons.NativeConsole]::GetStdHandle(-11)
        $mode = 0
        if ([MouseButtons.NativeConsole]::GetConsoleMode($handle, [ref]$mode)) {
            [void][MouseButtons.NativeConsole]::SetConsoleMode($handle, $mode -bor 0x0004)
            $script:Ansi = $true
        }
    }
    catch {
        $script:Ansi = $false
    }

    try {
        [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
    }
    catch {
    }
}

function Write-Ansi {
    param(
        [string]$Text,
        [string]$Code = '0',
        [switch]$NoNewline
    )

    if ($script:Ansi) {
        $payload = "$($script:Esc)[${Code}m$Text$($script:Esc)[0m"
        if ($NoNewline) { [Console]::Write($payload) } else { [Console]::WriteLine($payload) }
        return
    }

    $color = switch -Regex ($Code) {
        '38;2;80;220;200|96' { 'Cyan' }
        '38;2;120;220;140|92' { 'Green' }
        '38;2;240;190;80|93' { 'Yellow' }
        '38;2;240;110;110|91' { 'Red' }
        '38;2;150;150;150|90' { 'DarkGray' }
        default { 'White' }
    }
    if ($NoNewline) { Write-Host $Text -ForegroundColor $color -NoNewline }
    else { Write-Host $Text -ForegroundColor $color }
}

function Get-ConsoleWidth {
    try {
        $width = [Console]::WindowWidth
        if ($width -lt 48) { return 48 }
        if ($width -gt 78) { return 78 }
        return $width
    }
    catch {
        return 72
    }
}

function Write-Rule {
    param([string]$Char = '─')
    $width = Get-ConsoleWidth
    Write-Ansi ($Char * ($width - 1)) '38;2;70;70;70'
}

function Write-Banner {
    param([string]$Subtitle)

    try { Clear-Host } catch { }
    $width = Get-ConsoleWidth
    $inner = $width - 3
    $top = '╭' + ('─' * $inner) + '╮'
    $bot = '╰' + ('─' * $inner) + '╯'
    $title = '  Кнопки мыши'
    $sub = "  $Subtitle"
    $padTitle = $title + (' ' * [Math]::Max(0, $inner - $title.Length))
    $padSub = $sub + (' ' * [Math]::Max(0, $inner - $sub.Length))
    $empty = ' ' * $inner

    Write-Host ''
    Write-Ansi $top '38;2;80;220;200'
    Write-Ansi ('│' + $empty + '│') '38;2;80;220;200'
    Write-Ansi '│' '38;2;80;220;200' -NoNewline
    Write-Ansi $padTitle '1;38;2;255;255;255' -NoNewline
    Write-Ansi '│' '38;2;80;220;200'
    Write-Ansi '│' '38;2;80;220;200' -NoNewline
    Write-Ansi $padSub '38;2;150;150;150' -NoNewline
    Write-Ansi '│' '38;2;80;220;200'
    Write-Ansi ('│' + $empty + '│') '38;2;80;220;200'
    Write-Ansi $bot '38;2;80;220;200'
    Write-Host ''
}

function Write-InfoLine {
    param([string]$Label, [string]$Value)
    Write-Ansi ('  {0,-12}' -f $Label) '38;2;150;150;150' -NoNewline
    Write-Ansi $Value '38;2;255;255;255'
}

function Write-Step {
    param([string]$Text)
    Write-Ansi '  ▸ ' '38;2;80;220;200' -NoNewline
    Write-Ansi $Text '38;2;230;230;230'
}

function Write-Ok {
    param([string]$Text)
    Write-Ansi '  ✓ ' '38;2;120;220;140' -NoNewline
    Write-Ansi $Text '38;2;230;230;230'
}

function Write-WarnLine {
    param([string]$Text)
    Write-Ansi '  ! ' '38;2;240;190;80' -NoNewline
    Write-Ansi $Text '38;2;240;190;80'
}

function Write-Fail {
    param([string]$Text)
    Write-Ansi '  ✕ ' '38;2;240;110;110' -NoNewline
    Write-Ansi $Text '38;2;240;110;110'
}

function Stop-Installer {
    param([string]$Message, [int]$Code = 1)
    Write-Host ''
    Write-Fail $Message
    Write-Host ''
    exit $Code
}

function Test-InteractiveConsole {
    if ($NonInteractive) { return $false }
    try {
        if ([Console]::IsInputRedirected) { return $false }
        if (-not [Environment]::UserInteractive) { return $false }
        return $true
    }
    catch {
        return $false
    }
}

function Clear-InputBuffer {
    try {
        while ([Console]::KeyAvailable) {
            [void][Console]::ReadKey($true)
        }
    }
    catch {
    }
}

function Read-MenuChoice {
    param(
        [string]$Title,
        [string[]]$Options,
        [int]$DefaultIndex = 0,
        [string]$Hint = '↑↓ выбрать    Enter подтвердить    Esc отмена'
    )

    if ($Options.Count -eq 0) {
        Stop-Installer 'Список вариантов пуст.'
    }

    $index = [Math]::Max(0, [Math]::Min($DefaultIndex, $Options.Count - 1))
    if (-not (Test-InteractiveConsole)) {
        return $index
    }

    Write-Host ''
    Write-Ansi "  $Title" '1;38;2;255;255;255'
    Write-Ansi "  $Hint" '38;2;150;150;150'
    Write-Host ''

    $cursorVisible = $true
    try { $cursorVisible = [Console]::CursorVisible } catch { }
    try { [Console]::CursorVisible = $false } catch { }
    Clear-InputBuffer

    $firstDraw = $true
    try {
        while ($true) {
            if (-not $firstDraw) {
                $top = [Console]::CursorTop - $Options.Count
                if ($top -lt 0) { $top = 0 }
                [Console]::SetCursorPosition(0, $top)
            }
            $firstDraw = $false

            for ($i = 0; $i -lt $Options.Count; $i++) {
                $width = 1
                try { $width = [Math]::Max(1, [Console]::WindowWidth - 1) } catch { }
                $label = $Options[$i]
                if ($i -eq $index) {
                    $line = "    ▸  $label"
                    $pad = ' ' * [Math]::Max(0, $width - $line.Length)
                    Write-Ansi ($line + $pad) '1;38;2;10;10;10;48;2;80;220;200'
                }
                else {
                    $line = "       $label"
                    $pad = ' ' * [Math]::Max(0, $width - $line.Length)
                    Write-Ansi ($line + $pad) '38;2;210;210;210'
                }
            }

            $key = [Console]::ReadKey($true)
            switch ($key.Key) {
                'UpArrow' { $index = ($index - 1 + $Options.Count) % $Options.Count }
                'DownArrow' { $index = ($index + 1) % $Options.Count }
                'Enter' { return $index }
                'Escape' { Stop-Installer 'Установка отменена.' 0 }
                default {
                    $ch = [string]$key.KeyChar
                    if ($ch -match '^[1-9]$') {
                        $picked = [int]$ch
                        if ($picked -ge 1 -and $picked -le $Options.Count) {
                            return ($picked - 1)
                        }
                    }
                }
            }
        }
    }
    finally {
        try { [Console]::CursorVisible = $cursorVisible } catch { }
        Write-Host ''
    }
}

function Test-Administrator {
    $identity = [Security.Principal.WindowsIdentity]::GetCurrent()
    $principal = New-Object Security.Principal.WindowsPrincipal($identity)
    return $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
}

function Get-CurrentUserName {
    return [Environment]::UserName
}

function Get-GitHubHeaders {
    return @{
        'User-Agent' = $script:UserAgent
        'Accept'     = 'application/vnd.github+json'
    }
}

function ConvertTo-AppVersion {
    param([string]$Value)
    if ([string]::IsNullOrWhiteSpace($Value)) { return $null }
    $clean = $Value.Trim().TrimStart('v', 'V')
    $parts = @($clean.Split('.'))
    while ($parts.Count -lt 3) {
        $clean = "$clean.0"
        $parts = @($clean.Split('.'))
    }
    try { return [version]$clean } catch { return $null }
}

function Get-LatestRelease {
    try {
        return Invoke-RestMethod -Uri "$($script:GitHubApi)/releases/latest" -Headers (Get-GitHubHeaders) -UseBasicParsing
    }
    catch {
        $status = $null
        if ($_.Exception.Response) {
            $status = [int]$_.Exception.Response.StatusCode
        }
        if ($status -eq 404) {
            Stop-Installer "На GitHub ещё нет опубликованного релиза $($script:Repo). Создайте Release с файлом $($script:ZipName)."
        }
        Stop-Installer "Не удалось получить последний релиз с GitHub: $($_.Exception.Message)"
    }
}

function Get-ReleaseAsset {
    param($Release, [string]$Name)
    foreach ($asset in @($Release.assets)) {
        if ($asset.name -eq $Name) { return $asset }
    }
    return $null
}

function Read-Utf8Text {
    param([string]$Path)
    $bytes = [IO.File]::ReadAllBytes($Path)
    if ($bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF) {
        return [Text.Encoding]::UTF8.GetString($bytes, 3, $bytes.Length - 3)
    }
    return [Text.Encoding]::UTF8.GetString($bytes)
}

function Save-Utf8BomText {
    param(
        [string]$Path,
        [string]$Text
    )
    $normalized = $Text.TrimStart([char]0xFEFF)
    [IO.File]::WriteAllText($Path, $normalized, (New-Object System.Text.UTF8Encoding $true))
}

function Save-ScriptWithBom {
    param([string]$Path)
    if (-not (Test-Path $Path)) { return }
    Save-Utf8BomText -Path $Path -Text (Read-Utf8Text $Path)
}

function Get-RemoteInstallScript {
    param([string]$Destination)
    $url = "$($script:RawBase)/install.ps1"
    $response = Invoke-WebRequest -Uri $url -UseBasicParsing -Headers @{ 'User-Agent' = $script:UserAgent }
    $text = $response.Content
    if ($text -is [byte[]]) {
        $text = [Text.Encoding]::UTF8.GetString($text)
    }
    Save-Utf8BomText -Path $Destination -Text ([string]$text)
}

function Save-Download {
    param(
        [string]$Url,
        [string]$Destination,
        [string]$Label
    )

    Write-Step $Label
    $tmp = "$Destination.part"
    if (Test-Path $tmp) { Remove-Item $tmp -Force }

    Add-Type -AssemblyName System.Net.Http
    $handler = New-Object System.Net.Http.HttpClientHandler
    $handler.AllowAutoRedirect = $true
    $client = New-Object System.Net.Http.HttpClient($handler)
    $client.DefaultRequestHeaders.UserAgent.ParseAdd($script:UserAgent)
    $client.Timeout = [TimeSpan]::FromMinutes(10)

    try {
        $response = $client.GetAsync($Url, [System.Net.Http.HttpCompletionOption]::ResponseHeadersRead).Result
        if (-not $response.IsSuccessStatusCode) {
            Stop-Installer "Скачивание не удалось: HTTP $([int]$response.StatusCode)"
        }

        $total = $response.Content.Headers.ContentLength
        $input = $response.Content.ReadAsStreamAsync().Result
        $output = [IO.File]::Create($tmp)
        $buffer = New-Object byte[] 81920
        $readTotal = 0L
        $lastDraw = [datetime]::MinValue

        try {
            while (($read = $input.Read($buffer, 0, $buffer.Length)) -gt 0) {
                $output.Write($buffer, 0, $read)
                $readTotal += $read
                $now = Get-Date
                if (($now - $lastDraw).TotalMilliseconds -ge 80) {
                    Show-DownloadProgress -Received $readTotal -Total $total
                    $lastDraw = $now
                }
            }
            Show-DownloadProgress -Received $readTotal -Total $total
            Write-Host ''
        }
        finally {
            $output.Dispose()
            $input.Dispose()
        }
    }
    finally {
        $client.Dispose()
        $handler.Dispose()
    }

    if (Test-Path $Destination) { Remove-Item $Destination -Force }
    Move-Item $tmp $Destination -Force
}

function Show-DownloadProgress {
    param([long]$Received, $Total)

    $width = 28
    $ratio = 0.0
    if ($Total -and $Total -gt 0) {
        $ratio = [Math]::Min(1.0, $Received / [double]$Total)
    }
    $filled = [int][Math]::Round($ratio * $width)
    $bar = ('█' * $filled) + ('░' * ($width - $filled))
    $pct = if ($Total -and $Total -gt 0) { '{0,3}%' -f [int]($ratio * 100) } else { '  …' }
    $recvMb = '{0:N1} МБ' -f ($Received / 1MB)
    $totalMb = if ($Total -and $Total -gt 0) { '{0:N1} МБ' -f ($Total / 1MB) } else { '?' }
    $line = "    $bar  $pct   $recvMb / $totalMb"
    try {
        [Console]::SetCursorPosition(0, [Console]::CursorTop)
        $clear = ' ' * [Math]::Max(0, [Console]::WindowWidth - 1)
        [Console]::Write($clear)
        [Console]::SetCursorPosition(0, [Console]::CursorTop)
    }
    catch {
    }
    Write-Ansi $line '38;2;80;220;200' -NoNewline
}

function Get-FileSha256 {
    param([string]$Path)
    return (Get-FileHash -Path $Path -Algorithm SHA256).Hash.ToLowerInvariant()
}

function Test-WebView2Installed {
    $paths = @(
        'HKLM:\SOFTWARE\WOW6432Node\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}',
        'HKLM:\SOFTWARE\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}',
        'HKCU:\Software\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}'
    )
    foreach ($path in $paths) {
        $item = Get-ItemProperty -Path $path -ErrorAction SilentlyContinue
        if ($item -and $item.PSObject.Properties['pv'] -and $item.pv -and $item.pv -ne '0.0.0.0') {
            return $true
        }
    }
    return $false
}

function Install-WebView2IfNeeded {
    if (Test-WebView2Installed) {
        Write-Ok 'WebView2 Runtime уже установлен'
        return
    }

    Write-Step 'Устанавливается WebView2 Runtime'
    $setup = Join-Path $env:TEMP 'MicrosoftEdgeWebview2Setup.exe'
    Save-Download -Url 'https://go.microsoft.com/fwlink/p/?LinkId=2124703' -Destination $setup -Label 'Скачивание WebView2'
    $process = Start-Process -FilePath $setup -ArgumentList '/silent', '/install' -Wait -PassThru
    if ($process.ExitCode -ne 0 -and -not (Test-WebView2Installed)) {
        Write-WarnLine 'WebView2 не установился автоматически. Окно программы может не открыться, пока Runtime не будет установлен.'
        return
    }
    Write-Ok 'WebView2 Runtime установлен'
}

function Get-InteractiveUsers {
    $blocked = @(
        'DefaultAccount', 'WDAGUtilityAccount', 'WsiAccount',
        'Guest', 'Гость', 'Administrator', 'Администратор'
    )

    $enabled = @{}
    try {
        foreach ($user in @(Get-LocalUser)) {
            $enabled[$user.Name] = [bool]$user.Enabled
        }
    }
    catch {
    }

    $result = @()
    $profiles = @(Get-CimInstance Win32_UserProfile | Where-Object { -not $_.Special -and $_.LocalPath })
    foreach ($profile in $profiles) {
        $name = $null
        try {
            $sid = New-Object System.Security.Principal.SecurityIdentifier($profile.SID)
            $account = $sid.Translate([System.Security.Principal.NTAccount]).Value
            $name = $account.Split('\')[-1]
        }
        catch {
            $name = Split-Path $profile.LocalPath -Leaf
        }

        if ([string]::IsNullOrWhiteSpace($name)) { continue }
        if ($blocked -contains $name) { continue }
        if ($enabled.ContainsKey($name) -and -not $enabled[$name]) { continue }
        if (-not (Test-Path $profile.LocalPath)) { continue }

        $result += [pscustomobject]@{
            Name        = $name
            Sid         = $profile.SID
            ProfilePath = $profile.LocalPath
            Loaded      = [bool]$profile.Loaded
        }
    }

    $current = Get-CurrentUserName
    if (-not ($result | Where-Object { $_.Name -eq $current })) {
        $sid = [Security.Principal.WindowsIdentity]::GetCurrent().User.Value
        $result += [pscustomobject]@{
            Name        = $current
            Sid         = $sid
            ProfilePath = $env:USERPROFILE
            Loaded      = $true
        }
    }

    return @($result | Sort-Object @{ Expression = { if ($_.Name -eq $current) { 0 } else { 1 } } }, Name)
}

function Get-UserInstallDir {
    param([string]$ProfilePath)
    return (Join-Path $ProfilePath 'AppData\Local\MouseButtons')
}

function Get-MachineInstallDir {
    return (Join-Path ${env:ProgramFiles} 'MouseButtons')
}

function Get-UserStartMenuDir {
    param([string]$ProfilePath)
    return (Join-Path $ProfilePath 'AppData\Roaming\Microsoft\Windows\Start Menu\Programs')
}

function Get-MachineStartMenuDir {
    return (Join-Path $env:ProgramData 'Microsoft\Windows\Start Menu\Programs')
}

function Read-InstallMarker {
    param([string]$InstallDir)
    $path = Join-Path $InstallDir $script:InstallMarker
    if (-not (Test-Path $path)) { return $null }
    try {
        return Get-Content -Path $path -Raw -Encoding UTF8 | ConvertFrom-Json
    }
    catch {
        return $null
    }
}

function Get-InstalledVersion {
    param([string]$InstallDir)
    $marker = Read-InstallMarker $InstallDir
    if ($marker -and $marker.PSObject.Properties['version'] -and $marker.version) { return [string]$marker.version }

    $versionFile = Join-Path $InstallDir 'version.txt'
    if (Test-Path $versionFile) {
        return (Get-Content $versionFile -Raw).Trim()
    }

    $exe = Join-Path $InstallDir $script:ExeName
    if (Test-Path $exe) {
        $info = [Diagnostics.FileVersionInfo]::GetVersionInfo($exe)
        if ($info.ProductVersion) { return $info.ProductVersion.Split('+')[0] }
        if ($info.FileVersion) { return $info.FileVersion }
    }
    return $null
}

function Find-ExistingInstall {
    $candidates = @()

    if ($PSScriptRoot) {
        $localMarker = Join-Path $PSScriptRoot $script:InstallMarker
        if (Test-Path $localMarker) {
            $marker = Read-InstallMarker $PSScriptRoot
            if ($marker) {
                $candidates += [pscustomobject]@{
                    Scope      = [string]$marker.scope
                    InstallDir = $PSScriptRoot
                    Version    = [string]$marker.version
                    UserName   = [string]$marker.user
                }
                return @($candidates)
            }
        }
    }

    $machineDir = Get-MachineInstallDir
    if (Test-Path (Join-Path $machineDir $script:ExeName)) {
        $candidates += [pscustomobject]@{
            Scope      = 'Machine'
            InstallDir = $machineDir
            Version    = Get-InstalledVersion $machineDir
            UserName   = $null
        }
    }

    $userDir = Get-UserInstallDir $env:USERPROFILE
    if (Test-Path (Join-Path $userDir $script:ExeName)) {
        $candidates += [pscustomobject]@{
            Scope      = 'User'
            InstallDir = $userDir
            Version    = Get-InstalledVersion $userDir
            UserName   = Get-CurrentUserName
        }
    }

    return @($candidates)
}

function Stop-MouseButtonsProcess {
    $processes = @(Get-Process -Name 'MouseButtons' -ErrorAction SilentlyContinue)
    if ($processes.Count -eq 0) { return }
    Write-Step 'Останавливается запущенная программа'
    foreach ($process in $processes) {
        try { $process.CloseMainWindow() | Out-Null } catch { }
    }
    Start-Sleep -Milliseconds 400
    Get-Process -Name 'MouseButtons' -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 300
}

function Copy-AppFiles {
    param(
        [string]$FromDir,
        [string]$ToDir
    )

    New-Item -ItemType Directory -Force -Path $ToDir | Out-Null
    $keep = @('WebView2')
    Get-ChildItem -Path $FromDir -Force | ForEach-Object {
        $target = Join-Path $ToDir $_.Name
        if ($_.PSIsContainer) {
            if (Test-Path $target) { Remove-Item $target -Recurse -Force }
            Copy-Item $_.FullName $target -Recurse -Force
        }
        else {
            Copy-Item $_.FullName $target -Force
        }
    }

    Get-ChildItem -Path $ToDir -Force | Where-Object {
        $keep -notcontains $_.Name -and -not (Test-Path (Join-Path $FromDir $_.Name))
    } | ForEach-Object {
        if ($_.Name -eq $script:InstallMarker) { return }
        Remove-Item $_.FullName -Recurse -Force -ErrorAction SilentlyContinue
    }
}

function Write-InstallMarker {
    param(
        [string]$InstallDir,
        [string]$AppVersion,
        [string]$InstallScope,
        [string]$UserName
    )

    $payload = [ordered]@{
        name       = $script:AppId
        version    = $AppVersion
        scope      = $InstallScope
        user       = $UserName
        installDir = $InstallDir
        repo       = $script:Repo
        updatedAt  = (Get-Date).ToString('o')
    }
    $json = $payload | ConvertTo-Json
    $path = Join-Path $InstallDir $script:InstallMarker
    [IO.File]::WriteAllText($path, $json, (New-Object System.Text.UTF8Encoding $false))
}

function New-AppShortcut {
    param(
        [string]$ShortcutPath,
        [string]$ExePath
    )

    $dir = Split-Path $ShortcutPath -Parent
    New-Item -ItemType Directory -Force -Path $dir | Out-Null
    $shell = New-Object -ComObject WScript.Shell
    $shortcut = $shell.CreateShortcut($ShortcutPath)
    $shortcut.TargetPath = $ExePath
    $shortcut.Arguments = '--show'
    $shortcut.WorkingDirectory = Split-Path $ExePath -Parent
    $shortcut.WindowStyle = 1
    $shortcut.Description = $script:AppName
    $shortcut.IconLocation = "$ExePath,0"
    $shortcut.Save()
}

function Get-UserHivePath {
    param([string]$Sid)
    return "Registry::HKEY_USERS\$Sid"
}

function Mount-UserHive {
    param(
        [string]$Sid,
        [string]$ProfilePath
    )

    $hive = Get-UserHivePath $Sid
    if (Test-Path $hive) {
        return $false
    }

    $ntuser = Join-Path $ProfilePath 'NTUSER.DAT'
    if (-not (Test-Path $ntuser)) {
        Stop-Installer "Не найден профиль пользователя: $ntuser"
    }

    $output = & reg.exe load "HKU\$Sid" $ntuser 2>&1
    if ($LASTEXITCODE -ne 0) {
        Stop-Installer "Не удалось загрузить профиль пользователя: $output"
    }
    return $true
}

function Dismount-UserHive {
    param([string]$Sid)
    [gc]::Collect()
    [gc]::WaitForPendingFinalizers()
    & reg.exe unload "HKU\$Sid" | Out-Null
}

function Set-RegistryString {
    param(
        [string]$Path,
        [string]$Name,
        [string]$Value
    )
    if (-not (Test-Path $Path)) {
        New-Item -Path $Path -Force | Out-Null
    }
    New-ItemProperty -Path $Path -Name $Name -Value $Value -PropertyType String -Force | Out-Null
}

function Add-PathEntry {
    param(
        [string]$Current,
        [string]$Entry
    )
    $parts = @()
    if ($Current) {
        $parts = @($Current.Split(';') | Where-Object { $_ -and $_.Trim() })
    }
    $normalized = $Entry.TrimEnd('\')
    foreach ($part in $parts) {
        if ($part.TrimEnd('\') -ieq $normalized) {
            return ($parts -join ';')
        }
    }
    return (($parts + $Entry) -join ';')
}

function Remove-PathEntry {
    param(
        [string]$Current,
        [string]$Entry
    )
    if (-not $Current) { return '' }
    $normalized = $Entry.TrimEnd('\')
    $parts = @($Current.Split(';') | Where-Object { $_ -and $_.Trim() -and ($_.TrimEnd('\') -ine $normalized) })
    return ($parts -join ';')
}

function Publish-EnvironmentChange {
    try {
        if (-not ('MouseButtons.NativeEnv' -as [type])) {
            Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
namespace MouseButtons {
    public static class NativeEnv {
        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        public static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint Msg, UIntPtr wParam, string lParam, uint fuFlags, uint uTimeout, out UIntPtr lpdwResult);
    }
}
'@
        }
        $result = [UIntPtr]::Zero
        [void][MouseButtons.NativeEnv]::SendMessageTimeout([IntPtr]0xffff, 0x1A, [UIntPtr]::Zero, 'Environment', 2, 5000, [ref]$result)
    }
    catch {
    }
}

function Register-UserInstall {
    param(
        [pscustomobject]$User,
        [string]$InstallDir,
        [string]$AppVersion
    )

    $exe = Join-Path $InstallDir $script:ExeName
    $mounted = $false
    $currentSid = [Security.Principal.WindowsIdentity]::GetCurrent().User.Value
    $useCurrent = ($User.Sid -eq $currentSid)

    try {
        if ($useCurrent) {
            $runKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
            $envKey = 'HKCU:\Environment'
            $uninstallKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\$($script:AppId)"
        }
        else {
            $mounted = Mount-UserHive -Sid $User.Sid -ProfilePath $User.ProfilePath
            $runKey = "Registry::HKEY_USERS\$($User.Sid)\Software\Microsoft\Windows\CurrentVersion\Run"
            $envKey = "Registry::HKEY_USERS\$($User.Sid)\Environment"
            $uninstallKey = "Registry::HKEY_USERS\$($User.Sid)\Software\Microsoft\Windows\CurrentVersion\Uninstall\$($script:AppId)"
        }

        Set-RegistryString -Path $runKey -Name $script:AppId -Value "`"$exe`""

        $currentPath = ''
        $pathProp = Get-ItemProperty -Path $envKey -Name Path -ErrorAction SilentlyContinue
        if ($pathProp) { $currentPath = [string]$pathProp.Path }
        $nextPath = Add-PathEntry -Current $currentPath -Entry $InstallDir
        if (-not (Test-Path $envKey)) { New-Item -Path $envKey -Force | Out-Null }
        New-ItemProperty -Path $envKey -Name Path -Value $nextPath -PropertyType ExpandString -Force | Out-Null

        if (-not (Test-Path $uninstallKey)) { New-Item -Path $uninstallKey -Force | Out-Null }
        $uninstall = "powershell.exe -NoProfile -ExecutionPolicy Bypass -File `"$(Join-Path $InstallDir 'install.ps1')`" -Uninstall -NonInteractive"
        Set-RegistryString $uninstallKey 'DisplayName' $script:AppName
        Set-RegistryString $uninstallKey 'DisplayVersion' $AppVersion
        Set-RegistryString $uninstallKey 'Publisher' $script:RepoOwner
        Set-RegistryString $uninstallKey 'InstallLocation' $InstallDir
        Set-RegistryString $uninstallKey 'DisplayIcon' $exe
        Set-RegistryString $uninstallKey 'UninstallString' $uninstall
        New-ItemProperty -Path $uninstallKey -Name NoModify -Value 1 -PropertyType DWord -Force | Out-Null
        New-ItemProperty -Path $uninstallKey -Name NoRepair -Value 1 -PropertyType DWord -Force | Out-Null

        $shortcut = Join-Path (Get-UserStartMenuDir $User.ProfilePath) "$($script:AppName).lnk"
        New-AppShortcut -ShortcutPath $shortcut -ExePath $exe
    }
    finally {
        if ($mounted) { Dismount-UserHive -Sid $User.Sid }
    }
}

function Register-MachineInstall {
    param(
        [string]$InstallDir,
        [string]$AppVersion
    )

    $exe = Join-Path $InstallDir $script:ExeName
    $runKey = 'HKLM:\Software\Microsoft\Windows\CurrentVersion\Run'
    Set-RegistryString -Path $runKey -Name $script:AppId -Value "`"$exe`""

    $envKey = 'HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager\Environment'
    $currentPath = [string](Get-ItemProperty -Path $envKey -Name Path).Path
    $nextPath = Add-PathEntry -Current $currentPath -Entry $InstallDir
    New-ItemProperty -Path $envKey -Name Path -Value $nextPath -PropertyType ExpandString -Force | Out-Null

    $uninstallKey = "HKLM:\Software\Microsoft\Windows\CurrentVersion\Uninstall\$($script:AppId)"
    if (-not (Test-Path $uninstallKey)) { New-Item -Path $uninstallKey -Force | Out-Null }
    $uninstall = "powershell.exe -NoProfile -ExecutionPolicy Bypass -File `"$(Join-Path $InstallDir 'install.ps1')`" -Uninstall"
    Set-RegistryString $uninstallKey 'DisplayName' $script:AppName
    Set-RegistryString $uninstallKey 'DisplayVersion' $AppVersion
    Set-RegistryString $uninstallKey 'Publisher' $script:RepoOwner
    Set-RegistryString $uninstallKey 'InstallLocation' $InstallDir
    Set-RegistryString $uninstallKey 'DisplayIcon' $exe
    Set-RegistryString $uninstallKey 'UninstallString' $uninstall
    New-ItemProperty -Path $uninstallKey -Name NoModify -Value 1 -PropertyType DWord -Force | Out-Null
    New-ItemProperty -Path $uninstallKey -Name NoRepair -Value 1 -PropertyType DWord -Force | Out-Null

    $shortcut = Join-Path (Get-MachineStartMenuDir) "$($script:AppName).lnk"
    New-AppShortcut -ShortcutPath $shortcut -ExePath $exe
    Publish-EnvironmentChange
}

function Unregister-UserInstall {
    param([pscustomobject]$User, [string]$InstallDir)

    $mounted = $false
    $currentSid = [Security.Principal.WindowsIdentity]::GetCurrent().User.Value
    $useCurrent = ($User.Sid -eq $currentSid)
    try {
        if ($useCurrent) {
            Remove-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name $script:AppId -ErrorAction SilentlyContinue
            $envKey = 'HKCU:\Environment'
            $uninstallKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\$($script:AppId)"
        }
        else {
            $mounted = Mount-UserHive -Sid $User.Sid -ProfilePath $User.ProfilePath
            Remove-ItemProperty -Path "Registry::HKEY_USERS\$($User.Sid)\Software\Microsoft\Windows\CurrentVersion\Run" -Name $script:AppId -ErrorAction SilentlyContinue
            $envKey = "Registry::HKEY_USERS\$($User.Sid)\Environment"
            $uninstallKey = "Registry::HKEY_USERS\$($User.Sid)\Software\Microsoft\Windows\CurrentVersion\Uninstall\$($script:AppId)"
        }

        $pathProp = Get-ItemProperty -Path $envKey -Name Path -ErrorAction SilentlyContinue
        if ($pathProp) {
            $nextPath = Remove-PathEntry -Current ([string]$pathProp.Path) -Entry $InstallDir
            New-ItemProperty -Path $envKey -Name Path -Value $nextPath -PropertyType ExpandString -Force | Out-Null
        }
        if (Test-Path $uninstallKey) { Remove-Item $uninstallKey -Recurse -Force }

        $shortcut = Join-Path (Get-UserStartMenuDir $User.ProfilePath) "$($script:AppName).lnk"
        if (Test-Path $shortcut) { Remove-Item $shortcut -Force }
    }
    finally {
        if ($mounted) { Dismount-UserHive -Sid $User.Sid }
    }
}

function Unregister-MachineInstall {
    param([string]$InstallDir)
    Remove-ItemProperty -Path 'HKLM:\Software\Microsoft\Windows\CurrentVersion\Run' -Name $script:AppId -ErrorAction SilentlyContinue
    $envKey = 'HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager\Environment'
    $currentPath = [string](Get-ItemProperty -Path $envKey -Name Path).Path
    $nextPath = Remove-PathEntry -Current $currentPath -Entry $InstallDir
    New-ItemProperty -Path $envKey -Name Path -Value $nextPath -PropertyType ExpandString -Force | Out-Null
    $uninstallKey = "HKLM:\Software\Microsoft\Windows\CurrentVersion\Uninstall\$($script:AppId)"
    if (Test-Path $uninstallKey) { Remove-Item $uninstallKey -Recurse -Force }
    $shortcut = Join-Path (Get-MachineStartMenuDir) "$($script:AppName).lnk"
    if (Test-Path $shortcut) { Remove-Item $shortcut -Force }
    Publish-EnvironmentChange
}

function Get-PackageRoot {
    param([string]$ExtractDir)
    $exe = Get-ChildItem -Path $ExtractDir -Filter $script:ExeName -Recurse | Select-Object -First 1
    if (-not $exe) {
        Stop-Installer "В пакете нет $($script:ExeName)."
    }
    return $exe.Directory.FullName
}

function Expand-AppPackage {
    param(
        [string]$ZipPath,
        [string]$Destination
    )
    if (Test-Path $Destination) { Remove-Item $Destination -Recurse -Force }
    New-Item -ItemType Directory -Force -Path $Destination | Out-Null
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [IO.Compression.ZipFile]::ExtractToDirectory($ZipPath, $Destination)
    return Get-PackageRoot $Destination
}

function Copy-InstallerSupportFiles {
    param(
        [string]$PackageDir,
        [string]$InstallDir
    )

    $support = @('install.ps1', 'update.ps1', 'mousebuttons.ps1', 'mousebuttons.cmd', 'version.txt')
    foreach ($name in $support) {
        $fromPackage = Join-Path $PackageDir $name
        if (Test-Path $fromPackage) {
            Copy-Item $fromPackage (Join-Path $InstallDir $name) -Force
        }
    }

    $candidates = @()
    if ($PSScriptRoot) {
        $candidates += $PSScriptRoot
        $candidates += (Join-Path $PSScriptRoot 'scripts')
    }
    if ($script:PackageSource) {
        $candidates += $script:PackageSource
        $candidates += (Join-Path $script:PackageSource 'scripts')
        $parent = Split-Path $script:PackageSource -Parent
        if ($parent) {
            $candidates += $parent
            $candidates += (Join-Path $parent 'scripts')
        }
    }

    foreach ($name in @('install.ps1', 'update.ps1', 'mousebuttons.ps1', 'mousebuttons.cmd')) {
        $dest = Join-Path $InstallDir $name
        if (Test-Path $dest) { continue }
        foreach ($root in $candidates) {
            $src = Join-Path $root $name
            if (Test-Path $src) {
                Copy-Item $src $dest -Force
                break
            }
        }
    }

    if (-not (Test-Path (Join-Path $InstallDir 'install.ps1'))) {
        $tmp = Join-Path $env:TEMP 'mousebuttons-install.ps1'
        Get-RemoteInstallScript -Destination $tmp
        Copy-Item $tmp (Join-Path $InstallDir 'install.ps1') -Force
    }

    if (-not (Test-Path (Join-Path $InstallDir 'mousebuttons.cmd'))) {
        $cmd = @"
@echo off
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0mousebuttons.ps1" %*
"@
        [IO.File]::WriteAllText((Join-Path $InstallDir 'mousebuttons.cmd'), $cmd, [Text.Encoding]::ASCII)
    }

    if (-not (Test-Path (Join-Path $InstallDir 'mousebuttons.ps1'))) {
        Stop-Installer 'В пакет не попала команда mousebuttons.ps1.'
    }

    foreach ($name in @('install.ps1', 'update.ps1', 'mousebuttons.ps1')) {
        Save-ScriptWithBom -Path (Join-Path $InstallDir $name)
    }
}

function Get-PackagePayload {
    param([string]$WorkDir)

    if ($script:PackageSource) {
        if (-not (Test-Path $script:PackageSource)) {
            Stop-Installer "Локальный источник не найден: $($script:PackageSource)"
        }
        $root = Get-PackageRoot $script:PackageSource
        $ver = $Version
        if (-not $ver) { $ver = Get-InstalledVersion $root }
        if (-not $ver) { $ver = '0.0.0' }
        return [pscustomobject]@{ Version = $ver; PackageDir = $root; Release = $null }
    }

    $release = Get-LatestRelease
    $asset = Get-ReleaseAsset -Release $release -Name $script:ZipName
    if (-not $asset) {
        Stop-Installer "В релизе $($release.tag_name) нет файла $($script:ZipName)."
    }

    $zipPath = Join-Path $WorkDir $script:ZipName
    Save-Download -Url $asset.browser_download_url -Destination $zipPath -Label "Скачивание $($release.tag_name)"

    $checksumAsset = Get-ReleaseAsset -Release $release -Name 'checksums.sha256'
    if ($checksumAsset) {
        $sumPath = Join-Path $WorkDir 'checksums.sha256'
        Invoke-WebRequest -Uri $checksumAsset.browser_download_url -OutFile $sumPath -UseBasicParsing -Headers @{ 'User-Agent' = $script:UserAgent }
        $expected = $null
        foreach ($line in Get-Content $sumPath) {
            if ($line -match [regex]::Escape($script:ZipName)) {
                $expected = ($line -split '\s+')[0].ToLowerInvariant()
                break
            }
        }
        if ($expected) {
            $actual = Get-FileSha256 $zipPath
            if ($actual -ne $expected) {
                Stop-Installer 'Контрольная сумма скачанного архива не совпала.'
            }
            Write-Ok 'Контрольная сумма архива совпала'
        }
    }

    $extractDir = Join-Path $WorkDir 'extract'
    Write-Step 'Распаковка архива'
    $packageDir = Expand-AppPackage -ZipPath $zipPath -Destination $extractDir
    Write-Ok 'Архив распакован'

    $ver = $release.tag_name.TrimStart('v', 'V')
    $versionFile = Join-Path $packageDir 'version.txt'
    if (Test-Path $versionFile) {
        $fileVer = (Get-Content $versionFile -Raw).Trim()
        if ($fileVer) { $ver = $fileVer }
    }

    return [pscustomobject]@{ Version = $ver; PackageDir = $packageDir; Release = $release }
}

function Save-ResumeState {
    param($State)
    $path = Join-Path $env:TEMP 'mousebuttons-install-resume.json'
    $State | ConvertTo-Json | Set-Content -Path $path -Encoding UTF8
    return $path
}

function Read-ResumeState {
    param([string]$Path)
    return Get-Content -Path $Path -Raw -Encoding UTF8 | ConvertFrom-Json
}

function Get-SelfScriptPath {
    if ($PSCommandPath) { return $PSCommandPath }
    if ($MyInvocation.MyCommand.Path) { return $MyInvocation.MyCommand.Path }
    return $null
}

function Request-Elevation {
    param($State)

    Write-Host ''
    Write-WarnLine 'Для этого варианта нужны права администратора. Сейчас откроется запрос Windows.'
    $resume = Save-ResumeState $State
    $self = Get-SelfScriptPath
    if (-not $self) {
        $self = Join-Path $env:TEMP 'mousebuttons-install.ps1'
        Get-RemoteInstallScript -Destination $self
    }

    $argList = @(
        '-NoProfile'
        '-ExecutionPolicy Bypass'
        "-File `"$self`""
        "-ResumeFile `"$resume`""
    )
    if ($script:PackageSource) { $argList += "-SourceDir `"$($script:PackageSource)`"" }
    if ($NonInteractive) { $argList += '-NonInteractive' }

    $process = Start-Process -FilePath 'powershell.exe' -Verb RunAs -ArgumentList ($argList -join ' ') -Wait -PassThru
    exit $process.ExitCode
}

function Resolve-InstallTarget {
    param($Resume)

    if ($Resume) {
        return [pscustomobject]@{
            Scope       = [string]$Resume.scope
            UserName    = [string]$Resume.userName
            Sid         = [string]$Resume.sid
            ProfilePath = [string]$Resume.profilePath
        }
    }

    $users = @(Get-InteractiveUsers)
    if ($Scope -eq 'Machine') {
        return [pscustomobject]@{ Scope = 'Machine'; UserName = ''; Sid = ''; ProfilePath = '' }
    }
    if ($Scope -eq 'User' -or $TargetUser) {
        $name = $TargetUser
        if (-not $name) { $name = Get-CurrentUserName }
        $match = $users | Where-Object { $_.Name -eq $name } | Select-Object -First 1
        if (-not $match) { Stop-Installer "Пользователь '$name' не найден." }
        return [pscustomobject]@{
            Scope       = 'User'
            UserName    = $match.Name
            Sid         = $match.Sid
            ProfilePath = $match.ProfilePath
        }
    }

    $options = @('Для всех пользователей этого компьютера')
    foreach ($user in $users) {
        $label = $user.Name
        if ($user.Name -eq (Get-CurrentUserName)) { $label = "$($user.Name)  ·  текущий пользователь" }
        $options += $label
    }

    $defaultIndex = 1
    if ($users.Count -eq 0) { $defaultIndex = 0 }
    $choice = Read-MenuChoice -Title 'Для какого пользователя установить программу?' -Options $options -DefaultIndex $defaultIndex
    if ($choice -eq 0) {
        return [pscustomobject]@{ Scope = 'Machine'; UserName = ''; Sid = ''; ProfilePath = '' }
    }

    $selected = $users[$choice - 1]
    return [pscustomobject]@{
        Scope       = 'User'
        UserName    = $selected.Name
        Sid         = $selected.Sid
        ProfilePath = $selected.ProfilePath
    }
}

function Test-TargetNeedsAdmin {
    param($Target)
    if ($Target.Scope -eq 'Machine') { return $true }
    $currentSid = [Security.Principal.WindowsIdentity]::GetCurrent().User.Value
    return $Target.Sid -ne $currentSid
}

function Install-ForTarget {
    param(
        $Target,
        $Payload
    )

    if ($Target.Scope -eq 'Machine') {
        $installDir = Get-MachineInstallDir
        $userName = ''
    }
    else {
        $installDir = Get-UserInstallDir $Target.ProfilePath
        $userName = $Target.UserName
    }

    Write-Host ''
    Write-InfoLine 'Версия' $Payload.Version
    if ($Target.Scope -eq 'Machine') {
        Write-InfoLine 'Куда' 'Все пользователи'
        Write-InfoLine 'Папка' $installDir
    }
    else {
        Write-InfoLine 'Куда' $Target.UserName
        Write-InfoLine 'Папка' $installDir
    }
    Write-Host ''

    Stop-MouseButtonsProcess
    Write-Step 'Копирование файлов программы'
    Copy-AppFiles -FromDir $Payload.PackageDir -ToDir $installDir
    Copy-InstallerSupportFiles -PackageDir $Payload.PackageDir -InstallDir $installDir
    Write-InstallMarker -InstallDir $installDir -AppVersion $Payload.Version -InstallScope $Target.Scope -UserName $userName
    Write-Ok 'Файлы программы установлены'

    Install-WebView2IfNeeded

    Write-Step 'Автозагрузка, меню Пуск и команда обновления'
    if ($Target.Scope -eq 'Machine') {
        Register-MachineInstall -InstallDir $installDir -AppVersion $Payload.Version
    }
    else {
        $user = [pscustomobject]@{
            Name        = $Target.UserName
            Sid         = $Target.Sid
            ProfilePath = $Target.ProfilePath
        }
        Register-UserInstall -User $user -InstallDir $installDir -AppVersion $Payload.Version
    }
    Write-Ok 'Программа добавлена в автозагрузку и меню Пуск'

    $env:Path = "$installDir;$env:Path"

    $currentSid = [Security.Principal.WindowsIdentity]::GetCurrent().User.Value
    if ($Target.Scope -eq 'User' -and $Target.Sid -eq $currentSid) {
        Start-Process -FilePath (Join-Path $installDir $script:ExeName) -ArgumentList '--show'
        Write-Ok 'Программа запущена'
    }
    elseif ($Target.Scope -eq 'Machine') {
        Start-Process -FilePath (Join-Path $installDir $script:ExeName) -ArgumentList '--show'
        Write-Ok 'Программа запущена'
    }

    Write-Host ''
    Write-Rule
    Write-Host ''
    Write-Ok "$($script:AppName) $($Payload.Version) установлена"
    Write-Host ''
    Write-Ansi '  Проверить обновление:' '38;2;150;150;150'
    Write-Ansi '    mousebuttons check' '38;2;80;220;200'
    Write-Ansi '  Обновить:' '38;2;150;150;150'
    Write-Ansi '    mousebuttons update' '38;2;80;220;200'
    Write-Host ''
    Write-Ansi '  Если команда mousebuttons не находится, откройте новое окно PowerShell.' '38;2;150;150;150'
    Write-Host ''
}

function Invoke-Install {
    param($Resume)

    Write-Banner 'установка из GitHub'
    Write-InfoLine 'Источник' "github.com/$($script:Repo)"
    if ($script:PackageSource) { Write-InfoLine 'Пакет' $script:PackageSource }

    if (-not $script:PackageSource) {
        $release = Get-LatestRelease
        $asset = Get-ReleaseAsset -Release $release -Name $script:ZipName
        if (-not $asset) {
            Stop-Installer "В релизе $($release.tag_name) нет файла $($script:ZipName)."
        }
        Write-InfoLine 'Версия' ($release.tag_name.TrimStart('v', 'V'))
    }

    $target = Resolve-InstallTarget -Resume $Resume
    if ((Test-TargetNeedsAdmin $target) -and -not (Test-Administrator)) {
        Request-Elevation @{
            action      = 'install'
            scope       = $target.Scope
            userName    = $target.UserName
            sid         = $target.Sid
            profilePath = $target.ProfilePath
            sourceDir   = $script:PackageSource
        }
    }

    $work = Join-Path $env:TEMP ("mousebuttons-setup-" + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Force -Path $work | Out-Null
    try {
        $payload = Get-PackagePayload -WorkDir $work
        Install-ForTarget -Target $target -Payload $payload
    }
    finally {
        Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue
    }
}

function Get-PreferredInstall {
    $installs = @(Find-ExistingInstall)
    if ($installs.Count -eq 0) { return $null }
    $machine = $installs | Where-Object { $_.Scope -eq 'Machine' } | Select-Object -First 1
    if ($machine) { return $machine }
    return $installs[0]
}

function Invoke-CheckUpdate {
    Write-Banner 'проверка обновлений'
    $install = Get-PreferredInstall
    $installed = $null
    if ($install) {
        $installed = $install.Version
        Write-InfoLine 'Сейчас' $(if ($installed) { $installed } else { 'неизвестно' })
        Write-InfoLine 'Папка' $install.InstallDir
    }
    else {
        Write-InfoLine 'Сейчас' 'программа не установлена'
    }

    if ($script:PackageSource) {
        $latest = $Version
        if (-not $latest) { $latest = Get-InstalledVersion $script:PackageSource }
        Write-InfoLine 'Доступна' $latest
    }
    else {
        $release = Get-LatestRelease
        $latest = $release.tag_name.TrimStart('v', 'V')
        Write-InfoLine 'GitHub' $latest
        Write-InfoLine 'Релиз' $release.html_url
    }

    Write-Host ''
    $currentVer = ConvertTo-AppVersion $installed
    $latestVer = ConvertTo-AppVersion $latest
    if (-not $install) {
        Write-WarnLine 'Программа ещё не установлена. Запустите install.ps1.'
    }
    elseif ($currentVer -and $latestVer -and $latestVer -gt $currentVer) {
        Write-WarnLine "Доступно обновление: $installed  →  $latest"
        Write-Host ''
        Write-Ansi '  Обновить можно командой:' '38;2;150;150;150'
        Write-Ansi '    mousebuttons update' '38;2;80;220;200'
    }
    elseif ($currentVer -and $latestVer -and $latestVer -eq $currentVer) {
        Write-Ok "Установлена последняя версия $installed"
    }
    elseif ($currentVer -and $latestVer -and $latestVer -lt $currentVer) {
        Write-Ok "Локальная версия $installed новее опубликованной $latest"
    }
    else {
        Write-WarnLine 'Не удалось сравнить версии.'
    }
    Write-Host ''
}

function Invoke-Update {
    param($Resume)

    Write-Banner 'обновление из GitHub'
    $install = Get-PreferredInstall
    if ($Resume -and $Resume.installDir) {
        $install = [pscustomobject]@{
            Scope      = [string]$Resume.scope
            InstallDir = [string]$Resume.installDir
            Version    = [string]$Resume.version
            UserName   = [string]$Resume.userName
        }
    }
    if (-not $install) {
        Stop-Installer 'Программа не установлена. Сначала выполните установку.'
    }

    Write-InfoLine 'Сейчас' $(if ($install.Version) { $install.Version } else { 'неизвестно' })
    Write-InfoLine 'Папка' $install.InstallDir

    if ($install.Scope -eq 'Machine' -and -not (Test-Administrator)) {
        Request-Elevation @{
            action     = 'update'
            scope      = 'Machine'
            installDir = $install.InstallDir
            version    = $install.Version
            userName   = $install.UserName
            sourceDir  = $script:PackageSource
        }
    }

    $work = Join-Path $env:TEMP ("mousebuttons-update-" + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Force -Path $work | Out-Null
    try {
        $payload = Get-PackagePayload -WorkDir $work
        $currentVer = ConvertTo-AppVersion $install.Version
        $latestVer = ConvertTo-AppVersion $payload.Version
        Write-InfoLine 'Доступна' $payload.Version
        Write-Host ''

        if ($currentVer -and $latestVer -and $latestVer -le $currentVer -and -not $script:PackageSource) {
            Write-Ok "Обновление не требуется. Установлена версия $($install.Version)."
            Write-Host ''
            return
        }

        if ($latestVer -and $currentVer -and $latestVer -gt $currentVer) {
            Write-Step "Обновление $($install.Version)  →  $($payload.Version)"
        }
        else {
            Write-Step "Переустановка файлов версии $($payload.Version)"
        }

        Stop-MouseButtonsProcess
        Copy-AppFiles -FromDir $payload.PackageDir -ToDir $install.InstallDir
        Copy-InstallerSupportFiles -PackageDir $payload.PackageDir -InstallDir $install.InstallDir
        $userName = $install.UserName
        Write-InstallMarker -InstallDir $install.InstallDir -AppVersion $payload.Version -InstallScope $install.Scope -UserName $userName

        if ($install.Scope -eq 'Machine') {
            Register-MachineInstall -InstallDir $install.InstallDir -AppVersion $payload.Version
        }
        else {
            $users = @(Get-InteractiveUsers)
            $user = $users | Where-Object { $_.Name -eq $userName } | Select-Object -First 1
            if (-not $user) {
                $user = [pscustomobject]@{
                    Name        = Get-CurrentUserName
                    Sid         = [Security.Principal.WindowsIdentity]::GetCurrent().User.Value
                    ProfilePath = $env:USERPROFILE
                }
            }
            Register-UserInstall -User $user -InstallDir $install.InstallDir -AppVersion $payload.Version
        }

        Start-Process -FilePath (Join-Path $install.InstallDir $script:ExeName)
        Write-Host ''
        Write-Ok "Обновлено до $($payload.Version)"
        Write-Host ''
    }
    finally {
        Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue
    }
}

function Invoke-Uninstall {
    param($Resume)

    Write-Banner 'удаление'
    $install = Get-PreferredInstall
    if ($Resume -and $Resume.installDir) {
        $install = [pscustomobject]@{
            Scope      = [string]$Resume.scope
            InstallDir = [string]$Resume.installDir
            Version    = [string]$Resume.version
            UserName   = [string]$Resume.userName
        }
    }
    if (-not $install) {
        Stop-Installer 'Установленная копия не найдена.'
    }

    Write-InfoLine 'Папка' $install.InstallDir
    if ($install.Version) { Write-InfoLine 'Версия' $install.Version }

    if (-not $NonInteractive -and (Test-InteractiveConsole) -and -not $Resume) {
        $choice = Read-MenuChoice -Title 'Удалить программу?' -Options @('Да, удалить', 'Нет, оставить') -DefaultIndex 1
        if ($choice -ne 0) {
            Write-WarnLine 'Удаление отменено.'
            return
        }
    }

    if ($install.Scope -eq 'Machine' -and -not (Test-Administrator)) {
        Request-Elevation @{
            action     = 'uninstall'
            scope      = 'Machine'
            installDir = $install.InstallDir
            version    = $install.Version
            userName   = $install.UserName
        }
    }

    Stop-MouseButtonsProcess
    if ($install.Scope -eq 'Machine') {
        Unregister-MachineInstall -InstallDir $install.InstallDir
    }
    else {
        $users = @(Get-InteractiveUsers)
        $user = $users | Where-Object { $_.Name -eq $install.UserName } | Select-Object -First 1
        if (-not $user) {
            $user = [pscustomobject]@{
                Name        = Get-CurrentUserName
                Sid         = [Security.Principal.WindowsIdentity]::GetCurrent().User.Value
                ProfilePath = $env:USERPROFILE
            }
        }
        Unregister-UserInstall -User $user -InstallDir $install.InstallDir
    }

    Get-ChildItem -Path $install.InstallDir -Force -ErrorAction SilentlyContinue | Where-Object {
        $_.Name -ne 'WebView2'
    } | Remove-Item -Recurse -Force -ErrorAction SilentlyContinue

    $left = @(Get-ChildItem -Path $install.InstallDir -Force -ErrorAction SilentlyContinue)
    if ($left.Count -eq 0) {
        Remove-Item $install.InstallDir -Force -ErrorAction SilentlyContinue
    }

    Write-Host ''
    Write-Ok 'Программа удалена. Назначения клавиш в профиле сохранены.'
    Write-Host ''
}

function Invoke-ShowVersion {
    $install = Get-PreferredInstall
    if ($install -and $install.Version) {
        Write-Output $install.Version
        return
    }
    Write-Output 'не установлена'
}

function Invoke-MouseButtonsSetup {
    Enable-InstallerConsole

    $resume = $null
    if ($ResumeFile) {
        if (-not (Test-Path $ResumeFile)) {
            Stop-Installer 'Не найден файл продолжения установки.'
        }
        $resume = Read-ResumeState $ResumeFile
        if ($resume.PSObject.Properties['sourceDir'] -and $resume.sourceDir -and -not $script:PackageSource) {
            $script:PackageSource = [string]$resume.sourceDir
        }
        Remove-Item $ResumeFile -Force -ErrorAction SilentlyContinue
    }

    if ($ShowVersion) { Invoke-ShowVersion; return }
    if ($CheckUpdate -or ($resume -and $resume.action -eq 'check')) { Invoke-CheckUpdate; return }
    if ($Uninstall -or ($resume -and $resume.action -eq 'uninstall')) { Invoke-Uninstall -Resume $resume; return }
    if ($Update -or ($resume -and $resume.action -eq 'update')) { Invoke-Update -Resume $resume; return }
    Invoke-Install -Resume $resume
}

if ($MyInvocation.InvocationName -ne '.') {
    try {
        Invoke-MouseButtonsSetup
    }
    finally {
        $ErrorActionPreference = $script:PreviousErrorAction
        $ProgressPreference = $script:PreviousProgress
    }
}
