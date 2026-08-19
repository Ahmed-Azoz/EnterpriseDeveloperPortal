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

$projPage = Invoke-WebRequest -Uri "$base/Projects" -WebSession $s -UseBasicParsing
$metaXsrf = Get-MetaXsrf $projPage.Content
Write-Output "META_XSRF_PRESENT: $([bool]$metaXsrf)"

$categoryId = "2F21C2A9-C780-4D3A-8182-25D3EDBCB80C"

try {
	$projResp = Invoke-WebRequest -Uri "$base/Projects/Create" -WebSession $s -Method POST -Body @{ Name = "E2E Explorer Validation Project"; Description = "Automated end-to-end validation project"; CategoryId = $categoryId } -Headers @{ "X-XSRF-TOKEN" = $metaXsrf } -UseBasicParsing
	Write-Output "CREATE_PROJECT_STATUS: $($projResp.StatusCode)"
	Write-Output "CREATE_PROJECT_BODY: $($projResp.Content)"
} catch {
	Write-Output "CREATE_PROJECT_FAILED: $($_.Exception.Message)"
	if ($_.Exception.Response) {
		$stream = $_.Exception.Response.GetResponseStream()
		$reader = New-Object System.IO.StreamReader($stream)
		Write-Output "CREATE_PROJECT_ERROR_BODY: $($reader.ReadToEnd())"
	}
}
