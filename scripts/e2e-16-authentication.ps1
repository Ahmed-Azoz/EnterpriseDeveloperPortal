$ErrorActionPreference = 'Stop'
$base = "http://localhost:61936"

function Get-LoginXsrf($html) {
	if ($html -match '__RequestVerificationToken" type="hidden" value="([^"]+)"') { return $Matches[1] }
	return $null
}

# ── 1. Unauthenticated access to protected page ──────────
$s0 = New-Object Microsoft.PowerShell.Commands.WebRequestSession
$r = Invoke-WebRequest -Uri "$base/Projects" -WebSession $s0 -UseBasicParsing
Write-Output "1_UNAUTH_PROTECTED STATUS:$([int]$r.StatusCode) FINAL_URI:$($r.BaseResponse.ResponseUri) REDIRECTED_TO_LOGIN:$($r.BaseResponse.ResponseUri -like '*Account/Login*')"

# ── 2. Invalid login ──────────────────────────────────────
$s1 = New-Object Microsoft.PowerShell.Commands.WebRequestSession
$r  = Invoke-WebRequest -Uri "$base/Account/Login" -WebSession $s1 -UseBasicParsing
$tok = Get-LoginXsrf $r.Content
$body = @{ UserName = "admin"; Password = "WrongPassword123!"; __RequestVerificationToken = $tok }
$r2 = Invoke-WebRequest -Uri "$base/Account/Login" -WebSession $s1 -Method POST -Body $body -UseBasicParsing
Write-Output "2_INVALID_LOGIN STATUS:$([int]$r2.StatusCode) CONTAINS_ERROR:$($r2.Content -match 'validation-summary-errors|field-validation-error|invalid|failed')"

# ── 3. Valid login ────────────────────────────────────────
$s2 = New-Object Microsoft.PowerShell.Commands.WebRequestSession
$r  = Invoke-WebRequest -Uri "$base/Account/Login" -WebSession $s2 -UseBasicParsing
$tok = Get-LoginXsrf $r.Content
$body = @{ UserName = "admin"; Password = "Admin@123"; __RequestVerificationToken = $tok }
$r3 = Invoke-WebRequest -Uri "$base/Account/Login" -WebSession $s2 -Method POST -Body $body -UseBasicParsing
Write-Output "3_VALID_LOGIN STATUS:$([int]$r3.StatusCode) FINAL_URI:$($r3.BaseResponse.ResponseUri) REDIRECTED_TO_DASHBOARD:$($r3.BaseResponse.ResponseUri -like '*Dashboard*')"
$hasAuthCookie = $s2.Cookies.GetCookies($base) | Where-Object { $_.Name -like '*Auth*' -or $_.Name -like '*Identity*' -or $_.Name -like '.AspNetCore*' }
Write-Output "3_AUTH_COOKIE_PRESENT:$($hasAuthCookie.Count -gt 0) NAMES:$($hasAuthCookie.Name -join ',')"

# ── 4. Access protected page after login ─────────────────
$r4 = Invoke-WebRequest -Uri "$base/Projects" -WebSession $s2 -UseBasicParsing
Write-Output "4_PROTECTED_AFTER_LOGIN STATUS:$([int]$r4.StatusCode)"
Write-Output "4_CACHE_CONTROL:$($r4.Headers['Cache-Control'])"
Write-Output "4_PRAGMA:$($r4.Headers['Pragma'])"

$metaXsrf = $null
if ($r4.Content -match 'name="xsrf-token" content="([^"]+)"') { $metaXsrf = $Matches[1] }

# ── 5. Logout using POST + antiforgery ───────────────────
$logoutTok = Get-LoginXsrf $r4.Content   # __RequestVerificationToken hidden field, if present on layout
if (-not $logoutTok) {
	# Try to fetch a page with a logout form's antiforgery token (layout usually embeds it in a form)
	if ($r4.Content -match '__RequestVerificationToken" type="hidden" value="([^"]+)"') { $logoutTok = $Matches[1] }
}
$logoutBody = @{ __RequestVerificationToken = $logoutTok }
$r5 = Invoke-WebRequest -Uri "$base/Account/Logout" -WebSession $s2 -Method POST -Body $logoutBody -UseBasicParsing
Write-Output "5_LOGOUT STATUS:$([int]$r5.StatusCode) FINAL_URI:$($r5.BaseResponse.ResponseUri) REDIRECTED_TO_LOGIN:$($r5.BaseResponse.ResponseUri -like '*Account/Login*')"

# ── 6. Verify cookie removed / protected endpoint denied after logout ────
$r6 = Invoke-WebRequest -Uri "$base/Projects" -WebSession $s2 -UseBasicParsing
Write-Output "6_PROTECTED_AFTER_LOGOUT STATUS:$([int]$r6.StatusCode) FINAL_URI:$($r6.BaseResponse.ResponseUri) REDIRECTED_TO_LOGIN:$($r6.BaseResponse.ResponseUri -like '*Account/Login*')"
$authCookieAfter = $s2.Cookies.GetCookies($base) | Where-Object { $_.Name -like '*Auth*' -or $_.Name -like '.AspNetCore*' }
Write-Output "6_AUTH_COOKIE_AFTER_LOGOUT:$($authCookieAfter | ForEach-Object { \"$($_.Name)=len:$($_.Value.Length)\" } | Out-String)"
