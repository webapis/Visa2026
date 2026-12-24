@echo off
cd /d "%~dp0"
powershell.exe -NoProfile -ExecutionPolicy Bypass -Command "Get-ChildItem -File -Recurse | Unblock-File; try { & '.\Install-Visa2026TemplateEdit.ps1' } catch { Write-Host ''; Write-Host ('NOT INSTALLED: ' + $_.Exception.Message) -ForegroundColor Red; exit 1 }"
echo.
pause
