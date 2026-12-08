# Stocki – kodo paaiškinimas (pasiruošimui gynimui)

Šis dokumentas skirtas man pačiam: ką daro kiekviena dalis, kaip keliauja užklausa, kur tikrinamos teisės,
kaip atsakyti į tikėtinus klausimus ir kur keisti kodą, jei paprašys dėstytojas.

---

## 1. Projektų ir aplankų atsakomybės

Sistema suskirstyta į sluoksnius. Svarbiausia taisyklė: **priklausomybės eina tik į vidų** –
`Api` → `Services` → `Core`. `Core` nežino nei apie duomenų bazę, nei apie HTTP, nei apie Gemini.

```
Stocki.Api ──────► Stocki.Services ──────► Stocki.Core
   │                     (EF Core, HTTP klientai)   (modeliai, sąsajos, logika)
   └──────────────────────────────────────────────►
Stocki.Tests ─► visi trys      Stocki.Evaluation ─► Core + Services
```

### Stocki.Core – pagrindinė logika (be infrastruktūros)

| Aplankas | Kas jame | Svarbiausi failai |
|---|---|---|
| `Models/` | Duomenų klasės | `Organization` (klientas + `MinImportanceScore`), `User` (+ `OrganizationId`, `Role`), `UserRole`, `Company` (bendras katalogas), `OrganizationCompany` (organizacijos sekama įmonė + `LastFetchedAt`), `Article` (+ `OrganizationId`), `NewsItem` (dar neišsaugota naujiena), `NewsAnalysis` (patikrintas AI rezultatas), `Sentiment` |
| `Interfaces/` | Sąsajos, kurias įgyvendina `Services` | `INewsSource`, `ILanguageModelClient`, `INewsAnalyzer`, `IArticleRepository`, `ICompanyRepository`, `IOrganizationRepository`, `IUserRepository`, `IPasswordHasher` |
| `News/` | Pagrindinis modulis | `NewsFeedService` (atnaujinimas), `ArticleQueryService` (skaitymas + kliento nustatymas), `NewsFeedOptions`, `NewsRefreshResult` |
| `Analysis/` | AI analizė | `NewsAnalyzer` (3 bandymai), `AnalysisPrompt` (užklausos tekstas), `AnalysisResponseParser` (JSON tikrinimas), `SummaryNumberChecker` (haliucinacijų filtras), `AnalysisOutcome`, `AnalysisOptions` |
| `Auth/` | Prisijungimas | `AuthService` |
| `Exceptions/` | Išorinių servisų klaidos | `NewsSourceException` (Unavailable / RateLimited), `LanguageModelException` |

### Stocki.Services – infrastruktūra (sąsajų įgyvendinimai)

