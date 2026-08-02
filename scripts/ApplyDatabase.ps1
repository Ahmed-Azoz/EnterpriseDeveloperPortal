param(
	[string]$ConnectionString = "Server=localhost;Database=EnterpriseDeveloperPortalDb;Trusted_Connection=True;TrustServerCertificate=True;"
)

Write-Host "Applying SQL Server schema and creating database if needed..."

# Create database if not exists
$builder = New-Object System.Data.SqlClient.SqlConnectionStringBuilder $ConnectionString
$server = $builder.DataSource
$dbName = $builder.InitialCatalog

if ([string]::IsNullOrEmpty($dbName)) {
	Write-Error "Connection string must include Initial Catalog / Database"
	exit 1
}

$masterConnStr = $ConnectionString -replace "Initial Catalog=$dbName", "Initial Catalog=master"

$query = "IF DB_ID(N'$dbName') IS NULL CREATE DATABASE [$dbName];"

Invoke-Sqlcmd -Query $query -ConnectionString $masterConnStr

Write-Host "Database ensured: $dbName"

# Generate SQL from migration using dotnet-ef script
Write-Host "Generating SQL script from migration (InitialCreate)..."

$scriptPath = Join-Path $PSScriptRoot "InitialCreate.sql"

dotnet ef migrations script InitialCreate --project src/EnterpriseDeveloperPortal.Infrastructure --startup-project src/EnterpriseDeveloperPortal.Api -o $scriptPath

if (-Not (Test-Path $scriptPath)) {
	Write-Error "Failed to generate migration script"
	exit 1
}

Write-Host "Applying SQL script to database..."

$sql = Get-Content $scriptPath -Raw
Invoke-Sqlcmd -Query $sql -ConnectionString $ConnectionString

Write-Host "Migration applied successfully"
