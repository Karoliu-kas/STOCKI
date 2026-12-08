# Stocki

SaaS sistema pradedantiesiems investuotojams: naujienos apie organizacijos sekamas įmones gaunamos iš NewsAPI,
analizuojamos Gemini AI (santrauka, tonas, svarbos balas) ir rodomos vienoje vietoje. Sistema skirta keliems
klientams (organizacijoms): kiekviena organizacija turi savo sekamas įmones, naujienas, naudotojus su rolėmis
ir savo nustatymą (minimalų rodomos naujienos svarbos balą).

## Dokumentacija

| Dokumentas | Turinys |
|---|---|
| [docs/PAAISKINIMAS.md](docs/PAAISKINIMAS.md) | Detalus kodo paaiškinimas: architektūra, užklausos kelias, SOLID, gynimo klausimai |
| [docs/architektura-medziaga.md](docs/architektura-medziaga.md) | Medžiaga architektūros dokumentui: schema, komponentai, palyginimas su I etapu, testų sąrašas |
| [docs/kokybes-atributas.md](docs/kokybes-atributas.md) | Kokybės atributas (patikimumas): tikslas, pakartojamas bandymas, rezultatai |
| [docs/ai-ivertinimas.md](docs/ai-ivertinimas.md) | AI atsakymų kokybės vertinimas: kriterijus, paleidimas, rezultatai |

## Struktūra

| Projektas / katalogas | Atsakomybė |
|---|---|
| `Stocki.Core` | Modeliai, sąsajos ir pagrindinė logika (`NewsFeedService`, `NewsAnalyzer`, `ArticleQueryService`, `AuthService`, haliucinacijų filtras). Nepriklauso nuo jokių išorinių servisų. |
| `Stocki.Services` | Sąsajų įgyvendinimai: SQLite (EF Core), NewsAPI ir Gemini klientai, seed duomenys. |
| `Stocki.Api` | ASP.NET Core Web API, autentifikacija, rolės, `/health` ir frontend (`wwwroot`). |
| `Stocki.Tests` | xUnit testai: pagrindinis modulis su fake'ais, SQLite saugyklos testai, integraciniai API testai. |
| `Stocki.Evaluation` | Konsolinė programa AI kokybei vertinti su tikru Gemini. |
| `scripts/` | Pasiekiamumo bandymo skriptai (`.sh` ir `.ps1`), rezultatai `scripts/results/`. |
| `evaluation/` | AI vertinimo pavyzdžiai (`articles.json`) ir rezultatai. |
| `Dockerfile`, `docker-compose*.yml`, `.env.example` | Konteinerizuotas paleidimas. `../render.yaml` – diegimas debesyje. |

## Įrankiai ir versijos

| Įrankis | Versija | Kam |
|---|---|---|
| .NET SDK | 10.0 (išbandyta 10.0.301) | kompiliavimas, testai, paleidimas be Docker |
| Docker Desktop (Windows/macOS) arba Docker Engine + Compose plugin (Linux) | Docker 24+, Compose v2 | `docker compose up --build` |
| ASP.NET Core, EF Core, EF Core SQLite | 10.0.9 | API ir duomenų bazė (NuGet, atsisiunčiama automatiškai) |
| xUnit / Microsoft.AspNetCore.Mvc.Testing | 2.9.3 / 10.0.9 | testai |
| `dotnet-ef` (vietinis įrankis, `dotnet-tools.json`) | 10.0.9 | tik naujoms migracijoms kurti |
| Naršyklė | bet kuri šiuolaikinė | frontend |
| `curl` + `bash` arba PowerShell 5.1+ | – | pasiekiamumo bandymas |

