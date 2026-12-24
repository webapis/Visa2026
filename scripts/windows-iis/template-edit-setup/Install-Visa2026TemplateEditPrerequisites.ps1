#Requires -Version 5.1
<#
.SYNOPSIS
  Check what the Visa2026 Sync button needs on this PC, and install or configure what is missing.

.DESCRIPTION
  Runs before the add-in is registered. Checks:
    - PowerShell is not locked down, and this window runs as the Windows user who uses Word
    - Word or Excel desktop is installed (reports 32-bit or 64-bit)
    - Word and Excel are closed
    - .NET Framework 4.7.2 or later. When missing, .NET Framework 4.8 is installed: from an
      ndp48*.exe placed next to this script, otherwise downloaded from Microsoft. Windows asks
      for an administrator for that step only.
    - Office policies that block the add-in. Those are reported, never changed.
    - A previous crash that made Office disable the add-in. That entry is removed.

  -CheckOnly reports and changes nothing.
#>
[CmdletBinding()]
param(
    [switch]$CheckOnly
)

$ErrorActionPreference = "Stop"

# 4.7.2. The add-in references System.Net.Http 4.2.0.0.
$minimumNetRelease = 461808
$netDownloadUrl = "https://go.microsoft.com/fwlink/?linkid=2088631"

function Write-Check {
    param(
        [ValidateSet("OK", "FIXED", "WARN", "MISSING")][string]$State,
        [string]$Message
    )
    $color = switch ($State) { "OK" { "Green" } "FIXED" { "Cyan" } "WARN" { "Yellow" } default { "Red" } }
    Write-Host ("  [{0}] {1}" -f $State, $Message) -ForegroundColor $color
}

function Get-NetRelease {
    $key = "HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full"
    $release = (Get-ItemProperty -LiteralPath $key -Name "Release" -ErrorAction SilentlyContinue).Release
    if ($null -eq $release) { return 0 }
    return [int]$release
}

function Get-OfficeAppPath {
    param([string]$Exe)
    foreach ($root in @("HKCU:", "HKLM:")) {
        $key = "$root\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\$Exe"
        if (Test-Path -LiteralPath $key) {
            $path = [string](Get-Item -LiteralPath $key).GetValue("")
            $path = $path.Trim('"')
            if ($path -and (Test-Path -LiteralPath $path)) { return $path }
        }
    }
    return $null
}

function Get-ExeBitness {
    param([string]$Path)
    $share = [System.IO.FileShare]"ReadWrite, Delete"
    $stream = New-Object System.IO.FileStream($Path, [System.IO.FileMode]::Open, [System.IO.FileAccess]::Read, $share)
    try {
        $reader = New-Object System.IO.BinaryReader($stream)
        $stream.Position = 0x3C
        $stream.Position = $reader.ReadInt32() + 4
        if ($reader.ReadUInt16() -eq 0x014C) { return "32-bit" }
        return "64-bit"
    }
    finally {
        $stream.Dispose()
    }
}

