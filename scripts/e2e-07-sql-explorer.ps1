$ErrorActionPreference = 'Stop'
$base = "http://localhost:61936"
$s = New-Object Microsoft.PowerShell.Commands.WebRequestSession

function Get-MetaXsrf($html) {
	if ($html -match 'name="xsrf-token" content="([^"]+)"') { return $Matches[1] }
	return $null
}
function Get-LoginXsrf($html) {
	if ($html -match '__RequestVerificationToken" type="hidden" value="([^"]+)"') { return $Matches[1] }
	return $null
}
function Invoke-Json($url, $obj) {
	$json = $obj | ConvertTo-Json -Depth 10
	try {
		$r = Invoke-WebRequest -Uri $url -WebSession $s -Method POST -Headers @{ "X-XSRF-TOKEN" = $script:metaXsrf; "Content-Type" = "application/json" } -Body $json -UseBasicParsing
		return @{ Status = [int]$r.StatusCode; Body = $r.Content }
	} catch {
		$resp = $_.Exception.Response
		$status = if ($resp) { [int]$resp.StatusCode } else { -1 }
		$body = ""
		if ($resp) {
			$stream = $resp.GetResponseStream()
			$reader = New-Object System.IO.StreamReader($stream)
			$body = $reader.ReadToEnd()
		}
		return @{ Status = $status; Body = $body; Error = $_.Exception.Message }
	}
}
function Invoke-Get($url) {
	try {
		$r = Invoke-WebRequest -Uri $url -WebSession $s -UseBasicParsing
		return @{ Status = [int]$r.StatusCode; Body = $r.Content }
	} catch {
		$resp = $_.Exception.Response
		$status = if ($resp) { [int]$resp.StatusCode } else { -1 }
		$body = ""
		if ($resp) {
			$stream = $resp.GetResponseStream()
			$reader = New-Object System.IO.StreamReader($stream)
			$body = $reader.ReadToEnd()
		}
		return @{ Status = $status; Body = $body; Error = $_.Exception.Message }
	}
}

# ── Login ──────────────────────────────────────────────
$r = Invoke-WebRequest -Uri "$base/Account/Login" -WebSession $s -UseBasicParsing
$tok = Get-LoginXsrf $r.Content
$body = @{ Username = "admin"; Password = "Admin@123"; __RequestVerificationToken = $tok }
try { Invoke-WebRequest -Uri "$base/Account/Login" -WebSession $s -Method POST -Body $body -UseBasicParsing -MaximumRedirection 0 | Out-Null } catch {}

$projPage = Invoke-WebRequest -Uri "$base/Projects" -WebSession $s -UseBasicParsing
$script:metaXsrf = Get-MetaXsrf $projPage.Content

$projectId = "306d2736-5146-4055-857b-52ab20dfd95b"
$envId     = "0AF1CB99-5C59-4D4B-B374-24E404182BDF"

Write-Output "===== 1. GetSqlEnvironments ====="
$res = Invoke-Get "$base/Explorer/GetSqlEnvironments?projectId=$projectId"
Write-Output "STATUS:$($res.Status) BODY:$($res.Body)"

Write-Output "===== 2. GetSqlTables ====="
$res = Invoke-Get "$base/Explorer/GetSqlTables?environmentId=$envId"
Write-Output "STATUS:$($res.Status) BODY:$($res.Body)"

Write-Output "===== 3. GetTableSchema (Customers) ====="
$res = Invoke-Get "$base/Explorer/GetTableSchema?environmentId=$envId&tableSchema=dbo&tableName=Customers"
Write-Output "STATUS:$($res.Status) BODY:$($res.Body)"

Write-Output "===== 4a. SELECT * (all columns) ====="
$reqBody = @{ EnvironmentId=$envId; TableSchema="dbo"; TableName="Customers"; SelectedColumns=@(); Conditions=@(); ConditionLogic="AND"; Sorts=@(); Page=1; PageSize=100; UpdateValues=@{} }
$res = Invoke-Json "$base/Explorer/SqlSelect" $reqBody
Write-Output "STATUS:$($res.Status) BODY:$($res.Body)"

Write-Output "===== 4b. SELECT specific columns ====="
$reqBody = @{ EnvironmentId=$envId; TableSchema="dbo"; TableName="Customers"; SelectedColumns=@("Id","Name","Email"); Conditions=@(); ConditionLogic="AND"; Sorts=@(); Page=1; PageSize=100; UpdateValues=@{} }
$res = Invoke-Json "$base/Explorer/SqlSelect" $reqBody
Write-Output "STATUS:$($res.Status) BODY:$($res.Body)"

Write-Output "===== 4c. SELECT WHERE ====="
$reqBody = @{ EnvironmentId=$envId; TableSchema="dbo"; TableName="Customers"; SelectedColumns=@(); Conditions=@(@{Column="IsActive";Operator="=";Value="true"}); ConditionLogic="AND"; Sorts=@(); Page=1; PageSize=100; UpdateValues=@{} }
$res = Invoke-Json "$base/Explorer/SqlSelect" $reqBody
Write-Output "STATUS:$($res.Status) BODY:$($res.Body)"

