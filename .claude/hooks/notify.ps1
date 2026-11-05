# Notification: a Windows balloon when Claude Code waits for you (permission prompt, idle).
# Notification hooks can't block anything - this is only a nudge.
# Windows PowerShell 5.1 compatible. macOS/Linux: notify.sh (see .claude/hooks/README.md).
# Read the hook input as UTF-8 (Windows PowerShell 5.1 would use the OEM code page)
$stdin = New-Object System.IO.StreamReader([Console]::OpenStandardInput(), [System.Text.Encoding]::UTF8)
$payload = $stdin.ReadToEnd() | ConvertFrom-Json
$message = [string]$payload.message
if (-not $message) { $message = 'Claude Code needs your attention' }

Add-Type -AssemblyName System.Windows.Forms, System.Drawing
$icon = New-Object System.Windows.Forms.NotifyIcon
$icon.Icon = [System.Drawing.SystemIcons]::Information
$icon.Visible = $true
$icon.ShowBalloonTip(5000, 'Claude Code - ShopFlow', $message, [System.Windows.Forms.ToolTipIcon]::Info)
Start-Sleep -Seconds 6   # keep the process alive while the balloon is shown
$icon.Dispose()
exit 0