function Install-NetFramework48 {
    $installer = Get-ChildItem -LiteralPath $PSScriptRoot -Filter "ndp48*.exe" -File -ErrorAction SilentlyContinue |
        Select-Object -First 1 -ExpandProperty FullName
    $downloaded = $false
    if (-not $installer) {
        $installer = Join-Path $env:TEMP "Visa2026-ndp48-x86-x64-allos-enu.exe"
        Write-Host "  Downloading .NET Framework 4.8 from Microsoft (about 116 MB)..."
        [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
        $previous = $ProgressPreference
        $ProgressPreference = "SilentlyContinue"
        try {
            [System.Net.WebRequest]::DefaultWebProxy.Credentials = [System.Net.CredentialCache]::DefaultCredentials
            Invoke-WebRequest -Uri $netDownloadUrl -OutFile $installer -UseBasicParsing
            $downloaded = $true
        }
        catch {
            throw ("Could not download .NET Framework 4.8: " + $_.Exception.Message +
                " On a PC with internet, download $netDownloadUrl, copy the ndp48 .exe next to Install.cmd, and run Install.cmd again.")
        }
        finally {
            $ProgressPreference = $previous
        }
    }

    try {
        $signature = Get-AuthenticodeSignature -LiteralPath $installer
        if ($signature.Status -ne "Valid" -or $signature.SignerCertificate.Subject -notmatch "O=Microsoft Corporation") {
            throw "The .NET Framework installer is not signed by Microsoft. It was not run: $installer"
        }

        Write-Host "  Installing .NET Framework 4.8. Windows will ask for an administrator. This can take several minutes..."
        try {
            $process = Start-Process -FilePath $installer -ArgumentList "/q", "/norestart" -Verb RunAs -Wait -PassThru
        }
        catch {
            throw "The .NET Framework install was not started. An administrator has to approve it. Ask IT to install .NET Framework 4.8, then run Install.cmd again."
        }

        if ($process.ExitCode -notin @(0, 1641, 3010)) {
            throw ("The .NET Framework 4.8 install failed (code " + $process.ExitCode + "). Ask IT to install it, then run Install.cmd again.")
        }
        return ($process.ExitCode -ne 0)
    }
    finally {
        if ($downloaded) { Remove-Item -LiteralPath $installer -Force -ErrorAction SilentlyContinue }
    }
}

Write-Host ""
Write-Host "Checking this PC" -ForegroundColor Cyan

# PowerShell lockdown (AppLocker / WDAC) blocks the .NET calls the installer makes.
if ($ExecutionContext.SessionState.LanguageMode -ne "FullLanguage") {
    throw "PowerShell is restricted by company policy on this PC. Ask IT to allow this installer."
}

# The add-in is registered per Windows user. An administrator window under another account registers it for the wrong one.
$sessionId = (Get-Process -Id $PID).SessionId
$desktopUser = $null
try {
    $explorer = Get-CimInstance Win32_Process -Filter "Name='explorer.exe' AND SessionId=$sessionId" | Select-Object -First 1
    if ($explorer) {
        $sid = (Invoke-CimMethod -InputObject $explorer -MethodName GetOwnerSid).Sid
        if ($sid) { $desktopUser = $sid }
    }
}
catch {
    $desktopUser = $null
}
$currentIdentity = [Security.Principal.WindowsIdentity]::GetCurrent()
if ($desktopUser -and $desktopUser -ne $currentIdentity.User.Value) {
    throw ("This window runs as " + $currentIdentity.Name + ", not as the signed-in user. Double-click Install.cmd normally. Do not use Run as administrator.")
}
Write-Check OK ("Windows user: " + $currentIdentity.Name)

# Office
$found = 0
foreach ($app in @(@{ Name = "Word"; Exe = "Winword.exe" }, @{ Name = "Excel"; Exe = "excel.exe" })) {
    $path = Get-OfficeAppPath $app.Exe
    if ($path) {
        $found++
        Write-Check OK ("{0} {1}: {2}" -f $app.Name, (Get-ExeBitness $path), $path)
    }
    else {
        Write-Check WARN ($app.Name + " desktop was not found.")
    }
}
if ($found -eq 0) {
    throw "Word and Excel desktop are not installed. Install Microsoft Office, then run Install.cmd again."
}

# .NET Framework
$release = Get-NetRelease
if ($release -ge $minimumNetRelease) {
    Write-Check OK ".NET Framework 4.7.2 or later (release $release)"
}
elseif ($CheckOnly) {
    Write-Check MISSING ".NET Framework 4.7.2 or later"
}
else {
    Write-Check MISSING ".NET Framework 4.7.2 or later. Installing 4.8."
    $needsRestart = Install-NetFramework48
    if ($needsRestart) {
        throw ".NET Framework 4.8 was installed. Restart Windows, then run Install.cmd again."
    }
    if ((Get-NetRelease) -lt $minimumNetRelease) {
        throw ".NET Framework 4.8 did not install. Ask IT to install it, then run Install.cmd again."
    }
    Write-Check FIXED ".NET Framework 4.8 installed"
}

# Word and Excel read the add-in list only when they start, and they lock its DLL while open.
if ($CheckOnly) {
    if (Get-Process -Name WINWORD, EXCEL -ErrorAction SilentlyContinue | Where-Object { $_.SessionId -eq $sessionId }) {
        Write-Check WARN "Word or Excel is open."
    }
}
else {
    while (Get-Process -Name WINWORD, EXCEL -ErrorAction SilentlyContinue | Where-Object { $_.SessionId -eq $sessionId }) {
        Write-Check WARN "Word or Excel is open. Save your work and close every Word and Excel window."
        Read-Host "  Press Enter when they are closed (Ctrl+C to stop)" | Out-Null
    }
    Write-Check OK "Word and Excel are closed"
}

# Policies are set by IT. Report them; a per-user installer must not work around them.
$blocked = $false
foreach ($app in @("Word", "Excel")) {
    foreach ($hive in @("HKCU:", "HKLM:")) {
        $security = Get-ItemProperty -LiteralPath "$hive\Software\Policies\Microsoft\Office\16.0\$app\Security" -ErrorAction SilentlyContinue
        if ($security.DisableAllAddins -eq 1) {
            $blocked = $true
            Write-Check WARN "$app - company policy turns off all add-ins. Ask IT to allow Visa2026 Sync."
        }
        if ($security.RequireAddinSig -eq 1) {
            $blocked = $true
            Write-Check WARN "$app - company policy allows signed add-ins only. Visa2026 Sync is not signed. Ask IT for an exception."
        }
        $resiliency = Get-ItemProperty -LiteralPath "$hive\Software\Policies\Microsoft\Office\16.0\$app\Resiliency" -ErrorAction SilentlyContinue
        if ($resiliency.RestrictToList -eq 1) {
            $blocked = $true
            Write-Check WARN "$app - company policy allows listed add-ins only. Ask IT to add Visa2026.OfficeSync.Connect."
        }
    }

    $own = Get-ItemProperty -LiteralPath "HKCU:\Software\Microsoft\Office\16.0\$app\Security" -ErrorAction SilentlyContinue
    if ($own.DisableAllAddins -eq 1 -or $own.RequireAddinSig -eq 1) {
        $blocked = $true
        Write-Check WARN "$app - Trust Center blocks this add-in. File > Options > Trust Center > Trust Center Settings > Add-ins: clear the boxes."
    }

    # Office stores add-ins it disabled after a crash as binary values holding the UTF-16 path or name.
    $disabledKey = "HKCU:\Software\Microsoft\Office\16.0\$app\Resiliency\DisabledItems"
    if (Test-Path -LiteralPath $disabledKey) {
        $key = Get-Item -LiteralPath $disabledKey
        foreach ($name in $key.GetValueNames()) {
            $value = $key.GetValue($name)
            if ($value -isnot [byte[]]) { continue }
            if ([System.Text.Encoding]::Unicode.GetString($value) -notmatch "visa2026") { continue }
            if ($CheckOnly) {
                Write-Check WARN "$app disabled Visa2026 Sync after a crash."
            }
            else {
                Remove-ItemProperty -LiteralPath $disabledKey -Name $name -Force
                Write-Check FIXED "$app had disabled Visa2026 Sync after a crash. Enabled again."
            }
        }
    }
}
if (-not $blocked) {
    Write-Check OK "No Office policy blocks the add-in"
}
Write-Host ""
