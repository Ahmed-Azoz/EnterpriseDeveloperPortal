$ErrorActionPreference = 'Stop'
$base = "http://localhost:61936"
$s = New-Object Microsoft.PowerShell.Commands.WebRequestSession

function Get-Xsrf($html) {
	if ($html -match '__RequestVerificationToken" type="hidden" value="([^"]+)"') { return $Matches[1] }
	return $null
}

# 1. Load login page, get antiforgery token
$r = Invoke-WebRequest -Uri "$base/Account/Login" -WebSession $s -UseBasicParsing
$tok = Get-Xsrf $r.Content
Write-Output "Login page token acquired: $([bool]$tok)"

# 2. Post credentials
$body = @{ Username = "admin"; Password = "Admin@123"; __RequestVerificationToken = $tok }
try {
	$login = Invoke-WebRequest -Uri "$base/Account/Login" -WebSession $s -Method POST -Body $body -UseBasicParsing -MaximumRedirection 0
	Write-Output "Login response status: $($login.StatusCode)"
} catch {
	$resp = $_.Exception.Response
	Write-Output "Login redirect status: $([int]$resp.StatusCode)"
}

$authCookie = $s.Cookies.GetCookies($base) | Where-Object { $_.Name -eq '.AspNetCore.Cookies' }
Write-Output "Auth cookie present: $([bool]$authCookie)"

# 3. Access protected page
try {
	$projPage = Invoke-WebRequest -Uri "$base/Projects" -WebSession $s -UseBasicParsing
	Write-Output "GET /Projects status: $($projPage.StatusCode), length: $($projPage.Content.Length)"
} catch {
	Write-Output "GET /Projects FAILED: $($_.Exception.Message)"
}

# 4. Notifications API
try {
	$notif = Invoke-WebRequest -Uri "$base/api/notifications/count" -WebSession $s -UseBasicParsing
	Write-Output "GET /api/notifications/count status: $($notif.StatusCode) body: $($notif.Content)"
} catch {
	Write-Output "GET /api/notifications/count FAILED: $($_.Exception.Message)"
}

Write-Output "SESSION_COOKIES:"
$s.Cookies.GetCookies($base) | ForEach-Object { Write-Output "  $($_.Name)" }
