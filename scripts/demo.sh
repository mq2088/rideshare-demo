#!/usr/bin/env bash
set -e

BASE="http://localhost:5000"
DRIVER_BASE="http://localhost:5002"

# Generate JWT token using pure bash + openssl (no external tools needed)
KEY="rideshare-demo-super-secret-signing-key-32chars"
header=$(echo -n '{"alg":"HS256","typ":"JWT"}' | base64 | tr -d '=' | tr '+/' '-_' | tr -d '\n')
exp=$(( $(date +%s) + 3600 ))
payload=$(echo -n "{\"exp\":$exp}" | base64 | tr -d '=' | tr '+/' '-_' | tr -d '\n')
signing_input="$header.$payload"
sig=$(echo -n "$signing_input" | openssl dgst -sha256 -hmac "$KEY" -binary | base64 | tr -d '=' | tr '+/' '-_' | tr -d '\n')
TOKEN="$signing_input.$sig"

echo ""
echo "=== RIDESHARE DEMO ==="

# --- Seed drivers ---
echo ""
echo "[1] Seeding 3 available drivers..."
D1=$(cat /proc/sys/kernel/random/uuid 2>/dev/null || uuidgen)
D2=$(cat /proc/sys/kernel/random/uuid 2>/dev/null || uuidgen)
D3=$(cat /proc/sys/kernel/random/uuid 2>/dev/null || uuidgen)
curl -sf -X POST "$DRIVER_BASE/api/drivers/$D1/available" \
  -H "Content-Type: application/json" -d '{"driverName":"Alice Smith"}' > /dev/null
curl -sf -X POST "$DRIVER_BASE/api/drivers/$D2/available" \
  -H "Content-Type: application/json" -d '{"driverName":"Bob Jones"}' > /dev/null
curl -sf -X POST "$DRIVER_BASE/api/drivers/$D3/available" \
  -H "Content-Type: application/json" -d '{"driverName":"Carol White"}' > /dev/null
echo "   Done. 3 drivers seeded."

# --- Happy path ---
echo ""
echo "[2] Booking a ride (happy path)..."
PASSENGER=$(cat /proc/sys/kernel/random/uuid 2>/dev/null || uuidgen)
RESPONSE=$(curl -sf -X POST "$BASE/api/bookings" \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d "{\"passengerId\":\"$PASSENGER\",\"pickupLocation\":\"Airport Terminal 1\",\"dropoffLocation\":\"City Centre Hotel\"}")
BOOKING_ID=$(echo "$RESPONSE" | jq -r '.bookingId')
echo "   BookingId: $BOOKING_ID"

echo ""
echo "[3] Polling for confirmation..."
STATUS=""
for i in $(seq 1 10); do
  sleep 0.5
  RESULT=$(curl -sf "$BASE/api/bookings/$BOOKING_ID" \
    -H "Authorization: Bearer $TOKEN" 2>/dev/null || echo '{}')
  STATUS=$(echo "$RESULT" | jq -r '.status // empty')
  DRIVER=$(echo "$RESULT" | jq -r '.driverName // empty')
  if [[ "$STATUS" == "Confirmed" || "$STATUS" == "Cancelled" ]]; then break; fi
done
echo "   Status: $STATUS — Driver: $DRIVER"

echo ""
echo "[4] View full trace in Jaeger:"
echo "   http://localhost:16686"

# --- Sad path ---
echo ""
echo "[5] Removing all drivers..."
curl -sf -X DELETE "$DRIVER_BASE/api/drivers/$D1/available" > /dev/null
curl -sf -X DELETE "$DRIVER_BASE/api/drivers/$D2/available" > /dev/null
curl -sf -X DELETE "$DRIVER_BASE/api/drivers/$D3/available" > /dev/null
echo "   Done. No drivers available."

echo ""
echo "[6] Booking a ride (sad path — no drivers)..."
PASSENGER2=$(cat /proc/sys/kernel/random/uuid 2>/dev/null || uuidgen)
RESPONSE2=$(curl -sf -X POST "$BASE/api/bookings" \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d "{\"passengerId\":\"$PASSENGER2\",\"pickupLocation\":\"Suburbs\",\"dropoffLocation\":\"Downtown\"}")
BOOKING_ID2=$(echo "$RESPONSE2" | jq -r '.bookingId')

echo ""
echo "[7] Polling for cancellation..."
STATUS2=""
for i in $(seq 1 10); do
  sleep 0.5
  RESULT2=$(curl -sf "$BASE/api/bookings/$BOOKING_ID2" \
    -H "Authorization: Bearer $TOKEN" 2>/dev/null || echo '{}')
  STATUS2=$(echo "$RESULT2" | jq -r '.status // empty')
  if [[ "$STATUS2" == "Confirmed" || "$STATUS2" == "Cancelled" ]]; then break; fi
done
echo "   Status: $STATUS2"

echo ""
echo "=== DEMO COMPLETE ==="
echo "Open Jaeger to see distributed traces: http://localhost:16686"
echo ""
