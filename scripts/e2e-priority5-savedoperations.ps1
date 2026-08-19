$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$base = "http://localhost:5289"
$s = New-Object Microsoft.PowerShell.Commands.WebRequestSession

function Get-Xsrf($html) {
	if ($html -match 'name="__RequestVerificationToken"[^>]*value="([^"]+)"') { return $matches[1] }
	return $null
}

# Login as admin
$loginPage = Invoke-WebRequest -Uri "$base/Account/Login" -WebSession $s -UseBasicParsing
$tok = Get-Xsrf $loginPage.Content
$body = @{ UserName = "admin"; Password = "Admin@123"; __RequestVerificationToken = $tok }
try { Invoke-WebRequest -Uri "$base/Account/Login" -WebSession $s -Method POST -Body $body -UseBasicParsing -MaximumRedirection 0 } catch {}

$authCookie = $s.Cookies.GetCookies("$base/") | Where-Object { $_.Name -like "*.AspNetCore*" -or $_.Name -like "*Identity*" }
Write-Output "ADMIN_LOGIN_OK: $([bool]$authCookie)"

# Get XSRF meta token
$page = Invoke-WebRequest -Uri "$base/" -WebSession $s -UseBasicParsing
$xsrfToken = $null
if ($page.Content -match 'name="xsrf-token"\s+content="([^"]+)"') { $xsrfToken = $matches[1] }
Write-Output "XSRF_META_TOKEN_FOUND: $([bool]$xsrfToken)"

$headers = @{ "Content-Type" = "application/json" }
if ($xsrfToken) { $headers["X-XSRF-TOKEN"] = $xsrfToken }

# POST /api/saved-operations
$payload = @{
	type = 1
	name = "E2E Test Query"
	operationData = '{"sql":"SELECT 1"}'
	isFavorite = $false
} | ConvertTo-Json

Write-Output "--- POST /api/saved-operations ---"
$resp = Invoke-WebRequest -Uri "$base/api/saved-operations" -WebSession $s -Method POST -Body $payload -Headers $headers -UseBasicParsing
Write-Output "STATUS: $($resp.StatusCode)"
Write-Output "BODY: $($resp.Content)"

$created = $resp.Content | ConvertFrom-Json
$id = $created.id
Write-Output "RETURNED_ID: $id"
Write-Output "ID_IS_EMPTY: $($id -eq '00000000-0000-0000-0000-000000000000')"

# GET /api/saved-operations - confirm ID present
Write-Output "--- GET /api/saved-operations ---"
$getResp = Invoke-WebRequest -Uri "$base/api/saved-operations" -WebSession $s -Method GET -UseBasicParsing
$list = $getResp.Content | ConvertFrom-Json
$found = $list | Where-Object { $_.id -eq $id }
Write-Output "FOUND_IN_LIST: $([bool]$found)"

# PATCH .../{id}/favorite - confirm ID usable immediately
Write-Output "--- PATCH /api/saved-operations/$id/favorite ---"
$patchResp = Invoke-WebRequest -Uri "$base/api/saved-operations/$id/favorite" -WebSession $s -Method PATCH -Headers $headers -UseBasicParsing
Write-Output "PATCH_STATUS: $($patchResp.StatusCode)"
Write-Output "PATCH_BODY: $($patchResp.Content)"
