# Kokybės atributas: patikimumas (pasiekiamumas)

## 1. Tikslas

I etape pasirinktas atributas – **patikimumas**: sistema priklauso nuo išorinių paslaugų (NewsAPI ir Gemini),
kurios gali neveikti, grąžinti klaidas ar sugadintą JSON. I etape sėkmės kriterijus buvo aprašytas kokybiškai
(„įvykus klaidai išvedamas aiškus pranešimas“). III etape jis paverstas **išmatuojamu pasiekiamumo tikslu**:

| Nr. | Sėkmės kriterijus | Kaip matuojama |
|---|---|---|
| K1 | Per bandymą ≥ **99 %** sėkmingų atsakymų (`/health` ir `GET /api/feed` grąžina 200) | `scripts/availability-test.*` suvestinė |
| K2 | Nulūžus serverio procesui sistema atsistato per **< 15 s** | ilgiausias neveikimo laikotarpis suvestinėje |
| K3 | Neveikiant NewsAPI ir Gemini svetainė ir išsaugotos naujienos pasiekiamos **100 %** laiko, o „Atnaujinti naujienas“ grąžina tvarkingą pranešimą | suvestinė su `docker-compose.faults.yml` + rankinis refresh |
| K4 | Prisijungęs vartotojas po perkrovimo **lieka prisijungęs** (nėra 401) | CSV stulpelis `feed_status` po nulūžimo lieka 200 |

Kodėl tai svarbu: naudotojas (investuotojas) turi bet kada pasiekti jau išanalizuotas naujienas, net jei išoriniai
servisai laikinai neveikia ar serverio procesas nulūžta. Prižiūrinčiam žmogui svarbu, kad sistema atsistatytų pati.

## 2. Įgyvendinti sprendimai (kas padeda pasiekti tikslą)

| Sprendimas | Kur kode | Ką duoda |
|---|---|---|
| Išorinių API klaidos paverčiamos būsenomis, ne išimtimis | `Stocki.Services/NewsApi/NewsApiClient.cs` (`NewsSourceException`), `Stocki.Core/News/NewsFeedService.cs` (`catch (NewsSourceException)`) | NewsAPI neveikiant serveris negrąžina 500 – grąžina „Šiuo metu nepavyko gauti naujienų. Bandykite vėliau.“ |
| AI atsakymo tikrinimas ir 3 bandymai | `Stocki.Core/Analysis/NewsAnalyzer.cs`, `AnalysisResponseParser.cs` | Blogas JSON ar Gemini klaida nenulaužia užklausos |
| Išsaugotos naujienos skaitomos tik iš DB | `Stocki.Core/News/ArticleQueryService.cs`, `ArticleRepository.cs` | Skaitymas visai nepriklauso nuo išorinių API |
| `restart: unless-stopped` | `docker-compose.yml` | Nulūžus procesui Docker jį paleidžia iš naujo |
| `/health` + Docker `healthcheck` | `Stocki.Api/Program.cs` (`MapHealthChecks`), `docker-compose.yml` | Matoma, ar programa veikia ir pasiekia DB |
| Būsenos nelaikymas: slapuke claims, Data Protection raktai volume'e | `ServiceCollectionExtensions.AddStockiDataProtection`, `docker-compose.yml` (`stocki-data`) | Po perkrovimo vartotojams nereikia jungtis iš naujo (K4) |
| DB ir raktai volume'e | `docker-compose.yml` → `/app/data` | Naujienos ir prisijungimai išlieka perkrovus konteinerį |

## 3. Bandymo sąlygos

- Kompiuteris su Docker Desktop (Windows) arba Docker Engine (Linux), laisvas prievadas 8080.
- Sistema paleista su `docker compose up -d --build` iš `Prototipas` katalogo, `.env` užpildytas
  (galima `NewsApi__UseSampleData=true`).
- Bandymo vartotojas: `vu-viewer` / `Stocki2026!` (organizacija „Investavimo klubas VU“).
- Prieš bandymą kaip `vu-admin` atnaujinkite bent vienos įmonės naujienas (kad juosta nebūtų tuščia).
- Trukmė: 10 min. (parametras), užklausos kas 1 s: `/health` ir `GET /api/feed` (2 užklausos per sekundę).
- Užklausos laukimo riba – 2 s (ilgiau = nesėkmė).
- Proceso nulūžimas imituojamas komanda `docker compose exec stocki sh -c 'kill 1'`.
  **Pastaba:** `docker stop` ir `docker kill` restart politikos neaktyvuoja (Docker laiko tai rankiniu sustabdymu),
  todėl naudojamas `kill 1` konteinerio viduje – taip elgiasi tikras proceso nulūžimas.

