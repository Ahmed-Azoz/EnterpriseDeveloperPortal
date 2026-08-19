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

$envId = "0AF1CB99-5C59-4D4B-B374-24E404182BDF"

try {
	$syncResp = Invoke-WebRequest -Uri "$base/Administration/SyncEnvironment?environmentId=$envId" -WebSession $s -Method POST -Headers @{ "X-XSRF-TOKEN" = $metaXsrf } -UseBasicParsing
	Write-Output "SYNC_ENV_STATUS: $($syncResp.StatusCode)"
	Write-Output "SYNC_ENV_BODY: $($syncResp.Content)"
} catch {
	Write-Output "SYNC_ENV_FAILED: $($_.Exception.Message)"
	if ($_.Exception.Response) {
		Write-Output "SYNC_ENV_HTTP_STATUS: $([int]$_.Exception.Response.StatusCode)"
		$stream = $_.Exception.Response.GetResponseStream()
		$reader = New-Object System.IO.StreamReader($stream)
		Write-Output "SYNC_ENV_ERROR_BODY: $($reader.ReadToEnd())"
	}
}
