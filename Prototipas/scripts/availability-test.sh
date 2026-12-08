#!/usr/bin/env bash
# Pasiekiamumo (patikimumo) bandymas.
# Kas sekundę kreipiasi į /health ir į prisijungusio vartotojo GET /api/feed, rašo rezultatus į CSV
# ir gale išveda: užklausų skaičių, sėkmingų %, ilgiausią neveikimo trukmę (s).
#
# Naudojimas (iš Prototipas katalogo, kai sistema paleista su "docker compose up -d --build"):
#   ./scripts/availability-test.sh                      # 10 min., http://localhost:8080
#   ./scripts/availability-test.sh -d 5 -k 120          # 5 min., 120-ąją sekundę nulaužiamas procesas
#
# Parametrai:
#   -d MIN    trukmė minutėmis (numatyta 10)
#   -u URL    programos adresas (numatyta http://localhost:8080)
#   -U VARD   vartotojas (numatyta vu-viewer)
#   -P SLAPT  slaptažodis (numatyta Stocki2026!)
#   -k SEK    po tiek sekundžių automatiškai įvykdyti "docker compose exec stocki sh -c 'kill 1'"
#             (proceso nulūžimo imitacija; 0 – neimituoti, numatyta 0)
#
# Sėkmės kriterijus: >= 99 % sėkmingų užklausų ir ilgiausias neveikimas < 15 s.

set -u

DURATION_MINUTES=10
BASE_URL="http://localhost:8080"
USERNAME="vu-viewer"
PASSWORD="Stocki2026!"
CRASH_AT_SECOND=0

while getopts "d:u:U:P:k:" option; do
    case "$option" in
        d) DURATION_MINUTES="$OPTARG" ;;
        u) BASE_URL="$OPTARG" ;;
        U) USERNAME="$OPTARG" ;;
        P) PASSWORD="$OPTARG" ;;
        k) CRASH_AT_SECOND="$OPTARG" ;;
        *) echo "Netinkamas parametras. Žr. komentarą failo pradžioje." >&2; exit 2 ;;
    esac
done

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
PROJECT_DIR="$(cd "$SCRIPT_DIR/.." && pwd)"
RESULTS_DIR="$SCRIPT_DIR/results"
RUN_ID="$(date +%Y%m%d-%H%M%S)"
CSV_FILE="$RESULTS_DIR/availability-$RUN_ID-sh.csv"
SUMMARY_FILE="$RESULTS_DIR/availability-$RUN_ID-sh-summary.txt"
COOKIE_JAR="$(mktemp)"
trap 'rm -f "$COOKIE_JAR"' EXIT

mkdir -p "$RESULTS_DIR"

now() { date +%s.%N; }

# Grąžina HTTP statusą (000 – nėra ryšio arba viršytas 2 s laukimas)
http_status() {
    curl -s -o /dev/null -w "%{http_code}" --max-time 2 "$@" || true
}

login() {
    http_status -c "$COOKIE_JAR" -H "Content-Type: application/json" \
        -d "{\"username\":\"$USERNAME\",\"password\":\"$PASSWORD\"}" "$BASE_URL/api/auth/login"
}

if [ "$(login)" != "200" ]; then
    echo "Nepavyko prisijungti prie $BASE_URL kaip $USERNAME. Ar sistema paleista?" >&2
    exit 1
fi

echo "timestamp,elapsed_s,health_status,feed_status,ok" > "$CSV_FILE"
echo "Bandymas: $DURATION_MINUTES min., $BASE_URL, vartotojas $USERNAME"
echo "CSV: $CSV_FILE"
if [ "$CRASH_AT_SECOND" -gt 0 ]; then
    echo "Proceso nulūžimas bus imituotas po $CRASH_AT_SECOND s."
else
    echo "Proceso nulūžimui imituoti kitame terminale paleiskite: docker compose exec stocki sh -c 'kill 1'"
fi