Išoriniai raktai: **Gemini API** (privalomas, https://aistudio.google.com/apikey) ir **NewsAPI** (neprivalomas,
https://newsapi.org; be jo naudokite pavyzdines naujienas `NewsApi__UseSampleData=true`).

## Paleidimas su Docker (rekomenduojama)

Visos komandos – iš `Prototipas` katalogo.

1. Sukurkite `.env` iš pavyzdžio ir įrašykite raktus:

   ```bash
   cp .env.example .env          # PowerShell: Copy-Item .env.example .env
   ```

   `.env` faile užpildykite `Gemini__ApiKey=` ir `NewsApi__ApiKey=`.
   **Jei NewsAPI rakto nėra**, nustatykite `NewsApi__UseSampleData=true` – tada naudojamos išgalvotos
   pavyzdinės naujienos (`Stocki.Services/SampleData/SampleArticles.cs`), o Gemini analizė vis tiek tikra.

2. Paleiskite **viena komanda**:

   ```bash
   docker compose up --build
   ```

3. Atidarykite http://localhost:8080 (sveikatos patikra: http://localhost:8080/health).

Kaip konteineris gauna konfigūraciją: `docker-compose.yml` → `env_file: .env` perduoda kintamuosius į
konteinerį; ASP.NET Core juos skaito kaip konfigūraciją (`Gemini__ApiKey` = `Gemini:ApiKey` iš appsettings).
Numatytosios reikšmės DB keliui ir raktų katalogui nustatytos `Dockerfile` `ENV` eilutėje.
SQLite DB ir prisijungimo raktai saugomi docker volume `stocki-data` (`/app/data`), todėl išlieka perkrovus.

Naudingos komandos: `docker compose ps` (būsena „healthy“), `docker compose logs -f`, `docker compose down`
(sustabdyti), `docker compose down -v` (sustabdyti ir **ištrinti** DB).

## Paleidimas be Docker

```bash
dotnet user-secrets set "Gemini:ApiKey" "<Gemini raktas>" --project Stocki.Api
dotnet user-secrets set "NewsApi:ApiKey" "<NewsAPI raktas>" --project Stocki.Api   # arba UseSampleData
dotnet run --project Stocki.Api --launch-profile http
```

Atidarykite http://localhost:5094. Duomenų bazė `Stocki.Api/stocki.db` sukuriama ir migruojama automatiškai.
Jei liko senas prototipo `stocki.db`, jį ištrinkite (senos DB schemos palaikyti nereikia).
Pavyzdinės naujienos be NewsAPI: `appsettings.json` → `NewsApi:UseSampleData: true`
(arba aplinkos kintamasis `NewsApi__UseSampleData=true`).

## Vartotojai ir organizacijos (seed duomenys)

Visų vartotojų slaptažodis: **`Stocki2026!`**

| Vartotojas | Organizacija | Rolė | Sekamos įmonės |
|---|---|---|---|
| `vu-admin` | Investavimo klubas VU | Admin | Apple, Microsoft, Nvidia |
| `vu-viewer` | Investavimo klubas VU | Viewer | (tos pačios) |
| `kaunas-admin` | Kauno investuotojai | Admin | Apple, Tesla, Amazon |
| `kaunas-viewer` | Kauno investuotojai | Viewer | (tos pačios) |

- **Admin**: prideda / pašalina sekamas įmones, atnaujina naujienas, trina naujienas, keičia organizacijos nustatymą.
- **Viewer**: tik skaito savo organizacijos duomenis.
- Vieša registracija **išjungta**: naujas vartotojas negali pats pasirinkti organizacijos (kitaip galėtų matyti
  svetimus duomenis). Vartotojai sukuriami kartu su organizacijomis (`Stocki.Services/Data/SeedData.cs`).

## Nustatymai

Visi nustatymai – `Stocki.Api/appsettings.json`, perrašomi aplinkos kintamaisiais (`Skyrius__Raktas`).

| Nustatymas | Reikšmė |
|---|---|
| `NewsApi:UseSampleData` | `true` – vietoj NewsAPI pavyzdinės naujienos (rakto nereikia) |
| `Gemini:Model` / `Temperature` / `ThinkingLevel` | Gemini modelis, atsitiktinumas (0), mąstymo lygis (`minimal`) |
| `NewsFeed:RefreshCooldown` | Minimalus laikas tarp tos pačios organizacijos tos pačios įmonės atnaujinimų |
| `NewsFeed:MaxArticlesPerRefresh` | Kiek naujienų daugiausiai analizuojama per kartą |
| `NewsFeed:MinTextLength` | Trumpesnės naujienos neanalizuojamos |
| `Analysis:MaxAttempts` | Kiek kartų bandoma gauti teisingą AI atsakymą |
| `ConnectionStrings:Stocki` | SQLite failo kelias |
| `DataProtection:KeysPath` | Prisijungimo slapukų raktų katalogas (konteineryje – volume) |
| `UseHttpsRedirection` | `false` konteineryje / debesyje |
| Organizacijos `MinImportanceScore` (DB, keičia Admin) | Rodomos tik naujienos, kurių svarba ≥ šio slenksčio |

## Demonstravimo žingsniai (gynimui)

Paleiskite sistemą (`docker compose up --build`) ir atidarykite http://localhost:8080.

1. **Pagrindinis scenarijus.** Prisijunkite `vu-admin` → atidarykite „Apple“ → „Atnaujinti naujienas“.
   Sistema gauna naujienas (NewsAPI arba pavyzdines), atmeta per trumpas ir jau turimas (pagal URL),
   siunčia jas Gemini ir parodo santrauką, toną, svarbą bei nuorodą. Grįžus į „Mano akcijos“ naujienos matomos
   bendroje juostoje. Paspaudus dar kartą: „Naujienos buvo atnaujintos neseniai…“ (cooldown).
2. **Klaidos atvejis.** `docker compose -f docker-compose.yml -f docker-compose.faults.yml up -d` →
   kaip `vu-admin` atnaujinkite kitą sekamą įmonę → „Šiuo metu nepavyko gauti naujienų. Bandykite vėliau.“,
   jau išsaugotos naujienos vis tiek rodomos. Grąžinti: `docker compose up -d`.
   AI klaida (3 kartus blogas JSON) rodoma testu `ApiFaultToleranceTests`.
3. **Klientų izoliacija.** Kaip `vu-admin` sužinokite savo naujienos ID (naršyklės DevTools → Network →
   `api/feed`). Prisijunkite `kaunas-viewer` kitoje naršyklėje / inkognito lange ir atidarykite
   `http://localhost:8080/api/articles/<ID>` → **404**. Tą pačią naujieną `vu-viewer` mato (200).
   Kodo vieta: `ArticleRepository.ForOrganization`, `ClaimsPrincipalExtensions.GetOrganizationId`.
4. **Rolės.** Prisijunkite `vu-viewer` – nėra mygtukų „Pridėti akciją“, „Atnaujinti“, „Ištrinti“, nustatymas
   neredaguojamas. Net ir išsiuntus užklausą tiesiogiai serveris grąžina **403**:
   ```bash
   curl -s -c v.txt -H "Content-Type: application/json" -d '{"username":"vu-viewer","password":"Stocki2026!"}' http://localhost:8080/api/auth/login
   curl -s -o /dev/null -w "%{http_code}\n" -b v.txt -X POST http://localhost:8080/api/companies/1/articles/refresh   # 403
   ```
   `vu-admin` tą patį veiksmą atlieka sėkmingai.
5. **Kliento nustatymo poveikis.** Abi organizacijos seka Apple. Atnaujinkite Apple ir VU, ir Kaune.
   Kaip `vu-admin` „Organizacijos nustatymai“ → minimalus svarbos balas, pvz., 7 → „Išsaugoti“:
   VU juostoje lieka tik svarbios naujienos, o `kaunas-viewer` juosta nepasikeičia (jų slenkstis 1).
   Įrodantys testai: `OrganizationSettingsTests`, `FeedTests`.
6. **Būsenos nelaikymas.** Prisijunkite, tada `docker compose restart` (arba `docker compose exec stocki sh -c 'kill 1'`)
   → atnaujinus puslapį liekate prisijungę (slapukas iššifruojamas raktais iš volume). Testas: `StatelessApiTests`.
7. **Pasiekiamumo bandymas.** `./scripts/availability-test.sh -d 10 -k 120`
   (Windows: `powershell -ExecutionPolicy Bypass -File .\scripts\availability-test.ps1 -CrashAtSecond 120`).
   Aprašas ir rezultatų lentelė: [docs/kokybes-atributas.md](docs/kokybes-atributas.md).
8. **AI vertinimas.** Užpildykite `evaluation/articles.json` `expectedSentiment` →
   `dotnet run --project Stocki.Evaluation -- evaluation/articles.json`. Žr. [docs/ai-ivertinimas.md](docs/ai-ivertinimas.md).

## Testai

```bash
dotnet test                                                        # visi testai
dotnet test --filter "FullyQualifiedName~Stocki.Tests.Core"        # pagrindinis modulis (II etapo testai)
dotnet test --filter "FullyQualifiedName~Stocki.Tests.Integration" # API: izoliacija, rolės, gedimai, būsena
dotnet test --filter "FullyQualifiedName~Isolation"                # tik klientų izoliacija
```

Integraciniai testai paleidžia tikrą API atmintyje (`WebApplicationFactory`) su laikina SQLite DB,
o NewsAPI ir Gemini pakeisti fake'ais – Docker ir API raktų nereikia.

## Diegimas debesyje (Render)

Pasirinktas **Render**, nes jis tiesiogiai diegia tą patį `Dockerfile` iš GitHub ir turi persistent disk
(SQLite failui reikia nuolatinio disko – be jo DB ir prisijungimo raktai dingtų po kiekvieno diegimo
ar perkrovimo; tinklinis Azure Files diskas SQLite failų užrakinimui netinka).

Diegimo aprašas kaip kodas: [`../render.yaml`](../render.yaml) (Render Blueprint).

1. Įkelkite repozitoriją į GitHub (`render.yaml` turi būti repozitorijos šaknyje).
2. https://dashboard.render.com → **New → Blueprint** → pasirinkite repozitoriją → Render perskaito `render.yaml`.
3. Kai Render paprašys, įveskite slaptas reikšmes: `Gemini__ApiKey` ir `NewsApi__ApiKey`
   (be NewsAPI rakto pakeiskite `NewsApi__UseSampleData` į `true`).
4. **Apply** → Render sukompiliuoja Docker atvaizdą, prijungia 1 GB diską `/app/data` ir tikrina `/health`.
5. Programa pasiekiama `https://stocki-<id>.onrender.com`. Patikra:
   ```bash
   curl https://stocki-<id>.onrender.com/health      # Healthy
   ```
6. Pakartotinis diegimas: kiekvienas `git push` į pagrindinę šaką automatiškai perdiegia paslaugą
   (arba skydelyje **Manual Deploy → Deploy latest commit**).

Aplinkos kintamieji debesyje (nustatomi `render.yaml`): `ConnectionStrings__Stocki=Data Source=/app/data/stocki.db`,
`DataProtection__KeysPath=/app/data/keys`, `UseHttpsRedirection=false` (HTTPS užbaigia Render),
`ASPNETCORE_HTTP_PORTS=8080`, `Gemini__Model`, `NewsApi__UseSampleData`.

Pastabos:
- Persistent disk veikia tik mokamame plane (Starter). Nemokamame plane paslauga veiktų, bet DB būtų
  ištrinama po kiekvieno perkrovimo – demonstracijai to gali pakakti, bet duomenys neišliktų.
- Jei žurnale matote `unable to open database file`, diskas prijungtas tik root teisėmis: `Dockerfile`
  eilutę `USER app` pakeiskite į `USER root` ir perdiekite.
- SQLite tinka vienai paslaugos instancijai; keliems serveriams reikėtų PostgreSQL (kodas keistųsi tik
  `Stocki.Services/DependencyInjection.cs` – `UseSqlite` → `UseNpgsql` – ir migracijose).
