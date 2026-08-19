$ErrorActionPreference = 'Stop'
$base = "http://localhost:61936"
$s = New-Object Microsoft.PowerShell.Commands.WebRequestSession

function Get-LoginXsrf($html) {
	if ($html -match '__RequestVerificationToken" type="hidden" value="([^"]+)"') { return $Matches[1] }
	return $null
}
function Get-MetaXsrf($html) {
	if ($html -match 'name="xsrf-token" content="([^"]+)"') { return $Matches[1] }
	return $null
}

$r = Invoke-WebRequest -Uri "$base/Account/Login" -WebSession $s -UseBasicParsing
$tok = Get-LoginXsrf $r.Content
$body = @{ Username = "admin"; Password = "Admin@123"; __RequestVerificationToken = $tok }
try { Invoke-WebRequest -Uri "$base/Account/Login" -WebSession $s -Method POST -Body $body -UseBasicParsing -MaximumRedirection 0 | Out-Null } catch {}
$authCookie = $s.Cookies.GetCookies($base) | Where-Object { $_.Name -eq '.AspNetCore.Cookies' }
Write-Output "LOGIN_OK: $([bool]$authCookie)"

$projPage = Invoke-WebRequest -Uri "$base/Projects" -WebSession $s -UseBasicParsing
$metaXsrf = Get-MetaXsrf $projPage.Content
Write-Output "META_XSRF_PRESENT: $([bool]$metaXsrf)"

try {
	$catResp = Invoke-WebRequest -Uri "$base/Projects/CreateCategory" -WebSession $s -Method POST -Body @{ Name = "E2E Validation"; Description = "Category for automated E2E validation" } -Headers @{ "X-XSRF-TOKEN" = $metaXsrf } -UseBasicParsing
	Write-Output "CREATE_CATEGORY_STATUS: $($catResp.StatusCode)"
	Write-Output "CREATE_CATEGORY_BODY: $($catResp.Content)"
} catch {
	Write-Output "CREATE_CATEGORY_FAILED: $($_.Exception.Message)"
	if ($_.Exception.Response) {
		$stream = $_.Exception.Response.GetResponseStream()
		$reader = New-Object System.IO.StreamReader($stream)
		Write-Output "CREATE_CATEGORY_ERROR_BODY: $($reader.ReadToEnd())"
	}
}

Write-Output "META_XSRF_VALUE:$metaXsrf"
