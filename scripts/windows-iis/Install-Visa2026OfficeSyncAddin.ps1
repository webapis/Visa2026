#Requires -Version 5.1
<#
.SYNOPSIS
  Install the Visa2026 Sync button into Word and Excel for this Windows user.

.DESCRIPTION
  The button is an Office application add-in, not a control stored inside each template.
  It is visible on the Home tab only while the active file is a Visa2026 template
  (a sibling .meta.json from Edit template). Office does not allow a third-party button on the Save control.
#>
[CmdletBinding()]
param(
    [switch]$Compile
)

$ErrorActionPreference = "Stop"
$destDir = Join-Path $env:LOCALAPPDATA "Visa2026\TemplateEditHost"
New-Item -ItemType Directory -Force -Path $destDir | Out-Null
$dll = Join-Path $destDir "Visa2026.OfficeSync.dll"
$shipped = Join-Path $PSScriptRoot "office-sync\Visa2026.OfficeSync.dll"

if (-not $Compile -and (Test-Path -LiteralPath $shipped)) {
    # Word and Excel lock the installed DLL while open. Skip the copy when it is already this build.
    $current = (Test-Path -LiteralPath $dll) -and
        ((Get-FileHash -LiteralPath $dll).Hash -eq (Get-FileHash -LiteralPath $shipped).Hash)
    if (-not $current) {
        try {
            Copy-Item -LiteralPath $shipped -Destination $dll -Force
        }
        catch {
            throw ("Could not write $dll. Close Word and Excel, then run the installer again. " + $_.Exception.Message)
        }
    }
    Unblock-File -LiteralPath $dll
}
else {
    $source = Join-Path $PSScriptRoot "office-sync\Connect.cs"
    if (-not (Test-Path -LiteralPath $source)) {
        throw "Visa2026.OfficeSync.dll was not found next to this script."
    }

    $refRoot = "C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8"
    if (-not (Test-Path -LiteralPath $refRoot)) {
        $refRoot = "C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.7.2"
    }
    $csc = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    if (-not (Test-Path -LiteralPath $csc)) {
        throw "The .NET Framework compiler was not found."
    }

    $extensibility = "C:\Program Files\Microsoft Visual Studio\18\Insiders\Common7\IDE\PublicAssemblies\extensibility.dll"
    if (-not (Test-Path -LiteralPath $extensibility)) {
        throw "extensibility.dll was not found. Visual Studio is required only when compiling the add-in."
    }

    & $csc /nologo /t:library "/out:$dll" /codepage:65001 `
        "/r:$refRoot\System.Net.Http.dll" `
        "/link:$extensibility" `
        $source
    if ($LASTEXITCODE -ne 0) {
        throw "Office Sync add-in compile failed."
    }

    $shippedDir = Split-Path -Parent $shipped
    if (Test-Path -LiteralPath $shippedDir) {
        Copy-Item -LiteralPath $dll -Destination $shipped -Force
    }
}

$guid = "{A7C3E1B2-4D58-4F0A-9C21-6B8E5D4A1F30}"
$codeBase = "file:///" + ($dll -replace "\\", "/")
$progId = "Visa2026.OfficeSync.Connect"

function Set-ClassValues {
    param([Microsoft.Win32.RegistryKey]$Root, [string]$SubKey, [hashtable]$Values)
    $key = $Root.CreateSubKey($SubKey)
    try {
        foreach ($name in $Values.Keys) {
            $key.SetValue($name, $Values[$name], [Microsoft.Win32.RegistryValueKind]::String)
        }
    }
    finally {
        $key.Dispose()
    }
}

# Windows keeps separate CLSID lists for 64-bit and 32-bit programs. 32-bit Word on 64-bit Windows
# reads only the 32-bit list, so the class goes into both. The DLL is AnyCPU and serves both.
$views = @([Microsoft.Win32.RegistryView]::Registry32)
if ([Environment]::Is64BitOperatingSystem) {
    $views = @([Microsoft.Win32.RegistryView]::Registry64) + $views
}

$inprocValues = @{
    ""             = "mscoree.dll"
    Assembly       = "Visa2026.OfficeSync, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null"
    Class          = $progId
    CodeBase       = $codeBase
    RuntimeVersion = "v4.0.30319"
    ThreadingModel = "Both"
}

foreach ($view in $views) {
    $root = [Microsoft.Win32.RegistryKey]::OpenBaseKey([Microsoft.Win32.RegistryHive]::CurrentUser, $view)
    try {
        $clsid = "Software\Classes\CLSID\$guid"
        Set-ClassValues $root "Software\Classes\$progId" @{ "" = "Visa2026 Office Sync" }
        Set-ClassValues $root "Software\Classes\$progId\CLSID" @{ "" = $guid }
        Set-ClassValues $root "$clsid\ProgId" @{ "" = $progId }
        Set-ClassValues $root "$clsid\InprocServer32" $inprocValues
        Set-ClassValues $root "$clsid\InprocServer32\1.0.0.0" $inprocValues
        Set-ClassValues $root "$clsid\Implemented Categories\{62C8FE65-4EBB-45e7-B440-6E39B2CDBF29}" @{}
    }
    finally {
        $root.Dispose()
    }
}

foreach ($app in @("Word", "Excel")) {
    $addin = "HKCU:\Software\Microsoft\Office\$app\Addins\Visa2026.OfficeSync.Connect"
    New-Item -Path $addin -Force | Out-Null
    New-ItemProperty -LiteralPath $addin -Name "FriendlyName" -Value "Visa2026 Sync" -PropertyType String -Force | Out-Null
    New-ItemProperty -LiteralPath $addin -Name "Description" -Value "Sync button on the Home tab for every Visa2026 template." -PropertyType String -Force | Out-Null
    New-ItemProperty -LiteralPath $addin -Name "LoadBehavior" -Value 3 -PropertyType DWord -Force | Out-Null
    New-ItemProperty -LiteralPath $addin -Name "CommandLineSafe" -Value 0 -PropertyType DWord -Force | Out-Null
}

# Start the add-in the way Office does, once per bitness, so a failure shows here and not as a missing button.
$probe = "try { [void](New-Object -ComObject $progId); 'LOADED' } catch { `$_.Exception.Message }"

