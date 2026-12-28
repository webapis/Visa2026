#Requires -Version 5.1
<#
.SYNOPSIS
  Officer-PC opener for Visa2026 Edit template.

.DESCRIPTION
  Started by the visa2026edit: protocol (registered by Set-Visa2026TemplateEditOfficeTrust.ps1).
  Writes the template under %LOCALAPPDATA%\Visa2026\TemplateEdit and opens Word or Excel.
  Sync reads that folder and posts changed files back to the Visa2026 server.
  Open in Word/Excel writes generated reports under %LOCALAPPDATA%\Visa2026\ReportPreview
  and opens them read-only. Those files have no .meta.json, so Home Sync stays hidden.

  The production server is a different machine. This script runs on the PC where Edit was clicked.
#>
[CmdletBinding()]
param(
    [Parameter(Position = 0)]
    [string]$LaunchUrl
)

$ErrorActionPreference = "Stop"
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

function Write-RibbonHost {
    param(
        [string]$Folder,
        [string]$ServerBase,
        [string]$RibbonToken
    )

    if ([string]::IsNullOrWhiteSpace($Folder) -or [string]::IsNullOrWhiteSpace($ServerBase) -or [string]::IsNullOrWhiteSpace($RibbonToken)) {
        return
    }

    $path = Join-Path $Folder "ribbon-host.json"
    @{
        serverBase = $ServerBase.TrimEnd("/")
        ribbonToken = $RibbonToken
    } | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $path -Encoding UTF8
}

function Update-TemplateMetaHost {
    param(
        [string]$DocumentPath,
        [string]$ServerBase,
        [string]$RibbonToken,
        [string]$TemplateId,
        [string]$TemplateName
    )

    if ([string]::IsNullOrWhiteSpace($DocumentPath) -or [string]::IsNullOrWhiteSpace($ServerBase) -or [string]::IsNullOrWhiteSpace($RibbonToken)) {
        return
    }

    $metaPath = $DocumentPath + ".meta.json"
    if (-not (Test-Path -LiteralPath $metaPath)) {
        return
    }

    $meta = Get-Content -LiteralPath $metaPath -Raw -Encoding UTF8 | ConvertFrom-Json
    # The same file name can belong to a different row: another Visa2026 server, or a template that was
    # deleted and added again. Sync posts this id, so it must name the template Edit was clicked on.
    if (-not [string]::IsNullOrWhiteSpace($TemplateId)) {
        $meta | Add-Member -NotePropertyName templateId -NotePropertyValue $TemplateId -Force
    }
    if (-not [string]::IsNullOrWhiteSpace($TemplateName)) {
        $meta | Add-Member -NotePropertyName templateName -NotePropertyValue $TemplateName -Force
    }
    $meta | Add-Member -NotePropertyName serverBase -NotePropertyValue $ServerBase.TrimEnd("/") -Force
    $meta | Add-Member -NotePropertyName ribbonToken -NotePropertyValue $RibbonToken -Force
    $meta | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $metaPath -Encoding UTF8
}

function Move-OtherTemplateAside {
    param(
        [string]$DocumentPath,
        [string]$TemplateId
    )

    # Same file name, different template row (localhost and production, or deleted and added again).
    # Opening that file here would let Sync put its content over the template Edit was clicked on.
    $metaPath = $DocumentPath + ".meta.json"
    if ([string]::IsNullOrWhiteSpace($TemplateId) -or -not (Test-Path -LiteralPath $DocumentPath) -or -not (Test-Path -LiteralPath $metaPath)) {
        return
    }

    $localId = [string](Get-Content -LiteralPath $metaPath -Raw -Encoding UTF8 | ConvertFrom-Json).templateId
    if ([string]::IsNullOrWhiteSpace($localId) -or $localId -eq $TemplateId) {
        return
    }

    $name = [System.IO.Path]::GetFileName($DocumentPath)
    $previous = Join-Path (Split-Path -Parent $DocumentPath) "Previous"
    if (-not (Test-Path -LiteralPath $previous)) {
        New-Item -ItemType Directory -Force -Path $previous | Out-Null
    }

    $kept = Join-Path $previous ((Get-Date -Format "yyyyMMdd-HHmmss") + " " + $name)
    try {
        Move-Item -LiteralPath $DocumentPath -Destination $kept
    }
    catch {
        throw "Close $name in Word or Excel, then click Edit template again."
    }

    Write-EditLog "Kept the copy of another template as $kept"
}

