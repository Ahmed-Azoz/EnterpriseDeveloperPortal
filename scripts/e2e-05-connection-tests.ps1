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

function Test-Conn($label, $payload) {
	$json = $payload | ConvertTo-Json
	try {
		$resp = Invoke-WebRequest -Uri "$base/Projects/TestDatabaseConnection" -WebSession $s -Method POST -Body $json -ContentType "application/json" -Headers @{ "X-XSRF-TOKEN" = $metaXsrf } -UseBasicParsing
		Write-Output "$label STATUS: $($resp.StatusCode) BODY: $($resp.Content)"
	} catch {
		Write-Output "$label FAILED: $($_.Exception.Message)"
		if ($_.Exception.Response) {
			$stream = $_.Exception.Response.GetResponseStream()
			$reader = New-Object System.IO.StreamReader($stream)
			Write-Output "$label ERROR_BODY: $($reader.ReadToEnd())"
		}
	}
}

# 1. Correct credentials
Test-Conn "VALID_CREDS" @{
	Server = "."; DatabaseName = "EnterpriseDeveloperPortal_ExplorerTestDb"
	AuthenticationType = "SqlServer"; Username = "sa"; NewPassword = "sa"
	EncryptConnection = $false; TrustServerCertificate = $true; ConnectionTimeout = 10
}

# 2. Incorrect password
Test-Conn "INVALID_PASSWORD" @{
	Server = "."; DatabaseName = "EnterpriseDeveloperPortal_ExplorerTestDb"
	AuthenticationType = "SqlServer"; Username = "sa"; NewPassword = "WrongPassword123!"
	EncryptConnection = $false; TrustServerCertificate = $true; ConnectionTimeout = 10
}

# 3. Database unavailable (nonexistent DB name)
Test-Conn "DB_UNAVAILABLE" @{
	Server = "."; DatabaseName = "NonExistentDb_ForTesting_12345"
	AuthenticationType = "SqlServer"; Username = "sa"; NewPassword = "sa"
	EncryptConnection = $false; TrustServerCertificate = $true; ConnectionTimeout = 10
}

# 4. Unreachable server (timeout scenario, short timeout)
Test-Conn "SERVER_UNREACHABLE" @{
	Server = "10.255.255.1"; DatabaseName = "EnterpriseDeveloperPortal_ExplorerTestDb"
	AuthenticationType = "SqlServer"; Username = "sa"; NewPassword = "sa"
	EncryptConnection = $false; TrustServerCertificate = $true; ConnectionTimeout = 5
}