| Aplankas | Kas jame |
|---|---|
| `Data/AppDbContext.cs` | EF Core kontekstas (lentelės `Organizations`, `Users`, `Companies`, `OrganizationCompanies`, `Articles`) |
| `Data/Configurations/` | Kiekvienos lentelės konfigūracija: indeksai, ryšiai, seed duomenys |
| `Data/SeedData.cs` | 2 organizacijos, 4 vartotojai (slaptažodžių hash'ai), sekamos įmonės |
| `Data/Repositories/` | `ArticleRepository`, `CompanyRepository`, `OrganizationRepository`, `UserRepository` – visos užklausos filtruojamos pagal `organizationId` |
| `Data/Migrations/` | EF migracijos (`InitialCreate`, `AddCompetitors`, `AddOrganizations`) |
| `NewsApi/` | `NewsApiClient` (HTTP į NewsAPI), `NewsTextCleaner` (HTML valymas) |
| `Gemini/` | `GeminiClient` (HTTP į Gemini), `AnalysisResponseSchema` (responseSchema), `GeminiOptions` |
| `SampleData/` | `SampleNewsSource` – pavyzdinės naujienos vietoj NewsAPI |
| `Auth/IdentityPasswordHasher.cs` | PBKDF2 slaptažodžių maiša (ASP.NET Identity) |
| `DependencyInjection.cs` | `AddStockiInfrastructure` – visų Services klasių registracija DI konteineryje |

### Stocki.Api – HTTP sluoksnis ir frontas

| Aplankas / failas | Kas jame |
|---|---|
| `Program.cs` | Programos paleidimas: servisų registracija, middleware eilė, `/health` |
| `Controllers/` | `AuthController` (login/logout/me), `CompaniesController` (katalogas, sekimas), `ArticlesController` (įmonės naujienos, refresh, gauti/ištrinti pagal ID), `FeedController` (`/api/feed`), `OrganizationController` (nustatymai) |
| `Contracts/` | Ką API priima ir grąžina (DTO): `ArticleResponse`, `UserResponse`, `OrganizationSettings`, `NewsRefreshMessages` (lietuviški pranešimai) |
| `Extensions/` | `ClaimsPrincipalExtensions` (`GetOrganizationId`, `GetRole`), `AuthorizationRoles`, `ServiceCollectionExtensions` (Core servisai, cookie auth, Data Protection), `WebApplicationExtensions` (migracijos) |
| `wwwroot/` | HTML + JS: `api.js` (fetch), `layout.js` (antraštė, `isAdmin`), `articles.js` (bendra naujienos kortelė), `dashboard.js`, `company.js`, `login.js`, `dom.js` |

### Stocki.Tests

| Aplankas | Kas tikrinama |
|---|---|
| `Core/` | Pagrindinis modulis su fake'ais (be DB, be HTTP) |
| `Services/` | Saugyklos su tikra SQLite DB atmintyje, NewsAPI ir Gemini klientai su netikru HTTP |
| `Integration/` | Visa programa per HTTP (`WebApplicationFactory`): izoliacija, rolės, nustatymai, juosta, gedimai, būsenos nelaikymas |
| `Fakes/` | Netikri įgyvendinimai: `FakeNewsSource`, `FakeLanguageModelClient`, `FakeNewsAnalyzer`, `InMemory*Repository`, `FakeHttpMessageHandler` |

### Kiti

- `Stocki.Evaluation/` – konsolinė programa AI kokybei vertinti (tikras Gemini).
- `scripts/` – pasiekiamumo bandymas; `evaluation/` – AI vertinimo duomenys; `docs/` – dokumentacija.
- `Dockerfile`, `docker-compose.yml`, `docker-compose.faults.yml`, `.env.example`, `../render.yaml`.

---

## 2. Kas vyksta paspaudus „Atnaujinti naujienas“ (nuo JS iki DB ir atgal)

Pavyzdys: `vu-admin` atidarė Apple puslapį (`company.html?id=1`) ir paspaudė mygtuką.

### Naršyklėje

1. **`wwwroot/js/company.js` → `refreshNews()`**: įjungia „kraunama“ būseną (`setLoading(true)`), paslepia seną pranešimą.
2. **`wwwroot/js/api.js` → `apiRequest('companies/1/articles/refresh', { method: 'POST' })`**:
   `fetch('/api/companies/1/articles/refresh')`. Naršyklė automatiškai prideda slapuką `Stocki.Auth`
   (jame užšifruoti claims: vartotojo ID, vardas, **rolė**, **organizacijos ID**).
   Atkreipkite dėmesį: organizacijos ID **nesiunčiamas** – jo nėra nei URL, nei body.

### Serveryje: ASP.NET Core middleware (`Program.cs` eilės tvarka)

3. `UseExceptionHandler` – jei kas nors nulūžtų, grąžintų tvarkingą 500 ProblemDetails.
4. `UseHttpsRedirection` – tik jei `UseHttpsRedirection=true` (konteineryje išjungta).
5. `UseStaticFiles` – šiai užklausai nieko nedaro (ne failas).
6. **`UseAuthentication`** – cookie handler'is (`ServiceCollectionExtensions.AddCookieAuthentication`)
   iššifruoja slapuką Data Protection raktais ir sukuria `HttpContext.User` (ClaimsPrincipal).
   Jei slapuko nėra ar jis netinkamas – vartotojas anoniminis.
7. **`UseAuthorization`** – tikrina atributus ant veiksmo:
   - klasės `[Authorize]` (`ArticlesController`) – neprisijungęs → **401** (`OnRedirectToLogin` grąžina 401, ne nukreipimą);
   - metodo `[Authorize(Roles = AuthorizationRoles.Admin)]` – rolės claim ne „Admin“ → **403**.
8. `MapControllers` – routing'as pagal `[HttpPost("api/companies/{companyId:int}/articles/refresh")]`
   parenka `ArticlesController.Refresh(companyId: 1)`. DI sukuria kontrolerį ir įšvirkščia
   `ICompanyRepository`, `IArticleRepository`, `ArticleQueryService`, `NewsFeedService`.

### Kontroleris

9. **`ArticlesController.Refresh`**:
   - `User.GetOrganizationId()` (`Extensions/ClaimsPrincipalExtensions.cs`) – organizacijos ID iš claims (VU = 1).
   - `_companyRepository.GetFollowedAsync(1, 1)` → **`CompanyRepository.GetFollowedAsync`**:
     SQL `SELECT ... FROM OrganizationCompanies WHERE OrganizationId = 1 AND CompanyId = 1` + `Include(Company)`.
     Jei organizacija įmonės neseka → `null` → kontroleris grąžina **404** „Jūsų organizacija šios įmonės neseka.“
   - `_newsFeedService.RefreshAsync(followedCompany)`.

### Pagrindinis modulis: `Stocki.Core/News/NewsFeedService.RefreshAsync`

10. `WasRecentlyRefreshed` – jei `followedCompany.LastFetchedAt` (šios organizacijos!) naujesnis nei
    `RefreshCooldown` (15 min.) → `RecentlyRefreshed`, išoriniai API nekviečiami.
11. `articleRepository.GetLatestPublishedAtAsync(organizationId, companyId)` → naujausios jau turimos naujienos data
    (kad iš NewsAPI būtų prašoma tik naujesnių).
12. `newsSource.GetLatestAsync(company.SearchQuery, publishedAfter)`:
    - **`NewsApiClient.GetLatestAsync`**: `BuildRequestUri` (q, language, sortBy, from) → `SendAsync` (HTTP GET) →
      429 → `NewsSourceException(RateLimited)`; kita klaida / nepasiekiamas → `NewsSourceException(Unavailable)` →
      `ReadBodyAsync` (JSON) → `ToNewsItem` (atmeta „[Removed]“, be URL/antraštės) → `NewsTextCleaner.Clean`.
    - arba **`SampleNewsSource`**, jei `UseSampleData=true`.
    - `catch (NewsSourceException)` NewsFeedService viduje → grąžinama būsena `SourceUnavailable` / `SourceRateLimited`
      (ne išimtis!).
13. **`SelectCandidatesAsync`**: atmeta per trumpas (`item.TextLength < MinTextLength`), dublikatus tame pačiame
    atsakyme (`DistinctBy(Url)`), jau išsaugotas šios organizacijos naujienas
    (`articleRepository.GetExistingUrlsAsync(organizationId, companyId, urls)`), surikiuoja ir paima `MaxArticlesPerRefresh`.
14. **`AnalyzeAsync`** – kiekvienai kandidatei po vieną: `newsAnalyzer.AnalyzeAsync(item, company.Name)`:
    - **`NewsAnalyzer.AnalyzeWithDetailsAsync`**: `AnalysisPrompt.Build` → ciklas iki `MaxAttempts` (3):
      - **`GeminiClient.GenerateJsonAsync`** – POST `models/gemini-3-flash-preview:generateContent` su
        `responseSchema`, `temperature=0`, `thinkingLevel=minimal`; klaida → `LanguageModelException`;
      - **`AnalysisResponseParser.TryParse`** – ar JSON objektas su `summary`, `sentiment`, `importance` 1–10; ne → kitas bandymas;
      - **`SummaryNumberChecker.FindUnsupportedNumbers`** – ar santraukos skaičiai yra straipsnyje; ne → kitas bandymas;
      - tinka → `NewsAnalysis`. Po 3 nesėkmių → `null`.
    - `null` → `failedCount++`; kitaip `CreateArticle(organizationId, companyId, item, analysis, now)`.
15. `articleRepository.AddRangeAsync(newArticles)` → **`ArticleRepository.AddRangeAsync`** → `INSERT INTO Articles`
    (su `OrganizationId`). Unikalus indeksas `(OrganizationId, CompanyId, Url)` – paskutinė apsauga nuo dublikatų.
16. Jei `failedCount == 0`: `followedCompany.LastFetchedAt = now` → **`CompanyRepository.UpdateFollowedAsync`** →
    `UPDATE OrganizationCompanies SET LastFetchedAt = ... WHERE OrganizationId = 1 AND CompanyId = 1`.
    (Jei kažkas nepavyko, laikas neatnaujinamas – galima iš karto bandyti dar kartą.)
17. `DetermineStatus` → `NewsRefreshResult(Updated / NoNewArticles / AnalysisFailed, AddedCount, FailedCount)`.

### Atgal į kontrolerį ir naršyklę

18. `GetCompanyArticlesAsync(companyId)` → **`ArticleQueryService.GetCompanyArticlesAsync(1, 1)`** →
    `IOrganizationRepository.GetByIdAsync(1)` → `MinImportanceScore` → **`ArticleRepository.GetByCompanyAsync(1, 1, min)`** →
    `WHERE OrganizationId = 1 AND CompanyId = 1 AND ImportanceScore >= min ORDER BY PublishedAt DESC`.
19. `NewsRefreshMessages.For(result)` → lietuviškas pranešimas („Gauta naujų naujienų: 2.“ ir t. t.).
20. Grąžinamas `NewsRefreshResponse { status, message, articles }` → JSON (enum'ai tekstu dėl `JsonStringEnumConverter`).
21. `company.js` → `renderArticles(result.articles)` → **`articles.js` → `createArticleCard`** (kiekvienai) →
    `showMessage(pageMessage, result.message, MESSAGE_TYPES[status])` → `setLoading(false)`.

---

## 3. Kur tiksliai tikrinama organizacija, rolė ir taikomas MinImportanceScore

### Organizacija (klientų izoliacija)

| Vieta | Kas daroma |
|---|---|
| `AuthController.SignInAsync` | Prisijungiant į slapuką įrašomi claims `organization_id` ir `Role` (iš DB) |
| `Extensions/ClaimsPrincipalExtensions.GetOrganizationId()` | **Vienintelis** būdas kontroleriuose gauti organizaciją – iš claims, niekada iš URL/body |
| `ArticlesController`, `CompaniesController`, `FeedController`, `OrganizationController` | Kiekvienas veiksmas perduoda `User.GetOrganizationId()` saugyklai |
| `ArticleRepository.ForOrganization(organizationId)` | Kiekviena naujienų užklausa prasideda `WHERE OrganizationId = @org` |
| `CompanyRepository.ForOrganization(organizationId)` | Kiekviena sekimo užklausa – `WHERE OrganizationId = @org` |
| `ArticlesController.GetById` / `Delete` | Svetima naujiena nerandama → **404** (ne 403, kad neatskleistų, jog egzistuoja) |
| `ArticlesController.Refresh` | Įmonė nesekama šios organizacijos → 404 |

Įrodymai: `ApiIsolationTests`, `OrganizationIsolationRepositoryTests`.

### Rolė

| Vieta | Kas daroma |
|---|---|
| `Extensions/AuthorizationRoles.Admin` | Konstanta `"Admin"` (iš `nameof(UserRole.Admin)`) |
| `CompaniesController.Follow`, `Unfollow` | `[Authorize(Roles = AuthorizationRoles.Admin)]` |
| `ArticlesController.Refresh`, `Delete` | `[Authorize(Roles = AuthorizationRoles.Admin)]` |
| `OrganizationController.Update` | `[Authorize(Roles = AuthorizationRoles.Admin)]` |
| `ServiceCollectionExtensions.AddCookieAuthentication` → `OnRedirectToAccessDenied` | Grąžina **403** vietoj nukreipimo |
| `wwwroot/js/layout.js` → `isAdmin(user)` | Fronte tik **slepia** mygtukus (patogumas, ne apsauga) |

Įrodymai: `ApiRoleTests`, `OrganizationSettingsTests.UpdateSettings_DependsOnRole`.

### MinImportanceScore (kliento nustatymas)

| Vieta | Kas daroma |
|---|---|
| `Core/Models/Organization.MinImportanceScore` | Saugomas DB, numatytasis 1 |
| `OrganizationController.Update` + `Contracts/OrganizationSettings.cs` (`[Range(1, 10)]`) | Keitimas (tik Admin), netinkama reikšmė → 400 su lietuvišku pranešimu |
| **`Core/News/ArticleQueryService.GetMinImportanceScoreAsync`** | Paima organizacijos slenkstį |
| `ArticleQueryService.GetFeedAsync` / `GetCompanyArticlesAsync` | Perduoda slenkstį saugyklai |
| `ArticleRepository.GetByCompanyAsync` / `GetFeedAsync` | `WHERE ImportanceScore >= @min` – filtruojama SQL užklausoje (serveryje) |

Įrodymai: `ArticleQueryServiceTests`, `OrganizationSettingsTests.UpdateSettings_ThresholdChangedForA_AGetsFewerArticlesAndBUnchanged`,
`FeedTests.GetFeed_ThresholdChangedForA_AGetsFewerArticlesAndBUnchanged`.

---

## 4. Kodėl API neturi būsenos ir ką daro Data Protection raktai

**Būsenos nelaikymas** reiškia: serverio procesas tarp užklausų **neprisimena nieko apie naudotoją** savo atmintyje.
Kiekviena užklausa atsineša viską, ko reikia:

- **Kas aš esu** – slapuke `Stocki.Auth` (claims: ID, vardas, rolė, organizacija). Ne sesijoje serverio atmintyje.
- **Duomenys** – SQLite DB (naujienos, sekamos įmonės, `LastFetchedAt` cooldown'ui, organizacijos nustatymas).

Patikrinta, kad nėra statinių kešų su naudotojo duomenimis: statiniai laukai yra tik nekintami katalogai
(`SampleArticles.All`, `SeedData`, `CompanyConfiguration.Companies`, `AnalysisResponseSchema.Instance`).
Servisai registruoti kaip `Scoped` (nauji kiekvienai užklausai) arba yra be būsenos (`IdentityPasswordHasher`).

**Data Protection raktai.** Slapukas užšifruojamas ir pasirašomas ASP.NET Data Protection raktu.
Jei raktas laikomas tik atmintyje, po perkrovimo sukuriamas naujas raktas ir **visi seni slapukai tampa negaliojantys**
(visi vartotojai atjungiami), o du serverio procesai negalėtų iššifruoti vienas kito slapukų.
Todėl `ServiceCollectionExtensions.AddStockiDataProtection`:
- `SetApplicationName("Stocki")` – visi procesai laiko save ta pačia programa;
- `PersistKeysToFileSystem(DataProtection:KeysPath)` – raktai saugomi faile `/app/data/keys` (docker volume).

Pavyzdys gynimui – `GET /api/feed`: naršyklė siunčia slapuką → bet kuris procesas su tais pačiais raktais jį iššifruoja →
gauna `organization_id=1` → skaito DB (`Organizations` slenkstis + `Articles`) → atsakymas. Ankstesnės užklausos
duomenų atmintyje nereikia, todėl užklausą galėtų aptarnauti ir kitas procesas.
Įrodymas: `StatelessApiTests` (slapukas iš vienos `WebApplicationFactory` veikia naujoje; su kitais raktais – 401).

---

## 5. Dockerfile ir docker-compose.yml eilutė po eilutės

### Dockerfile

| Eilutė | Paaiškinimas |
|---|---|
| `FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build` | 1 etapas: atvaizdas su pilnu .NET SDK (kompiliatorius). Pavadintas `build` |
| `WORKDIR /src` | Darbinis katalogas konteineryje |
| `COPY Stocki.Core/Stocki.Core.csproj Stocki.Core/` (×3) | Kopijuojami tik projektų failai |
| `RUN dotnet restore Stocki.Api/Stocki.Api.csproj` | Atsisiunčiami NuGet paketai. Atskiras sluoksnis – jei keitėsi tik kodas, Docker jį ima iš talpyklos |
| `COPY Stocki.Core/ Stocki.Core/` (×3) | Kopijuojamas visas kodas (`.dockerignore` neleidžia `bin/`, `obj/`, `.env`, testų) |
| `RUN dotnet publish ... -c Release -o /app/publish --no-restore` | Sukompiliuojama paleidžiama versija į `/app/publish` |
| `FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime` | 2 etapas: mažas atvaizdas tik su ASP.NET runtime (be SDK) – mažesnis ir saugesnis |
| `RUN apt-get ... install curl` | `curl` reikalingas healthcheck'ui |
| `WORKDIR /app` | Programos katalogas |
| `RUN mkdir -p /app/data/keys && chown -R app:app /app/data` | Katalogas DB ir raktams, priklauso ne-root vartotojui `app` |
| `COPY --from=build /app/publish .` | Iš 1 etapo paimami tik sukompiliuoti failai |
| `ENV ASPNETCORE_HTTP_PORTS=8080 ...` | Numatytosios reikšmės: prievadas, DB kelias, raktų kelias, HTTPS išjungtas. Perrašomos `.env` |
| `USER app` | Programa vykdoma ne root teisėmis |
| `EXPOSE 8080` | Dokumentuoja, kad klausomasi 8080 prievado |
| `ENTRYPOINT ["dotnet", "Stocki.Api.dll"]` | Paleidimo komanda; šis procesas konteineryje yra PID 1 |

### docker-compose.yml

| Eilutė | Paaiškinimas |
|---|---|
| `services: stocki:` | Viena paslauga vardu `stocki` (`docker compose exec stocki ...`) |
| `build: .` | Atvaizdas kuriamas iš šio katalogo `Dockerfile` |
| `image: stocki:latest` | Sukurto atvaizdo pavadinimas |
| `ports: - "8080:8080"` | Kompiuterio 8080 → konteinerio 8080 (http://localhost:8080) |
| `env_file: - .env` | Visi `.env` kintamieji perduodami konteineriui (API raktai ir kt.) |
| `environment: ASPNETCORE_ENVIRONMENT: Production` | Gamybinis režimas (be OpenAPI, be User Secrets) |
| `volumes: - stocki-data:/app/data` | Pavadintas volume DB ir raktams – išlieka perkūrus konteinerį |
| `restart: unless-stopped` | Nulūžus procesui Docker jį paleidžia iš naujo (išskyrus rankinį sustabdymą) |
| `healthcheck: test: curl -fsS http://localhost:8080/health` | Kas 10 s tikrina sveikatą; 3 nesėkmės → „unhealthy“ |
| `start_period: 20s` | Paleidimo metu (migracijos) nesėkmės neskaičiuojamos |
| `volumes: stocki-data:` | Volume deklaracija |

`docker-compose.faults.yml` – papildomas failas, kuris perrašo `NewsApi__BaseUrl` ir `Gemini__BaseUrl` į
neegzistuojantį `.invalid` domeną (išorinių API gedimas).

---

## 6. Kuris kodas įgyvendina kurią I dalies taisyklę

| I dalies taisyklė | Kodas | Testai |
|---|---|---|
| Dublikatai pagal URL neanalizuojami | `NewsFeedService.SelectCandidatesAsync` (`DistinctBy(Url)` + `GetExistingUrlsAsync`), unikalus indeksas `ArticleConfiguration` `(OrganizationId, CompanyId, Url)` | `NewsFeedServiceTests.RefreshAsync_ArticleWithAlreadySavedUrl_IsNotAnalyzedAgain`, `RefreshAsync_SameUrlTwiceInResponse_IsAnalyzedOnce`, `RefreshAsync_SameUrlSavedByOtherOrganization_IsAnalyzedForThisOrganization`, `OrganizationIsolationRepositoryTests.GetExistingUrlsAsync_UrlSavedByOtherOrganization_IsNotReported` |
| Per trumpas tekstas praleidžiamas | `NewsItem.TextLength`, `NewsFeedOptions.MinTextLength` (100), `SelectCandidatesAsync` | `RefreshAsync_OnlyShortArticle_SkipsAnalysisAndReportsNoNews`, `RefreshAsync_ShortAndValidArticles_AnalyzesOnlyValidOne` |
| 3 bandymai gauti AI atsakymą | `NewsAnalyzer.AnalyzeWithDetailsAsync`, `AnalysisOptions.MaxAttempts` | `NewsAnalyzerTests.AnalyzeAsync_AlwaysInvalidResponse_ReturnsNullAfterThreeAttempts`, `..._InvalidThenValidResponse_...`, `..._ServiceErrorThenValidResponse_...`, `ApiFaultToleranceTests.Refresh_AiReturnsInvalidJsonThreeTimes_ReturnsAnalysisFailedMessage` |
| Privalomi JSON laukai (summary, sentiment, importance) | `AnalysisResponseParser.TryParse`; pirmoji apsauga – `AnalysisResponseSchema` (Gemini responseSchema) | `AnalysisResponseParserTests.TryParse_InvalidResponse_IsRejected` (14 atvejų), `GeminiClientTests.GenerateJsonAsync_SendsResponseSchemaAndTemperature` |
| Klaidų pranešimai vartotojui | `NewsApiClient` → `NewsSourceException`; `NewsFeedService` → būsenos; `Contracts/NewsRefreshMessages.For` | `NewsFeedServiceTests.RefreshAsync_SourceUnavailable_ReturnsStatusWithoutThrowing`, `RefreshAsync_SourceRateLimited_...`, `NewsApiClientTests.*`, `ApiFaultToleranceTests.Refresh_NewsApiUnavailable_ReturnsMessageAndSavedArticles` |
| (III etapas) Santrauka be išgalvotų skaičių | `SummaryNumberChecker` + `NewsAnalyzer` | `SummaryNumberCheckerTests.*`, `NewsAnalyzerTests.AnalyzeAsync_SummaryWithInventedNumber...` |

Pranešimai (`NewsRefreshMessages.For`):
- `SourceUnavailable` → „Šiuo metu nepavyko gauti naujienų. Bandykite vėliau.“
- `SourceRateLimited` → „Pasiektas naujienų užklausų limitas. Bandykite vėliau.“
- `AnalysisFailed` → „Šiuo metu nepavyko automatiškai apdoroti aktualios naujienos.“
- `NoNewArticles` → „Šiuo metu nėra aktualių naujienų.“
- `RecentlyRefreshed` → „Naujienos buvo atnaujintos neseniai. Bandykite po kelių minučių.“

---

## 7. OOP / SOLID principai ir šablonai su pavyzdžiais

| Principas / šablonas | Kur | Kokią problemą sprendžia |
|---|---|---|
| **Dependency Inversion (D)** | `NewsFeedService` priklauso nuo `INewsSource`, `INewsAnalyzer`, `IArticleRepository`, `ICompanyRepository` (Core sąsajos), o ne nuo `NewsApiClient` ar EF Core | Pagrindinę logiką galima testuoti su `FakeNewsSource`, `InMemoryArticleRepository` – be interneto, raktų ir DB. Tas pats `NewsFeedService` veikia ir su `SampleNewsSource` (atsarginis režimas) – pakeičiama viena DI eilutė `DependencyInjection.AddNewsApi` |
| **Dependency Inversion** | `NewsAnalyzer` → `ILanguageModelClient` | Gemini galima pakeisti kitu modeliu (pvz. Claude) parašius naują klasę; testuose – `FakeLanguageModelClient` grąžina blogą JSON |
| **Single Responsibility (S)** | `NewsAnalyzer` (bandymai), `AnalysisResponseParser` (JSON), `SummaryNumberChecker` (skaičiai), `AnalysisPrompt` (tekstas), `GeminiClient` (HTTP) | Kiekvieną taisyklę galima keisti ir testuoti atskirai. Pvz. haliucinacijų filtras pridėtas nekeičiant parserio |
| **Single Responsibility** | `NewsFeedService` (rašymas) vs `ArticleQueryService` (skaitymas + slenkstis) | Kliento nustatymas pridėtas nekeičiant atnaujinimo logikos |
| **Open/Closed (O)** | `INewsAnalyzer` sąsaja nepakeista pridedant `AnalyzeWithDetailsAsync` – `NewsFeedService` ir `FakeNewsAnalyzer` liko nepakitę | Nauja galimybė be esamo kodo laužymo |
| **Interface Segregation (I)** | Atskiros mažos sąsajos (`IOrganizationRepository`, `IUserRepository`, ...) | Klasė gauna tik tai, ko jai reikia (`AuthService` mato tik `IUserRepository`) |
| **Repository šablonas** | `Data/Repositories/*` | DB užklausos vienoje vietoje; organizacijos filtras (`ForOrganization`) negali būti pamirštas kontroleryje |
| **Options šablonas** | `NewsFeedOptions`, `AnalysisOptions`, `GeminiOptions` + `IOptions<T>` | Taisyklių reikšmės (cooldown, min. ilgis, bandymai) keičiamos konfigūracija / aplinkos kintamaisiais be kodo keitimo |
| **Strategy (per DI)** | `INewsSource`: `NewsApiClient` arba `SampleNewsSource` | Elgsena parenkama konfigūracija `UseSampleData` |
| **DTO** | `Contracts/*Response` | API neatskleidžia DB modelių (pvz. `PasswordHash`) |
| **Result objektas vietoj išimčių** | `NewsRefreshResult` su `NewsRefreshStatus` | Numatomos klaidos (NewsAPI neveikia) – ne išimtys, o būsenos su pranešimu |
| **Paprastesnis sprendimas (pagrįstas)** | Rolės per `[Authorize(Roles = ...)]`, ne savo leidimų sistema | Tik 2 rolės – standartinis ASP.NET mechanizmas paprasčiausias ir patikimas |

---

## 8. Kur keisčiau kodą, jei paprašytų dėstytojas

### (a) Leisti Viewer'iui atnaujinti naujienas

1. `Stocki.Api/Controllers/ArticlesController.cs` – nuo `Refresh` metodo **pašalinti** `[Authorize(Roles = AuthorizationRoles.Admin)]`
   (klasės `[Authorize]` lieka – neprisijungęs vis tiek gaus 401).
2. `wwwroot/js/company.js` → `renderCompany`: `refreshButton.hidden = !company.isFollowed;` (be `isAdmin`).
3. Testas: `Stocki.Tests/Integration/ApiRoleTests.cs` → `RefreshNews_DependsOnRole`:
   `[InlineData(SeedData.VuViewer, HttpStatusCode.OK)]`. Paleisti `dotnet test --filter RefreshNews`.

### (b) Pakeisti minimalų teksto ilgį

1. Be kodo: `appsettings.json` → `"NewsFeed": { "MinTextLength": 200 }` arba `.env` → `NewsFeed__MinTextLength=200`.
2. Numatytoji reikšmė kode: `Stocki.Core/News/NewsFeedOptions.cs` → `MinTextLength { get; set; } = 100;`.
3. Testas: `NewsFeedServiceTests` – esami testai naudoja `_options.MinTextLength`, todėl vis tiek praeis.
   Naujas testas: `_options.MinTextLength = 200;` + naujiena su 150 simbolių → `NoNewArticles`, `AnalyzedUrls` tuščias.

### (c) Pridėti naują organizacijos nustatymą (pvz. „kiek naujienų rodyti juostoje“)

1. `Core/Models/Organization.cs` – nauja savybė `public int FeedSize { get; set; } = 50;`.
2. Migracija: `dotnet ef migrations add AddFeedSize --project Stocki.Services --startup-project Stocki.Api --output-dir Data/Migrations`
   (seed reikšmė – `SeedData.Organizations`).
3. `Core/Interfaces/IOrganizationRepository.cs` + `Services/Data/Repositories/OrganizationRepository.cs` – atnaujinimo metodas
   (arba bendras `UpdateSettingsAsync`).
4. `Api/Contracts/OrganizationSettings.cs` – laukas su `[Range(5, 100, ErrorMessage = "...")]` abiejuose įrašuose.
5. `Api/Controllers/OrganizationController.cs` – grąžinti ir išsaugoti naują lauką.
6. `Core/News/ArticleQueryService.GetFeedAsync` – vietoj konstantos `FeedSize` naudoti `organization.FeedSize`.
7. `wwwroot/dashboard.html` + `js/dashboard.js` – dar vienas laukas formoje.
8. Testai: `ArticleQueryServiceTests` (A FeedSize=1 → 1 naujiena, B – visos), `OrganizationSettingsTests` (400 ir 403).

### (d) Pakeisti bandymų skaičių

1. Be kodo: `appsettings.json` → `"Analysis": { "MaxAttempts": 5 }` arba `.env` → `Analysis__MaxAttempts=5`.
2. Numatytoji reikšmė: `Stocki.Core/Analysis/AnalysisOptions.cs`.
3. Testas: `NewsAnalyzerTests.CreateAnalyzer` naudoja `MaxAttempts = 3`; naujas testas su `MaxAttempts = 5` ir visada blogu
   atsakymu → `Assert.Equal(5, client.CallCount)`.

---

## 9. 20 tikėtinų gynimo klausimų

1. **Kaip serveris žino, kuriai organizacijai priklausau?** – Prisijungiant `AuthController.SignInAsync` įrašo
   `organization_id` claim į užšifruotą slapuką. Kontroleriai jį skaito per `User.GetOrganizationId()`. Iš URL ar body – niekada.
2. **Kas bus, jei pakeisiu ID užklausoje į kitos organizacijos naujienos ID?** – Saugykla ieško
   `WHERE Id = @id AND OrganizationId = @mano_org` → nerandama → 404 (`ApiIsolationTests.GetArticleById_OtherOrganizationArticle_Returns404`).
3. **Kodėl 404, o ne 403?** – 403 pasakytų „toks įrašas yra, bet ne tavo“ – tai informacijos nutekėjimas. 404 nieko neatskleidžia.
4. **Ar galiu suklastoti slapuką ir įsirašyti kitą organizaciją?** – Ne: slapukas užšifruotas ir pasirašytas Data Protection raktu,
   kurį turi tik serveris. Pakeistas slapukas neiššifruojamas → 401.
5. **Kur tikrinama rolė?** – `[Authorize(Roles = AuthorizationRoles.Admin)]` ant veiksmų; ASP.NET autorizacijos middleware lygina
   su `Role` claim. Viewer → 403. Frontas mygtukus tik slepia.
6. **Kas pasikeitus nustatymui keičia tik vienos organizacijos elgesį?** – Slenkstis saugomas `Organizations` eilutėje, o
   `ArticleQueryService` jį paima pagal prisijungusio vartotojo organizaciją.
7. **Kodėl filtruojama serveryje, ne JS?** – Kitaip Viewer per API vis tiek gautų visas naujienas; dabar `WHERE ImportanceScore >= @min` SQL užklausoje.
8. **Ką reiškia „API be būsenos“?** – Žr. 4 skyrių: tapatybė slapuke, duomenys DB; procesas tarp užklausų nieko neprisimena.
9. **Kas nutinka perkrovus konteinerį?** – DB ir raktai volume'e išlieka; Docker `restart: unless-stopped` paleidžia procesą;
   vartotojai lieka prisijungę.
10. **Kodėl `kill 1`, o ne `docker stop`?** – `docker stop/kill` Docker laiko rankiniu sustabdymu ir restart politikos neaktyvuoja.
    `kill 1` konteinerio viduje imituoja tikrą proceso nulūžimą.
11. **Kaip konteineris gauna API raktus?** – `.env` → `env_file` → aplinkos kintamieji `Gemini__ApiKey` → ASP.NET konfigūracija `Gemini:ApiKey`
    → `GeminiOptions` per `IOptions`. Raktų kode nėra, `.env` – `.gitignore`.
12. **Kas bus, jei NewsAPI neveikia?** – `NewsApiClient` meta `NewsSourceException`, `NewsFeedService` ją pagauna ir grąžina
    `SourceUnavailable` → „Šiuo metu nepavyko gauti naujienų. Bandykite vėliau.“; išsaugotos naujienos rodomos.
13. **Kas bus, jei AI grąžins blogą JSON?** – `AnalysisResponseParser` atmeta, `NewsAnalyzer` bando dar 2 kartus; nepavykus –
    naujiena neišsaugoma, pranešimas „Šiuo metu nepavyko automatiškai apdoroti aktualios naujienos.“
14. **Kaip aptinkamos haliucinacijos?** – `SummaryNumberChecker`: kiekvienas santraukos skaičius turi būti straipsnio tekste (lyginamos reikšmės,
    todėl 3,5 = 3.5). Ne – atsakymas atmetamas ir bandoma iš naujo. Ribojimas: netikrina faktų be skaičių.
15. **Kam `responseSchema`, jei yra parseris?** – Schema verčia Gemini grąžinti teisingą struktūrą (mažiau pakartojimų), o parseris –
    antra apsauga, nes modeliu aklai pasitikėti negalima.
16. **Kodėl dublikatai tikrinami organizacijos ribose?** – Kiekviena organizacija turi savo naujienų rinkinį (savo AI analizę, gali ištrinti);
    jei A jau turi naujieną, B vis tiek turi ją gauti.
17. **Kodėl `LastFetchedAt` perkeltas į `OrganizationCompanies`?** – Kad A atnaujinimas neblokuotų B (cooldown per organizaciją).
18. **Kaip testuojate be interneto?** – Sąsajos (`INewsSource`, `ILanguageModelClient`) pakeičiamos fake'ais; integraciniuose testuose
    `StockiApiFactory.ConfigureTestServices` užregistruoja fake'us vietoj tikrų klientų.
19. **Kodėl SQLite?** – Paprasta, vienas failas, tinka vienai instancijai; I etape planuota. Keliems serveriams – PostgreSQL
    (keistųsi tik `UseSqlite` eilutė ir migracijos).
20. **Kaip paleidžiama sistema?** – `docker compose up --build` iš `Prototipas` po `.env` užpildymo; programa http://localhost:8080.

Papildomi: *Kodėl registracija išjungta?* – vartotojas negali pats pasirinkti organizacijos, kitaip matytų svetimus duomenis.
*Kodėl slaptažodžiai saugūs?* – PBKDF2 su druska (`IdentityPasswordHasher`), seed'e saugomi tik hash'ai.

---

## 10. Neįprastos C# konstrukcijos projekte

| Konstrukcija | Pavyzdys | Paaiškinimas |
|---|---|---|
| `record` | `public sealed record NewsItem(string Title, ...)` | Nekintama duomenų klasė: konstruktorius ir savybės sugeneruojamos automatiškai, lyginama pagal reikšmes (`Assert.Equal(new NewsAnalysis(...), analysis)` veikia) |
| Primary constructor (klasėje) | `public sealed class NewsFeedService(INewsSource newsSource, ...)` | Senesnėse klasėse: konstruktoriaus parametrai rašomi prie klasės pavadinimo ir pasiekiami visoje klasėje. Naujame kode naudojami įprasti konstruktoriai su `private readonly` laukais (pvz. `ArticleQueryService`) – abu variantai daro tą patį |
| `IOptions<T>` | `IOptions<NewsFeedOptions> options` → `options.Value.MinTextLength` | Konfigūracijos skyrius (`"NewsFeed"`) susiejamas su klase; reikšmės iš `appsettings.json` arba aplinkos kintamųjų. `ValidateDataAnnotations` + `ValidateOnStart` – programa nepasileidžia su bloga konfigūracija |
| `TimeProvider` | `timeProvider.GetUtcNow()` | Abstrakcija dabartiniam laikui. Programoje – `TimeProvider.System`, testuose – `FakeTimeProvider(Now)`, todėl cooldown testai deterministiniai |
| DI (Dependency Injection) | `services.AddScoped<IArticleRepository, ArticleRepository>()` | Konteineris pats sukuria objektus ir perduoda priklausomybes. `Scoped` – naujas objektas kiekvienai HTTP užklausai, `Singleton` – vienas visai programai, `Transient` – kaskart naujas |
| Extension metodai | `public static int GetOrganizationId(this ClaimsPrincipal principal)` | `this` prie pirmo parametro leidžia rašyti `User.GetOrganizationId()`, lyg metodas būtų `ClaimsPrincipal` klasėje. Taip pat `services.AddStockiInfrastructure(...)` |
| `async` / `await` | `await _articleRepository.GetByIdAsync(...)` | Laukiant DB ar HTTP atsakymo gija nebūna blokuojama – serveris tuo metu aptarnauja kitas užklausas. `Task<T>` – būsimas rezultatas |
| `CancellationToken` | paskutinis daugelio metodų parametras | Jei naršyklė nutraukia užklausą, DB/HTTP operacijos nutraukiamos |
| `[Authorize]` | `[Authorize(Roles = AuthorizationRoles.Admin)]` | Atributas, kurį ASP.NET patikrina prieš kviečiant metodą: neprisijungęs → 401, ne ta rolė → 403 |
| `[ApiController]` + DataAnnotations | `[Range(1, 10, ErrorMessage = "...")]` | Netinkamas užklausos body automatiškai grąžina 400 su klaidų sąrašu, metodas net nekviečiamas |
| `[NotNullWhen(true)] out` | `TryParse(string? json, [NotNullWhen(true)] out NewsAnalysis? analysis)` | Kompiliatoriui pasako: jei metodas grąžino `true`, `analysis` tikrai ne null |
| `[GeneratedRegex]` + `partial` | `private static partial Regex NumberRegex();` | Reguliarioji išraiška sukompiliuojama kompiliavimo metu – greičiau ir klaidos matomos iš karto |
| Raw string literal | `"""{"summary": "..."}"""` ir `$$"""...{{companyName}}..."""` | Tekstas be kabučių kaitos; `$$` – interpoliacija su `{{ }}`, kad JSON `{}` liktų tekstu |
| Collection expressions | `Claim[] claims = [ new(...), new(...) ];`, `List<Article> Articles { get; set; } = [];` | Trumpas kolekcijų užrašymas |
| `switch` išraiška | `result.Status switch { NewsRefreshStatus.Updated => "...", ... }` | Kompaktiškas pasirinkimas pagal reikšmę (`NewsRefreshMessages.For`) |
| Pattern matching | `followedCompany.LastFetchedAt is { } lastFetchedAt` | „Jei ne null – priskirti kintamajam“ |
| `sealed` | `public sealed class ...` | Klasės negalima paveldėti – aiškiau ir šiek tiek greičiau |
| `public partial class Program;` | `Program.cs` gale | Leidžia testams kreiptis į `Program` tipą (`WebApplicationFactory<Program>`) |
