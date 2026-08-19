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

# 1. Save Database Connection pointing to the isolated ExplorerTestDb
try {
	$dbConnBody = @{
		EnvironmentId          = $envId
		DatabaseProvider       = "SqlServer"
		Server                 = "."
		DatabaseName           = "EnterpriseDeveloperPortal_ExplorerTestDb"
		AuthenticationType     = "SqlServer"
		Username               = "sa"
		NewPassword            = "sa"
		EncryptConnection      = "false"
		TrustServerCertificate = "true"
		ConnectionTimeout      = "30"
	}
	$connResp = Invoke-WebRequest -Uri "$base/Projects/SaveDatabaseConnection" -WebSession $s -Method POST -Body $dbConnBody -Headers @{ "X-XSRF-TOKEN" = $metaXsrf } -UseBasicParsing
	Write-Output "SAVE_DBCONN_STATUS: $($connResp.StatusCode)"
	Write-Output "SAVE_DBCONN_BODY: $($connResp.Content)"
} catch {
	Write-Output "SAVE_DBCONN_FAILED: $($_.Exception.Message)"
	if ($_.Exception.Response) {
		$stream = $_.Exception.Response.GetResponseStream()
		$reader = New-Object System.IO.StreamReader($stream)
		Write-Output "SAVE_DBCONN_ERROR_BODY: $($reader.ReadToEnd())"
	}
}

# 2. Save Feature Flags: enable SQL Explorer, Update, Delete, Audit; leave ApiExplorer off for now (no swagger configured yet)
try {
	$featBody = @{
		EnvironmentId      = $envId
		SqlExplorerEnabled = "true"
		ApiExplorerEnabled = "false"
		UpdateEnabled      = "true"
		DeleteEnabled      = "true"
		AuditEnabled       = "true"
		ExportEnabled      = "true"
	}
	$featResp = Invoke-WebRequest -Uri "$base/Projects/SaveFeatures" -WebSession $s -Method POST -Body $featBody -Headers @{ "X-XSRF-TOKEN" = $metaXsrf } -UseBasicParsing
	Write-Output "SAVE_FEATURES_STATUS: $($featResp.StatusCode)"
	Write-Output "SAVE_FEATURES_BODY: $($featResp.Content)"
} catch {
	Write-Output "SAVE_FEATURES_FAILED: $($_.Exception.Message)"
	if ($_.Exception.Response) {
		$stream = $_.Exception.Response.GetResponseStream()
		$reader = New-Object System.IO.StreamReader($stream)
		Write-Output "SAVE_FEATURES_ERROR_BODY: $($reader.ReadToEnd())"
	}
}