function Write-EditLog {
    param([string]$Message)
    try {
        $dir = Join-Path $env:LOCALAPPDATA "Visa2026\TemplateEdit"
        if (-not (Test-Path -LiteralPath $dir)) {
            New-Item -ItemType Directory -Force -Path $dir | Out-Null
        }

        $line = (Get-Date).ToString("s") + " " + $Message
        Add-Content -LiteralPath (Join-Path $dir "edit-host.log") -Value $line -Encoding UTF8
    }
    catch {
    }
}

function Get-QueryMap {
    param([string]$Url)
    $map = @{}
    $q = $Url.IndexOf("?")
    if ($q -lt 0) {
        return $map
    }

    foreach ($pair in $Url.Substring($q + 1).Split("&")) {
        $kv = $pair.Split("=", 2)
        if ($kv.Length -eq 2) {
            $map[$kv[0]] = [Uri]::UnescapeDataString($kv[1])
        }
    }

    return $map
}

function Get-Sha256Hex {
    param([byte[]]$Bytes)
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try {
        $hash = $sha.ComputeHash($Bytes)
    }
    finally {
        $sha.Dispose()
    }

    return ([BitConverter]::ToString($hash)).Replace("-", "")
}

function Get-TemplateFolder {
    param([string]$Relative)
    if ([string]::IsNullOrWhiteSpace($Relative)) {
        $Relative = "Visa2026\TemplateEdit"
    }

    $Relative = $Relative.Replace("/", "\")
    if ($Relative -match "\.\." -or $Relative -match "^[A-Za-z]:") {
        throw "Template folder is not allowed."
    }

    $folder = Join-Path $env:LOCALAPPDATA $Relative
    if (-not (Test-Path -LiteralPath $folder)) {
        New-Item -ItemType Directory -Force -Path $folder | Out-Null
    }

    return $folder
}

function Send-Complete {
    param(
        [string]$Base,
        [string]$Token,
        [hashtable]$Body
    )

    $uri = "$Base/api/user-report-templates/staging/desktop/$Token/complete"
    $json = $Body | ConvertTo-Json -Depth 6 -Compress
    Invoke-RestMethod -Method Post -Uri $uri -Body $json -ContentType "application/json; charset=utf-8" | Out-Null
}

function Open-TemplateFile {
    param([string]$Path)
    Start-Process -FilePath $Path | Out-Null
}

try {
    if ([string]::IsNullOrWhiteSpace($LaunchUrl)) {
        throw "Launch URL is missing."
    }

    $LaunchUrl = $LaunchUrl.Trim().Trim('"')
    $mode = "open"
    if ($LaunchUrl -match "visa2026edit:(?://)?(open|sync|preview)") {
        $mode = $Matches[1]
    }

    $query = Get-QueryMap $LaunchUrl
    $token = [string]$query["token"]
    $base = ([string]$query["base"]).TrimEnd("/")
    if ([string]::IsNullOrWhiteSpace($token) -or [string]::IsNullOrWhiteSpace($base)) {
        throw "Launch URL is incomplete."
    }

    if ($base -notmatch "^https://" -and $base -notmatch "^http://(localhost|127\.0\.0\.1|10\.\d{1,3}\.\d{1,3}\.\d{1,3}|192\.168\.\d{1,3}\.\d{1,3}|172\.(1[6-9]|2\d|3[0-1])\.\d{1,3}\.\d{1,3})(:[0-9]+)?$") {
        throw "Server address is not allowed."
    }

    $folder = Get-TemplateFolder ([string]$query["folder"])
    if ($mode -eq "preview") {
        $payload = $null
        for ($i = 0; $i -lt 120; $i++) {
            try {
                $response = Invoke-WebRequest -Method Get -Uri "$base/api/word-report-packages/open-office/$token" -UseBasicParsing
                if ([int]$response.StatusCode -eq 202) {
                    Start-Sleep -Milliseconds 500
                    continue
                }

                $payload = $response.Content | ConvertFrom-Json
                break
            }
            catch {
                $status = 0
                if ($_.Exception.Response -and $_.Exception.Response.StatusCode) {
                    $status = [int]$_.Exception.Response.StatusCode
                }

                if ($status -eq 202) {
                    Start-Sleep -Milliseconds 500
                    continue
                }

                throw
            }
        }

        if (-not $payload -or -not $payload.files) {
            throw "The generated report was not ready."
        }

        $opened = $false
        $lastPath = $null
        $lastName = $null
        foreach ($file in @($payload.files)) {
            $fileName = [string]$file.fileName
            if ([string]::IsNullOrWhiteSpace($fileName)) {
                continue
            }

            $docPath = Join-Path $folder $fileName
            $bytes = [Convert]::FromBase64String([string]$file.fileBase64)
            if (Test-Path -LiteralPath $docPath) {
                try {
                    $existing = Get-Item -LiteralPath $docPath
                    $existing.IsReadOnly = $false
                    [System.IO.File]::WriteAllBytes($docPath, $bytes)
                }
                catch {
                    $stem = [System.IO.Path]::GetFileNameWithoutExtension($fileName)
                    $ext = [System.IO.Path]::GetExtension($fileName)
                    $docPath = Join-Path $folder ($stem + "-" + (Get-Date -Format "HHmmss") + $ext)
                    [System.IO.File]::WriteAllBytes($docPath, $bytes)
                }
            }
            else {
                [System.IO.File]::WriteAllBytes($docPath, $bytes)
            }

            (Get-Item -LiteralPath $docPath).IsReadOnly = $true
            Open-TemplateFile $docPath
            $opened = $true
            $lastPath = $docPath
            $lastName = [System.IO.Path]::GetFileName($docPath)
        }

        $completeUri = "$base/api/word-report-packages/open-office/$token/complete"
        $completeBody = @{
            code = $(if ($opened) { "opened" } else { "exportFailed" })
            fileName = $lastName
            folderName = $folder
            copyPath = $lastPath
            opened = $opened
        } | ConvertTo-Json -Depth 6 -Compress
        Invoke-RestMethod -Method Post -Uri $completeUri -Body $completeBody -ContentType "application/json; charset=utf-8" | Out-Null
        return
    }

    if ($mode -eq "sync") {
        $uploads = New-Object System.Collections.Generic.List[object]
        Add-Type -AssemblyName System.Net.Http
        $metaFiles = @(Get-ChildItem -LiteralPath $folder -Filter "*.meta.json" -File -ErrorAction SilentlyContinue)
        foreach ($metaFile in $metaFiles) {
            $meta = Get-Content -LiteralPath $metaFile.FullName -Raw -Encoding UTF8 | ConvertFrom-Json
            $templateId = [string]$meta.templateId
            $fileName = [string]$meta.documentFileName
            if ([string]::IsNullOrWhiteSpace($templateId) -or [string]::IsNullOrWhiteSpace($fileName)) {
                continue
            }

            $docPath = Join-Path $folder $fileName
            if (-not (Test-Path -LiteralPath $docPath)) {
                $uploads.Add(@{
                    templateId = $templateId
                    status = "SkippedNotFound"
                    fileName = $fileName
                    displayName = [string]$meta.templateName
                })
                continue
            }

            $bytes = [System.IO.File]::ReadAllBytes($docPath)
            $hash = Get-Sha256Hex $bytes
            $uploadUri = "$base/api/user-report-templates/staging/desktop/$token/upload?templateId=$templateId"
            $client = New-Object System.Net.Http.HttpClient
            try {
                $content = New-Object System.Net.Http.MultipartFormDataContent
                $fileContent = New-Object System.Net.Http.ByteArrayContent (,$bytes)
                $content.Add($fileContent, "file", $fileName)
                $response = $client.PostAsync($uploadUri, $content).Result
                $text = $response.Content.ReadAsStringAsync().Result
                $parsed = $text | ConvertFrom-Json
                $status = [string]$parsed.status
                if ($status -eq "Imported" -or $status -eq "SkippedUnchanged") {
                    $meta.sourceContentHashSha256 = $hash
                    $meta.lastImportedContentHashSha256 = $hash
                    ($meta | ConvertTo-Json -Depth 6) | Set-Content -LiteralPath $metaFile.FullName -Encoding UTF8
                }

                $uploads.Add(@{
                    templateId = $templateId
                    status = $(if ($status) { $status } else { "Failed" })
                    errorMessage = [string]$parsed.errorMessage
                    fileName = $fileName
                    displayName = [string]$meta.templateName
                })
            }
            finally {
                $client.Dispose()
            }
        }

        $imported = @($uploads | Where-Object { $_.status -eq "Imported" }).Count
        $unchanged = @($uploads | Where-Object { $_.status -eq "SkippedUnchanged" }).Count
        $missing = @($uploads | Where-Object { $_.status -eq "SkippedNotFound" }).Count
        $failed = @($uploads | Where-Object { $_.status -eq "Failed" }).Count
        Send-Complete -Base $base -Token $token -Body @{
            importedCount = $imported
            skippedUnchangedCount = $unchanged
            skippedNotFoundCount = $missing
            failedCount = $failed
            cancelled = $false
            uploads = $uploads
        }
        return
    }

    $payload = Invoke-RestMethod -Method Get -Uri "$base/api/user-report-templates/staging/desktop/$token"
    $fileName = [string]$payload.documentFileName
    $docPath = Join-Path $folder $fileName
    $sourceHash = [string]$payload.sourceContentHashSha256
    $code = "exported"
    $opened = $false
    Move-OtherTemplateAside $docPath ([string]$payload.templateId)
    if (Test-Path -LiteralPath $docPath) {
        $existingHash = Get-Sha256Hex ([System.IO.File]::ReadAllBytes($docPath))
        if (-not [string]::IsNullOrWhiteSpace($sourceHash) -and $existingHash -ne $sourceHash) {
            $code = "needsSync"
        }
    }
    else {
        $bytes = [Convert]::FromBase64String([string]$payload.fileBase64)
        [System.IO.File]::WriteAllBytes($docPath, $bytes)
        $metaPath = $docPath + ".meta.json"
        @{
            templateId = [string]$payload.templateId
            templateName = [string]$payload.displayName
            documentFileName = $fileName
            outputFormat = [string]$payload.outputFormat
            sourceContentHashSha256 = $sourceHash
            exportedAtUtc = (Get-Date).ToUniversalTime().ToString("o")
            serverBase = $base.TrimEnd("/")
            ribbonToken = [string]$payload.ribbonToken
        } | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $metaPath -Encoding UTF8
    }

    Write-RibbonHost $folder $base ([string]$payload.ribbonToken)
    Update-TemplateMetaHost $docPath $base ([string]$payload.ribbonToken) ([string]$payload.templateId) ([string]$payload.displayName)
    Open-TemplateFile $docPath
    $opened = $true
    Send-Complete -Base $base -Token $token -Body @{
        code = $code
        templateId = [string]$payload.templateId
        displayName = [string]$payload.displayName
        fileName = $fileName
        folderName = $folder
        copyPath = $docPath
        opened = $opened
    }
}
catch {
    Write-EditLog $_.Exception.Message
    if ($base -and $token) {
        try {
            if ($mode -eq "preview") {
                $completeUri = "$base/api/word-report-packages/open-office/$token/complete"
                $completeBody = @{
                    code = "exportFailed"
                    error = $_.Exception.Message
                    opened = $false
                } | ConvertTo-Json -Depth 6 -Compress
                Invoke-RestMethod -Method Post -Uri $completeUri -Body $completeBody -ContentType "application/json; charset=utf-8" | Out-Null
            }
            else {
                Send-Complete -Base $base -Token $token -Body @{
                    code = "exportFailed"
                    error = $_.Exception.Message
                }
            }
        }
        catch {
            Write-EditLog $_.Exception.Message
        }
    }
}