Write-Output "===== 4d. SELECT AND/OR ====="
$reqBody = @{ EnvironmentId=$envId; TableSchema="dbo"; TableName="Products"; SelectedColumns=@(); Conditions=@(@{Column="Price";Operator=">";Value="10"},@{Column="StockQuantity";Operator=">";Value="0"}); ConditionLogic="OR"; Sorts=@(); Page=1; PageSize=100; UpdateValues=@{} }
$res = Invoke-Json "$base/Explorer/SqlSelect" $reqBody
Write-Output "STATUS:$($res.Status) BODY:$($res.Body)"

Write-Output "===== 4e. SELECT LIKE ====="
$reqBody = @{ EnvironmentId=$envId; TableSchema="dbo"; TableName="Customers"; SelectedColumns=@(); Conditions=@(@{Column="Name";Operator="LIKE";Value="%a%"}); ConditionLogic="AND"; Sorts=@(); Page=1; PageSize=100; UpdateValues=@{} }
$res = Invoke-Json "$base/Explorer/SqlSelect" $reqBody
Write-Output "STATUS:$($res.Status) BODY:$($res.Body)"

Write-Output "===== 4f. SELECT ORDER BY ====="
$reqBody = @{ EnvironmentId=$envId; TableSchema="dbo"; TableName="Products"; SelectedColumns=@(); Conditions=@(); ConditionLogic="AND"; Sorts=@(@{Column="Price";Descending=$true}); Page=1; PageSize=100; UpdateValues=@{} }
$res = Invoke-Json "$base/Explorer/SqlSelect" $reqBody
Write-Output "STATUS:$($res.Status) BODY:$($res.Body)"

Write-Output "===== 4g. SELECT pagination (page 2, size 3) ====="
$reqBody = @{ EnvironmentId=$envId; TableSchema="dbo"; TableName="OrderItems"; SelectedColumns=@(); Conditions=@(); ConditionLogic="AND"; Sorts=@(@{Column="Id";Descending=$false}); Page=2; PageSize=3; UpdateValues=@{} }
$res = Invoke-Json "$base/Explorer/SqlSelect" $reqBody
Write-Output "STATUS:$($res.Status) BODY:$($res.Body)"

Write-Output "===== 5. Verify max page size cap (request 10000, expect capped at 500) ====="
$reqBody = @{ EnvironmentId=$envId; TableSchema="dbo"; TableName="OrderItems"; SelectedColumns=@(); Conditions=@(); ConditionLogic="AND"; Sorts=@(); Page=1; PageSize=10000; UpdateValues=@{} }
$res = Invoke-Json "$base/Explorer/SqlSelect" $reqBody
Write-Output "STATUS:$($res.Status) BODY:$($res.Body)"

Write-Output "===== 6. UPDATE with valid WHERE (disposable row) ====="
$reqBody = @{ EnvironmentId=$envId; TableSchema="dbo"; TableName="Customers"; SelectedColumns=@(); Conditions=@(@{Column="Id";Operator="=";Value="9999"}); ConditionLogic="AND"; Sorts=@(); Page=1; PageSize=100; UpdateValues=@{ Phone="555-TEST-9999" } }
$res = Invoke-Json "$base/Explorer/SqlUpdate" $reqBody
Write-Output "STATUS:$($res.Status) BODY:$($res.Body)"

Write-Output "===== 7. UPDATE WITHOUT WHERE (must be rejected) ====="
$reqBody = @{ EnvironmentId=$envId; TableSchema="dbo"; TableName="Customers"; SelectedColumns=@(); Conditions=@(); ConditionLogic="AND"; Sorts=@(); Page=1; PageSize=100; UpdateValues=@{ Phone="000-HACKED" } }
$res = Invoke-Json "$base/Explorer/SqlUpdate" $reqBody
Write-Output "STATUS:$($res.Status) BODY:$($res.Body)"

Write-Output "===== 8. DELETE with valid WHERE (disposable row, non-existent id, expect 0 affected safely) ====="
$reqBody = @{ EnvironmentId=$envId; TableSchema="dbo"; TableName="Customers"; SelectedColumns=@(); Conditions=@(@{Column="Id";Operator="=";Value="99999"}); ConditionLogic="AND"; Sorts=@(); Page=1; PageSize=100; UpdateValues=@{} }
$res = Invoke-Json "$base/Explorer/SqlDelete" $reqBody
Write-Output "STATUS:$($res.Status) BODY:$($res.Body)"

Write-Output "===== 9. DELETE WITHOUT WHERE (must be rejected) ====="
$reqBody = @{ EnvironmentId=$envId; TableSchema="dbo"; TableName="Customers"; SelectedColumns=@(); Conditions=@(); ConditionLogic="AND"; Sorts=@(); Page=1; PageSize=100; UpdateValues=@{} }
$res = Invoke-Json "$base/Explorer/SqlDelete" $reqBody
Write-Output "STATUS:$($res.Status) BODY:$($res.Body)"

Write-Output "===== 10. INSERT attempt (no such endpoint - confirm 404) ====="
$reqBody = @{ EnvironmentId=$envId; TableSchema="dbo"; TableName="Customers"; SelectedColumns=@(); Conditions=@(); ConditionLogic="AND"; Sorts=@(); Page=1; PageSize=100; UpdateValues=@{ Name="Injected" } }
$res = Invoke-Json "$base/Explorer/SqlInsert" $reqBody
Write-Output "STATUS:$($res.Status) BODY:$($res.Body)"
