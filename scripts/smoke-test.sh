#!/usr/bin/env bash
# Füstteszt egy futó rendszer ellen: ./scripts/smoke-test.sh https://localhost admin@iskola.local 'jelszo'
# A CI is ezt futtatja, de telepítés után az üzemeltetők is használhatják.
set -euo pipefail

BASE="${1:-https://localhost}"
EMAIL="${2:-admin@iskola.local}"
PASS="${3:-Admin123!}"
C="curl -sk --fail-with-body"
ok() { echo "  OK  $1"; }
fail() { echo "  HIBA  $1"; exit 1; }

echo "Füstteszt: $BASE"

OUT=$($C "$BASE/api/health"); grep -q '"ok"' <<< "$OUT" && ok "health" || fail "health"

TOKEN=$($C -X POST "$BASE/api/auth/login" -H 'Content-Type: application/json' \
  -d "{\"email\":\"$EMAIL\",\"password\":\"$PASS\"}" | sed -E 's/.*"token":"([^"]+)".*/\1/')
[ -n "$TOKEN" ] && ok "bejelentkezés" || fail "bejelentkezés"
AUTH=(-H "Authorization: Bearer $TOKEN" -H 'Content-Type: application/json')

SERIAL="SMOKE-$(date +%s)"
DEV=$($C -X POST "$BASE/api/devices" "${AUTH[@]}" \
  -d "{\"name\":\"Füstteszt eszköz\",\"type\":\"teszt\",\"serialNumber\":\"$SERIAL\",\"roomId\":null}" \
  | sed -E 's/.*"id":([0-9]+).*/\1/')
ok "eszköz létrehozva (#$DEV)"
QR=$($C "$BASE/api/devices/$DEV" "${AUTH[@]}" | sed -E 's/.*"qrCode":"([^"]+)".*/\1/')
OUT=$($C "$BASE/api/devices/by-qr/$QR" "${AUTH[@]}"); grep -q "\"id\":$DEV" <<< "$OUT" && ok "eszköz keresése QR-kód alapján" || fail "QR keresés"

START=$(date -u -d '+1 day 08:00' +%Y-%m-%dT%H:%M:%SZ)
END=$(date -u -d '+1 day 10:00' +%Y-%m-%dT%H:%M:%SZ)
$C -X POST "$BASE/api/bookings" "${AUTH[@]}" \
  -d "{\"deviceId\":$DEV,\"startTime\":\"$START\",\"endTime\":\"$END\"}" > /dev/null && ok "foglalás" || fail "foglalás"

CODE=$(curl -sk -o /dev/null -w '%{http_code}' -X POST "$BASE/api/bookings" "${AUTH[@]}" \
  -d "{\"deviceId\":$DEV,\"startTime\":\"$START\",\"endTime\":\"$END\"}")
[ "$CODE" = "409" ] && ok "ütköző foglalás elutasítva (409)" || fail "ütköző foglalás elutasítva (409)"

TICKET=$($C -X POST "$BASE/api/tickets" "${AUTH[@]}" \
  -d "{\"deviceId\":$DEV,\"title\":\"Teszt hiba\",\"description\":\"Füstteszt hibajegy\"}" \
  | sed -E 's/.*"id":([0-9]+).*/\1/')
$C -X PATCH "$BASE/api/tickets/$TICKET/status" "${AUTH[@]}" -d '{"status":"InProgress"}' > /dev/null
$C -X PATCH "$BASE/api/tickets/$TICKET/status" "${AUTH[@]}" -d '{"status":"Resolved","comment":"kész"}' > /dev/null
ok "hibajegy: Új -> Folyamatban -> Megoldva"

TMPD=$(mktemp -d)
printf '\x89PNG\r\n\x1a\n\0\0\0\rIHDR' > "$TMPD/kep.png"
echo '<script>alert(1)</script>' > "$TMPD/hamis.jpg"
$C -X POST "$BASE/api/tickets/$TICKET/photo" -H "Authorization: Bearer $TOKEN" -F "file=@$TMPD/kep.png" > /dev/null
$C "$BASE/api/tickets/$TICKET/photo" -H "Authorization: Bearer $TOKEN" -o "$TMPD/le.png"
cmp -s "$TMPD/kep.png" "$TMPD/le.png" && ok "fotó feltöltés és letöltés" || fail "fotó feltöltés és letöltés"
CODE=$(curl -sk -o /dev/null -w '%{http_code}' -X POST "$BASE/api/tickets/$TICKET/photo" \
  -H "Authorization: Bearer $TOKEN" -F "file=@$TMPD/hamis.jpg")
[ "$CODE" = "400" ] && ok "nem kép fájl elutasítva (400)" || fail "nem kép fájl elutasítva (400)"
$C -X DELETE "$BASE/api/tickets/$TICKET/photo" "${AUTH[@]}" > /dev/null
rm -rf "$TMPD"

OUT=$($C "$BASE/api/stats" "${AUTH[@]}"); grep -q '"openTickets"' <<< "$OUT" && ok "statisztika" || fail "statisztika"

UEMAIL="smoke$(date +%s)@teszt.local"
UID_=$($C -X POST "$BASE/api/users" "${AUTH[@]}" \
  -d "{\"email\":\"$UEMAIL\",\"fullName\":\"Teszt Diák\",\"password\":\"Diak12345\",\"role\":\"Diák\"}" \
  | sed -E 's/.*"id":([0-9]+).*/\1/')
STOKEN=$($C -X POST "$BASE/api/auth/login" -H 'Content-Type: application/json' \
  -d "{\"email\":\"$UEMAIL\",\"password\":\"Diak12345\"}" | sed -E 's/.*"token":"([^"]+)".*/\1/')
CODE=$(curl -sk -o /dev/null -w '%{http_code}' "$BASE/api/users" -H "Authorization: Bearer $STOKEN")
[ "$CODE" = "403" ] && ok "diák nem éri el a felhasználókezelést (403)" || fail "diák nem éri el a felhasználókezelést (403)"
$C -X DELETE "$BASE/api/users/$UID_" "${AUTH[@]}" > /dev/null

$C -X DELETE "$BASE/api/devices/$DEV" "${AUTH[@]}" > /dev/null && ok "takarítás" || fail "takarítás"
# E-mail ellenőrzés, ha fut a Mailpit teszt-levelezőszerver (MAILPIT_URL=http://localhost:8025)
if [ -n "${MAILPIT_URL:-}" ]; then
  for i in $(seq 1 10); do
    N=$(curl -s "$MAILPIT_URL/api/v1/search?query=subject:%22Foglal%C3%A1s%20visszaigazolva%22" | sed -E 's/.*"messages_count":([0-9]+).*/\1/')
    [ "${N:-0}" -gt 0 ] && break
    sleep 1
  done
  [ "${N:-0}" -gt 0 ] && ok "foglalás visszaigazoló e-mail megérkezett" || fail "foglalás visszaigazoló e-mail megérkezett"
  N=$(curl -s "$MAILPIT_URL/api/v1/search?query=subject:%22%C3%9Aj%20hibajegy%22" | sed -E 's/.*"messages_count":([0-9]+).*/\1/')
  [ "${N:-0}" -gt 0 ] && ok "új hibajegy e-mail az adminnak megérkezett" || fail "új hibajegy e-mail az adminnak megérkezett"
fi

echo "Minden rendben."
