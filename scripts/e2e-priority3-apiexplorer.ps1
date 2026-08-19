$ErrorActionPreference = 'Stop'
$base = "http://localhost:5289"
$s = New-Object Microsoft.PowerShell.Commands.WebRequestSession

function Get-LoginXsrf($html) {
	if ($html -match 'name="__RequestVerificationToken"[^>]*value="([^"]+)"') { return $matches[1] }
	return $null
}

$r = Invoke-WebRequest -Uri "$base/Account/Login" -WebSession $s -UseBasicParsing
$tok = Get-LoginXsrf $r.Content
$body = @{ Username = "admin"; Password = "Admin@123"; __RequestVerificationToken = $tok }
try { Invoke-WebRequest -Uri "$base/Account/Login" -WebSession $s -Method POST -Body $body -UseBasicParsing -MaximumRedirection 0 } catch {}

$authCookie = $s.Cookies.GetCookies("$base/") | Where-Object { $_.Name -like "*Identity*" -or $_.Name -like "*.AspNetCore*" }
Write-Output "LOGIN_OK: $([bool]$authCookie)"

# Get antiforgery token from a normal page load (needed for POST XSRF)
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

Write-Output "--- ExecuteFromEnvironment request ---"
try {
	$resp = Invoke-WebRequest -Uri "$base/ApiExplorer/ExecuteFromEnvironment" -WebSession $s -Method POST -Body $payload -Headers $headers -UseBasicParsing
	Write-Output "STATUS: $($resp.StatusCode)"
	Write-Output "BODY: $($resp.Content)"
} catch {
	Write-Output "ERROR STATUS: $($_.Exception.Response.StatusCode.value__)"
	$stream = $_.Exception.Response.GetResponseStream()
	$stream.Position = 0
	$reader = New-Object System.IO.StreamReader($stream)
	$errBody = $reader.ReadToEnd()
	Write-Output "ERROR BODY: [$errBody]"
}