# Windows ignores per-user COM classes in a program that runs as administrator. Word runs as the normal
# user, so from an administrator window the test runs through a task without administrator rights.
$principal = [Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()
$uac = (Get-ItemProperty -LiteralPath "HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System" -Name "EnableLUA" -ErrorAction SilentlyContinue).EnableLUA
$elevated = $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator) -and $uac -ne 0

function Invoke-ProbeAsNormalUser {
    param([string]$Exe)
    $name = "Visa2026OfficeSyncCheck_" + [Guid]::NewGuid().ToString("N")
    $out = Join-Path $env:TEMP "$name.txt"
    $command = "`$r = $probe; [System.IO.File]::WriteAllText('" + $out.Replace("'", "''") + "', [string]`$r)"
    $encoded = [Convert]::ToBase64String([System.Text.Encoding]::Unicode.GetBytes($command))
    try {
        $action = New-ScheduledTaskAction -Execute $Exe -Argument "-NoProfile -NonInteractive -WindowStyle Hidden -EncodedCommand $encoded"
        $user = New-ScheduledTaskPrincipal -UserId $principal.Identity.Name -LogonType Interactive -RunLevel Limited
        $settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries
        Register-ScheduledTask -TaskName $name -Action $action -Principal $user -Settings $settings -ErrorAction Stop | Out-Null
        Start-ScheduledTask -TaskName $name -ErrorAction Stop
        for ($i = 0; $i -lt 60; $i++) {
            Start-Sleep -Milliseconds 500
            $text = Get-Content -LiteralPath $out -Raw -ErrorAction SilentlyContinue
            if ($text) { return $text.Trim() }
        }
        return $null
    }
    catch {
        return $null
    }
    finally {
        Unregister-ScheduledTask -TaskName $name -Confirm:$false -ErrorAction SilentlyContinue
        Remove-Item -LiteralPath $out -Force -ErrorAction SilentlyContinue
    }
}

$hosts = @()
if ([Environment]::Is64BitOperatingSystem) {
    # Task Scheduler is 64-bit, so System32 is the 64-bit folder there even when this window is 32-bit.
    $native = if ([Environment]::Is64BitProcess -or $elevated) { "System32" } else { "Sysnative" }
    $hosts += @{ Bits = "32-bit"; Folder = "SysWOW64" }
    $hosts += @{ Bits = "64-bit"; Folder = $native }
}
else {
    $hosts += @{ Bits = "32-bit"; Folder = "System32" }
}

$failed = @()
foreach ($item in $hosts) {
    $exe = Join-Path $env:WINDIR ($item.Folder + "\WindowsPowerShell\v1.0\powershell.exe")
    if (-not (Test-Path -LiteralPath $exe)) { continue }
    if ($elevated) {
        $result = Invoke-ProbeAsNormalUser $exe
    }
    else {
        $result = (& $exe -NoProfile -NonInteractive -Command $probe | Out-String).Trim()
    }

    if ($result -eq "LOADED") {
        Write-Host ("  [OK] Add-in starts in {0} Office" -f $item.Bits) -ForegroundColor Green
    }
    elseif ($elevated -and -not $result) {
        Write-Host ("  [WARN] Could not test {0} Office from an administrator window. Double-click Install.cmd normally to test it." -f $item.Bits) -ForegroundColor Yellow
    }
    else {
        $failed += $item.Bits
        Write-Host ("  [FAILED] Add-in does not start in {0} Office: {1}" -f $item.Bits, $result) -ForegroundColor Red
    }
}
if ($failed.Count -gt 0) {
    throw ("Visa2026 Sync was registered but does not start in " + ($failed -join " and ") + " Office. Send this window to support.")
}
Write-Host "Visa2026 Sync is installed for Word and Excel."
Write-Host "Close Word and Excel, then open a template. Home tab, left side: Sync."
Write-Host $dll
