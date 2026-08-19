$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$base = "http://localhost:5289"
$s = New-Object Microsoft.PowerShell.Commands.WebRequestSession

function Get-Xsrf($html) {
	if ($html -match 'name="__RequestVerificationToken"[^>]*value="([^"]+)"') { return $matches[1] }
	return $null
}

# Register a fresh non-admin test user (non-destructive; new user, no permissions assigned)
$r = Invoke-WebRequest -Uri "$base/Account/Register" -WebSession $s -UseBasicParsing
$tok = Get-Xsrf $r.Content
$uname = "e2eTestUser_$([guid]::NewGuid().ToString('N').Substring(0,8))"
$body = @{ UserName = $uname; Email = "$uname@example.com"; Password = "TestUser@123"; ConfirmPassword = "TestUser@123"; __RequestVerificationToken = $tok }
try { Invoke-WebRequest -Uri "$base/Account/Register" -WebSession $s -Method POST -Body $body -UseBasicParsing -MaximumRedirection 0 } catch {}

$authCookie = $s.Cookies.GetCookies("$base/") | Where-Object { $_.Name -like "*.AspNetCore*" -or $_.Name -like "*Identity*" }
Write-Output "REGISTER_LOGIN_OK ($uname): $([bool]$authCookie)"

$page = Invoke-WebRequest -Uri "$base/ApiExplorer" -WebSession $s -UseBasicParsing
$xsrfToken = $null
if ($page.Content -match 'name="xsrf-token"\s+content="([^"]+)"') { $xsrfToken = $matches[1] }
Write-Output "XSRF_META_TOKEN_FOUND: $([bool]$xsrfToken)"

$headers = @{ "Content-Type" = "application/json" }
if ($xsrfToken) { $headers["X-XSRF-TOKEN"] = $xsrfToken }

$payload = @{
	environmentId = "ACC7E2CA-2C18-476A-B1EC-576D5DC8E792"
	path = "/api/v1/Health"
	operationId = ""
	queryParameters = @{}
} | ConvertTo-Json

Write-Output "--- ExecuteFromEnvironment (non-admin, no API permission) ---"
try {
	$resp = Invoke-WebRequest -Uri "$base/ApiExplorer/ExecuteFromEnvironment" -WebSession $s -Method POST -Body $payload -Headers $headers -UseBasicParsing
	Write-Output "STATUS: $($resp.StatusCode)"
	Write-Output "BODY: $($resp.Content)"
} catch {
	Write-Output "ERROR STATUS: $($_.Exception.Response.StatusCode.value__)"
	$stream = $_.Exception.Response.GetResponseStream()
	$stream.Position = 0
	$reader = New-Object System.IO.StreamReader($stream)
	Write-Output "ERROR BODY: [$($reader.ReadToEnd())]"
}