## 4. Žingsniai

Visos komandos vykdomos iš `Prototipas` katalogo.

### A. Bazinis bandymas + proceso nulūžimas (K1, K2, K4)

```bash
docker compose up -d --build
docker compose ps                       # STATUS turi būti "healthy"

# Linux / macOS / Git Bash: 10 min., 120-ąją sekundę automatiškai nulaužiamas procesas
./scripts/availability-test.sh -d 10 -k 120
```

```powershell
# Windows PowerShell
powershell -ExecutionPolicy Bypass -File .\scripts\availability-test.ps1 -DurationMinutes 10 -CrashAtSecond 120
```

Jei norite nulaužti rankiniu būdu (be `-k`), bandymo metu (pvz., po 2 min.) kitame terminale:

```bash
docker compose exec stocki sh -c 'kill 1'
docker compose ps     # matysite, kad konteineris paleistas iš naujo (STATUS "Up X seconds")
```

### B. Išoriniai API neveikia (K3)

```bash
# NewsAPI ir Gemini nukreipiami į neegzistuojantį adresą
docker compose -f docker-compose.yml -f docker-compose.faults.yml up -d --build

./scripts/availability-test.sh -d 5        # arba .ps1 -DurationMinutes 5
```

Bandymo metu naršyklėje prisijunkite kaip `vu-admin`, atidarykite įmonę ir paspauskite „Atnaujinti naujienas“
(arba komanda žemiau). Laukiamas pranešimas: **„Šiuo metu nepavyko gauti naujienų. Bandykite vėliau.“**,
o anksčiau išsaugotos naujienos vis tiek rodomos.

```bash
curl -s -c admin.txt -H "Content-Type: application/json" \
     -d '{"username":"vu-admin","password":"Stocki2026!"}' http://localhost:8080/api/auth/login
curl -s -b admin.txt -X POST http://localhost:8080/api/companies/1/articles/refresh
```

Pastaba: refresh turi cooldown (15 min.). Jei ką tik atnaujinote, gausite „Naujienos buvo atnaujintos neseniai“ –
tuomet pabandykite kitą sekamą įmonę (pvz., `companies/2` – Microsoft).

Grąžinimas į normalų režimą: `docker compose up -d`.

## 5. Kur atsiranda rezultatai

- `scripts/results/availability-<data>-sh.csv` (arba `-ps.csv`) – kiekvienos sekundės įrašas:
  `timestamp, elapsed_s, health_status, feed_status, ok` (statusas `000`/`0` – nėra ryšio).
- `scripts/results/availability-<data>-sh-summary.txt` – suvestinė: užklausų skaičius, sėkmingų %,
  ilgiausias neveikimas (s) ir ar kriterijus pasiektas.
- Šie failai **įkeliami į git** kaip faktinio rezultato įrodymas.

Automatiniai testai, kurie tikrina tą pačią savybę be Docker (`dotnet test`):
`ApiFaultToleranceTests` (NewsAPI neveikia, AI 3 kartus grąžina blogą JSON),
`StatelessApiTests` (slapukas galioja naujame procese), `HealthAndAuthTests` (`/health` be prisijungimo).

## 6. Faktiniai rezultatai (užpildyti paleidus)

| Bandymas | Data | Trukmė | Užklausų | Sėkmingų % | Ilgiausias neveikimas (s) | 401 po perkrovimo? | Kriterijus pasiektas? | Rezultatų failas |
|---|---|---|---|---|---|---|---|---|
| A. Bazinis + `kill 1` | | 10 min. | | | | | | |
| B. Išoriniai API neveikia | | 5 min. | | | | | | |
| B. Refresh pranešimas | | – | – | – | – | – | | (ekrano kopija / curl išvestis) |

### Išvada (užpildyti)

- K1: ...
- K2: ...
- K3: ...
- K4: ...
- Palyginimas su I etapo planu: I etape planuota „try-catch blokai, pakartotinių užklausų limitas ir duomenų filtrai“.
  Jie įgyvendinti (žr. 2 skyrių) ir papildyti konteinerio lygio priemonėmis (`restart`, `healthcheck`, volume),
  nes III etape tikrinamas visos sistemos pasiekiamumas, ne tik pavienės klaidos.

> Pastaba apie skaičiavimą: per 10 min. yra ~1200 užklausų. 99 % riba leidžia ~12 nesėkmingų užklausų,
> t. y. ~6 s neveikimo. Jei atsistatymas trunka 7–8 s, kriterijus K1 gali būti nepasiektas net pasiekus K2 –
> tokiu atveju tai reikia pažymėti išvadoje (ir, jei reikia, bandymą kartoti ilgesnį, pvz., `-d 15`).