start_time=$(now)
end_epoch=$(( $(date +%s) + DURATION_MINUTES * 60 ))
total_requests=0
successful_requests=0
outage_start=""
longest_outage=0
crash_done=0

while [ "$(date +%s)" -lt "$end_epoch" ]; do
    tick_start=$(now)
    elapsed=$(awk -v a="$tick_start" -v b="$start_time" 'BEGIN { printf "%.1f", a - b }')

    if [ "$CRASH_AT_SECOND" -gt 0 ] && [ "$crash_done" -eq 0 ] && [ "${elapsed%.*}" -ge "$CRASH_AT_SECOND" ]; then
        echo "[$elapsed s] Imituojamas proceso nulūžimas (kill 1)..."
        (cd "$PROJECT_DIR" && docker compose exec -T stocki sh -c 'kill 1' >/dev/null 2>&1 &)
        crash_done=1
    fi

    health=$(http_status "$BASE_URL/health")
    feed=$(http_status -b "$COOKIE_JAR" "$BASE_URL/api/feed")

    # 401 reikštų, kad po perkrovimo slapukas nebegalioja (prarasti raktai) – tai skaičiuojama kaip klaida,
    # bet prisijungiama iš naujo, kad bandymas tęstųsi
    if [ "$feed" = "401" ]; then
        login > /dev/null
    fi

    total_requests=$((total_requests + 2))
    [ "$health" = "200" ] && successful_requests=$((successful_requests + 1))
    [ "$feed" = "200" ] && successful_requests=$((successful_requests + 1))

    if [ "$health" = "200" ] && [ "$feed" = "200" ]; then
        ok=1
        if [ -n "$outage_start" ]; then
            duration=$(awk -v a="$tick_start" -v b="$outage_start" 'BEGIN { printf "%.1f", a - b }')
            echo "[$elapsed s] Sistema vėl pasiekiama po $duration s"
            longest_outage=$(awk -v a="$duration" -v b="$longest_outage" 'BEGIN { print (a > b) ? a : b }')
            outage_start=""
        fi
    else
        ok=0
        if [ -z "$outage_start" ]; then
            outage_start="$tick_start"
            echo "[$elapsed s] Neveikia: /health=$health, /api/feed=$feed"
        fi
    fi

    echo "$(date -u +%Y-%m-%dT%H:%M:%SZ),$elapsed,$health,$feed,$ok" >> "$CSV_FILE"

    # Laukiama iki kitos sekundės pradžios
    sleep "$(awk -v s="$tick_start" -v n="$(now)" 'BEGIN { r = 1 - (n - s); print (r > 0) ? r : 0 }')"
done

if [ -n "$outage_start" ]; then
    duration=$(awk -v a="$(now)" -v b="$outage_start" 'BEGIN { printf "%.1f", a - b }')
    longest_outage=$(awk -v a="$duration" -v b="$longest_outage" 'BEGIN { print (a > b) ? a : b }')
fi

success_percent=$(awk -v s="$successful_requests" -v t="$total_requests" 'BEGIN { printf "%.2f", (t > 0) ? 100 * s / t : 0 }')
verdict=$(awk -v p="$success_percent" -v o="$longest_outage" 'BEGIN { print (p >= 99 && o < 15) ? "PASIEKTAS" : "NEPASIEKTAS" }')

{
    echo "Pasiekiamumo bandymo rezultatai ($RUN_ID)"
    echo "Adresas: $BASE_URL, trukmė: $DURATION_MINUTES min., nulūžimas: $([ "$CRASH_AT_SECOND" -gt 0 ] && echo "po $CRASH_AT_SECOND s" || echo "rankinis / nebuvo")"
    echo "Užklausų skaičius: $total_requests"
    echo "Sėkmingų užklausų: $successful_requests ($success_percent %)"
    echo "Ilgiausias neveikimas: $longest_outage s"
    echo "Sėkmės kriterijus (>= 99 % ir < 15 s): $verdict"
    echo "CSV: $CSV_FILE"
} | tee "$SUMMARY_FILE"
