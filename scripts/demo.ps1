$BASE = "http://localhost:5000"
$DRIVER_BASE = "http://localhost:5002"

# Generate a signed JWT token using the same key as appsettings.json
# This runs inline — no external tool needed
Add-Type -AssemblyName "System.Security"
$key = [System.Text.Encoding]::UTF8.GetBytes("rideshare-demo-super-secret-signing-key-32chars")
$header = [Convert]::ToBase64String([System.Text.Encoding]::UTF8.GetBytes('{"alg":"HS256","typ":"JWT"}')).TrimEnd('=').Replace('+','-').Replace('/','_')
$exp = [DateTimeOffset]::UtcNow.AddHours(1).ToUnixTimeSeconds()
$payload = [Convert]::ToBase64String([System.Text.Encoding]::UTF8.GetBytes("{""exp"":$exp}")).TrimEnd('=').Replace('+','-').Replace('/','_')
$signingInput = "$header.$payload"
$hmac = New-Object System.Security.Cryptography.HMACSHA256
$hmac.Key = $key
$sig = [Convert]::ToBase64String($hmac.ComputeHash([System.Text.Encoding]::UTF8.GetBytes($signingInput))).TrimEnd('=').Replace('+','-').Replace('/','_')
$TOKEN = "$signingInput.$sig"

$HEADERS = @{ Authorization = "Bearer $TOKEN"; "Content-Type" = "application/json" }

Write-Host "`n=== RIDESHARE DEMO ===" -ForegroundColor Cyan

# --- Seed drivers ---
Write-Host "`n[1] Seeding 3 available drivers..." -ForegroundColor Yellow
$drivers = @(
    @{ id = [Guid]::NewGuid(); name = "Alice Smith" },
    @{ id = [Guid]::NewGuid(); name = "Bob Jones" },
    @{ id = [Guid]::NewGuid(); name = "Carol White" }
)
foreach ($d in $drivers) {
    Invoke-RestMethod -Method POST `
        -Uri "$DRIVER_BASE/api/drivers/$($d.id)/available" `
        -Body (@{ driverName = $d.name } | ConvertTo-Json) `
        -ContentType "application/json" | Out-Null
}
Write-Host "   Done. 3 drivers seeded." -ForegroundColor Green

# --- Happy path ---
Write-Host "`n[2] Booking a ride (happy path)..." -ForegroundColor Yellow
$body = @{ passengerId = [Guid]::NewGuid(); pickupLocation = "Airport Terminal 1"; dropoffLocation = "City Centre Hotel" } | ConvertTo-Json
$result = Invoke-RestMethod -Method POST -Uri "$BASE/api/bookings" -Headers $HEADERS -Body $body
$bookingId = $result.bookingId
Write-Host "   BookingId: $bookingId" -ForegroundColor Green

Write-Host "`n[3] Polling for confirmation..." -ForegroundColor Yellow
$status = $null
for ($i = 0; $i -lt 10; $i++) {
    Start-Sleep -Milliseconds 500
    try {
        $status = Invoke-RestMethod -Uri "$BASE/api/bookings/$bookingId" -Headers $HEADERS
        if ($status.status -in @("Confirmed", "Cancelled")) { break }
    } catch {}
}
Write-Host "   Status: $($status.status) — Driver: $($status.driverName)" -ForegroundColor Green
Write-Host "`n[4] View full trace in Jaeger:" -ForegroundColor Cyan
Write-Host "   http://localhost:16686" -ForegroundColor White

# --- Sad path ---
Write-Host "`n[5] Removing all drivers..." -ForegroundColor Yellow
foreach ($d in $drivers) {
    Invoke-RestMethod -Method DELETE -Uri "$DRIVER_BASE/api/drivers/$($d.id)/available" | Out-Null
}
Write-Host "   Done. No drivers available."

Write-Host "`n[6] Booking a ride (sad path — no drivers)..." -ForegroundColor Yellow
$body2 = @{ passengerId = [Guid]::NewGuid(); pickupLocation = "Suburbs"; dropoffLocation = "Downtown" } | ConvertTo-Json
$result2 = Invoke-RestMethod -Method POST -Uri "$BASE/api/bookings" -Headers $HEADERS -Body $body2
$bookingId2 = $result2.bookingId

Write-Host "`n[7] Polling for cancellation..." -ForegroundColor Yellow
$status2 = $null
for ($i = 0; $i -lt 10; $i++) {
    Start-Sleep -Milliseconds 500
    try {
        $status2 = Invoke-RestMethod -Uri "$BASE/api/bookings/$bookingId2" -Headers $HEADERS
        if ($status2.status -in @("Confirmed", "Cancelled")) { break }
    } catch {}
}
Write-Host "   Status: $($status2.status)" -ForegroundColor Red
Write-Host "`n=== DEMO COMPLETE ===" -ForegroundColor Cyan
Write-Host "Open Jaeger to see distributed traces: http://localhost:16686`n" -ForegroundColor White
