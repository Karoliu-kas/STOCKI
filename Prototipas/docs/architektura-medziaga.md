# Medžiaga architektūros dokumentui

Šis failas – juodraštinė medžiaga III etapo architektūros dokumento šablonui pildyti
(„Sistemos sandara“, „Kas pasikeitė nuo I etapo“, „SaaS veikimas“, „AI panaudojimas“).
Visos nuorodos – į kelius nuo `Prototipas/`.

## 1. Naudotojo veiksmas (scenarijus)

**Admin paspaudžia „Atnaujinti naujienas“ įmonei Apple.** Įvestis: prisijungęs `vu-admin` (organizacija
„Investavimo klubas VU“), įmonės ID 1. Rezultatas: naujos naujienos su AI santrauka, tonu ir svarbos balu
išsaugomos **tik šiai organizacijai** ir parodomos sąraše, **atfiltravus pagal organizacijos nustatymą**
`MinImportanceScore`; naudotojui parodomas lietuviškas būsenos pranešimas.

Šiame veiksme pagrindinis modulis (`NewsFeedService` + `NewsAnalyzer`) veikia kartu su III etapo sprendimais:
organizacijos kontekstu (claims → `OrganizationCompany`), rolės patikra (`[Authorize(Roles = Admin)]`) ir
kliento nustatymu (`ArticleQueryService`).

## 2. Galutinė sistemos schema

```mermaid
flowchart LR
    U[Naudotojas<br/>naršyklė] -->|1. POST /api/companies/1/articles/refresh<br/>+ slapukas Stocki.Auth| MW

    subgraph Docker["Docker konteineris (stocki) – būsenos nelaiko"]
        subgraph API["Stocki.Api"]
            MW[Autentifikacija ir autorizacija<br/>cookie → claims: org=1, role=Admin<br/>Viewer → 403]
            C[ArticlesController.Refresh<br/>organizationId = User.GetOrganizationId()]
            Q[ArticleQueryService<br/>MinImportanceScore]
        end
        subgraph CORE["Stocki.Core – pagrindinis modulis"]
            F[NewsFeedService<br/>cooldown, min. ilgis,<br/>dublikatai pagal URL]
            A[NewsAnalyzer<br/>≤ 3 bandymai, JSON tikrinimas,<br/>haliucinacijų filtras]
        end
        subgraph SVC["Stocki.Services"]
            R[(Repozitorijos<br/>WHERE OrganizationId = 1)]
            N[NewsApiClient /<br/>SampleNewsSource]
            G[GeminiClient<br/>responseSchema, temperature 0]
        end
    end

    MW -->|2. claims| C
    C -->|3. GetFollowedAsync org, įmonė| R
    C -->|4. RefreshAsync OrganizationCompany| F
    F -->|5. paieškos užklausa| N
    N -->|HTTPS| NEWS[(NewsAPI)]
    F -->|6. NewsItem| A
    A -->|7. prompt| G
    G -->|HTTPS| GEM[(Gemini API)]
    F -->|8. Articles su OrganizationId,<br/>LastFetchedAt| R
    C -->|9. naujienos| Q
    Q -->|10. ImportanceScore ≥ slenkstis| R
    R --- DB[(SQLite<br/>volume /app/data)]
    KEYS[(Data Protection raktai<br/>volume /app/data/keys)] --- MW
    C -->|11. JSON: status, message, articles| U
```

Paprastesnė versija (šablono eskizui):

```
Naudotojas → Sąsaja (company.js) → API (ArticlesController: claims, rolė) → Pagrindinis modulis (NewsFeedService
→ NewsAnalyzer → Gemini; NewsAPI) → Duomenų saugykla (SQLite: Articles su OrganizationId) → ArticleQueryService
(MinImportanceScore) → API → Sąsaja
```

## 3. Komponentų lentelė

| Komponentas | Atsakomybė šiame scenarijuje | Vieta kode |
|---|---|---|
| Sąsaja | Mygtukas rodomas tik Admin (patogumas); siunčia POST, atvaizduoja korteles ir pranešimą | `Stocki.Api/wwwroot/js/company.js` (`refreshNews`, `renderArticles`), `js/articles.js` (`createArticleCard`), `js/api.js` |
| Autentifikacija | Iššifruoja slapuką Data Protection raktais, sukuria claims (ID, rolė, organizacija) | `Stocki.Api/Extensions/ServiceCollectionExtensions.cs` (`AddCookieAuthentication`, `AddStockiDataProtection`), `AuthController.SignInAsync` |
| Autorizacija (rolė) | Viewer → 403, neprisijungęs → 401 | `[Authorize(Roles = AuthorizationRoles.Admin)]` ant `ArticlesController.Refresh` |
| API kontroleris | Ima organizaciją iš claims, patikrina, ar organizacija seka įmonę (kitaip 404), kviečia modulį, sudaro atsakymą | `Stocki.Api/Controllers/ArticlesController.cs` → `Refresh` |
| Pagrindinis modulis | Cooldown (per organizaciją), min. ilgis, dublikatai pagal URL (per organizaciją), analizė, išsaugojimas | `Stocki.Core/News/NewsFeedService.cs` → `RefreshAsync`, `SelectCandidatesAsync`, `AnalyzeAsync` |
| AI analizė | Prompt, iki 3 bandymų, JSON laukų tikrinimas, haliucinacijų filtras | `Stocki.Core/Analysis/NewsAnalyzer.cs`, `AnalysisResponseParser.cs`, `SummaryNumberChecker.cs` |
| Naujienų šaltinis | HTTP į NewsAPI, klaidos → `NewsSourceException` | `Stocki.Services/NewsApi/NewsApiClient.cs` (arba `SampleData/SampleNewsSource.cs`) |
| AI klientas | HTTP į Gemini su `responseSchema`, `temperature` | `Stocki.Services/Gemini/GeminiClient.cs`, `AnalysisResponseSchema.cs` |
| Kliento nustatymas | Taiko organizacijos `MinImportanceScore` grąžinamoms naujienoms | `Stocki.Core/News/ArticleQueryService.cs` |
| Saugykla | Visos užklausos filtruojamos `OrganizationId` | `Stocki.Services/Data/Repositories/ArticleRepository.cs` (`ForOrganization`), `CompanyRepository.cs` |
| Duomenų bazė | `Organizations`, `Users`, `Companies`, `OrganizationCompanies` (sekimas + `LastFetchedAt`), `Articles` (+ `OrganizationId`) | `Stocki.Services/Data/AppDbContext.cs`, `Configurations/*`, `Migrations/*AddOrganizations*` |
| Pranešimai | Būsena → lietuviškas tekstas | `Stocki.Api/Contracts/NewsRefreshMessages.cs` |
| Konteineris | Konfigūracija iš aplinkos, volume, restart, healthcheck | `Dockerfile`, `docker-compose.yml`, `.env.example` |

## 4. Duomenų kelias: „Admin paspaudžia Atnaujinti naujienas Apple“

| Nr. | Kas perduodama | Iš → į | Kur taikoma taisyklė |
|---|---|---|---|
| 1 | `POST /api/companies/1/articles/refresh`, slapukas | naršyklė → API | – |
| 2 | Claims: `organization_id=1`, `Role=Admin` | slapukas → `HttpContext.User` | **Rolė**: ne Admin → 403 |
| 3 | `(organizationId=1, companyId=1)` | `ArticlesController` → `CompanyRepository.GetFollowedAsync` | **Izoliacija**: nesekama → 404 |
| 4 | `OrganizationCompany { OrganizationId=1, Company=Apple, LastFetchedAt }` | kontroleris → `NewsFeedService.RefreshAsync` | **Cooldown** per organizaciją |
| 5 | `SearchQuery`, `publishedAfter` | `NewsFeedService` → `INewsSource` → NewsAPI | NewsAPI klaida → būsena, ne išimtis |
| 6 | `NewsItem[]` | NewsAPI → `NewsFeedService` | **Min. ilgis**, **dublikatai pagal URL** (organizacijos ribose) |
| 7 | Prompt su straipsniu | `NewsAnalyzer` → `GeminiClient` → Gemini | `responseSchema`, `temperature=0` |
| 8 | JSON `{summary, sentiment, importance}` | Gemini → `NewsAnalyzer` | **Privalomi laukai**, **skaičiai iš straipsnio**, ≤ 3 bandymai |
| 9 | `Article { OrganizationId=1, ... }`, `LastFetchedAt` | `NewsFeedService` → `ArticleRepository` / `CompanyRepository` → SQLite | Unikalus indeksas `(OrganizationId, CompanyId, Url)` |
| 10 | `NewsRefreshResult(Status, AddedCount, FailedCount)` | modulis → kontroleris | – |
| 11 | `(organizationId=1, companyId=1)` | kontroleris → `ArticleQueryService` → `ArticleRepository.GetByCompanyAsync` | **Kliento nustatymas**: `ImportanceScore >= MinImportanceScore` |
| 12 | `{ status, message, articles[] }` | API → naršyklė | `NewsRefreshMessages.For` |

## 5. Palyginimas su I etapo planu

| I etapo planas | Galutinis sprendimas | Priežastis ir pasekmė |
|---|---|---|
| Naudotojas pats pasirenka įmones | Sekamos įmonės priklauso **organizacijai** (`OrganizationCompanies`), keičia tik Admin | III etapas reikalauja kelių klientų ir rolių. Pasekmė: visi organizacijos nariai mato tą patį, izoliacija tikrinama saugykloje |
| Naujienos susietos su įmone | Naujiena turi ir `OrganizationId`; dublikatai ir cooldown – organizacijos ribose | Kiekvienas klientas turi savo duomenis (gali ištrinti, turi savo slenkstį). Kaina: ta pati naujiena dviem organizacijoms analizuojama du kartus |
| Frontend → Backend → DB (3 dalys) | Sluoksniai `Core` / `Services` / `Api` + Docker konteineris | Pagrindinė logika atskirta nuo infrastruktūros (testuojama su fake'ais); konteineris – III etapo paleidimo reikalavimas |
| Registracija (numanoma) | Vieša registracija išjungta, vartotojai sukuriami su organizacija | Naujas vartotojas negali pats pasirinkti organizacijos – kitaip pažeistų izoliaciją |
| AI: griežtas prompt + JSON tikrinimas + 3 bandymai | Įgyvendinta + Gemini `responseSchema`, `temperature=0`, haliucinacijų (skaičių) filtras, `thinkingLevel=minimal` | I etapo kokybės kriterijus „santrauka be haliucinacijų“ paverstas tikrinama taisykle; matuojant paaiškėjo, kad Gemini 3 numatytasis mąstymas kartais viršija 30 s → nustatytas minimalus |
| Kokybės atributas: patikimumas; sėkmė – „gaunama analizė arba aiškus pranešimas“ | Tas pats atributas, bet **išmatuojamas pasiekiamumo tikslas**: ≥ 99 % sėkmingų atsakymų, atsistatymas < 15 s, išoriniams API neveikiant 100 % | Kokybinis kriterijus netikrinamas pakartojamu bandymu; pridėti `restart`, `/health`, volume, būsenos nelaikymas, bandymo skriptai |
| Try-catch ir atsarginiai duomenys | `NewsSourceException`/`LanguageModelException` → būsenos; `SampleNewsSource` (`UseSampleData`) | Pasitvirtino: NewsAPI limitui pasibaigus sistema veikia su pavyzdiniais duomenimis |
| Technologijos: C#, ASP.NET Core, HTML/JS, SQLite | Nepakeista (+ Docker, EF Core migracijos) | Pradinis sprendimas pasiteisino; SQLite tinka vienai instancijai (debesyje – su persistent disk) |

## 6. Kodo vietos kiekvienam III etapo kriterijui

| Kriterijus | Kas parodyta | Kodo vietos | Testai / įrodymai |
|---|---|---|---|
| Projektavimas galutinėje sistemoje | Pagrindinis modulis + organizacijos kontekstas + slenkstis; DIP su sąsajomis | `NewsFeedService.RefreshAsync(OrganizationCompany)`, `ArticleQueryService`, `Core/Interfaces/*` | `NewsFeedServiceTests` (II etapo testai tebeveikia), `ArticleQueryServiceTests` |
| Pagrindinis kokybės atributas | Pasiekiamumas: restart, healthcheck, volume, gedimų toleravimas | `docker-compose.yml`, `docker-compose.faults.yml`, `scripts/availability-test.*`, `NewsFeedService` (catch) | `docs/kokybes-atributas.md`, `scripts/results/*`, `ApiFaultToleranceTests` |
| SaaS: teisių tikrinimas | Organizacija iš claims, saugyklos filtras, 404 | `ClaimsPrincipalExtensions.GetOrganizationId`, `ArticleRepository.ForOrganization`, `CompanyRepository.ForOrganization` | `ApiIsolationTests`, `OrganizationIsolationRepositoryTests` |
| SaaS: rolės | Admin vs Viewer | `[Authorize(Roles = AuthorizationRoles.Admin)]` 5 veiksmuose | `ApiRoleTests`, `OrganizationSettingsTests.UpdateSettings_DependsOnRole` |
| SaaS: kliento nustatymas | `MinImportanceScore` keičia tik savo organizacijos rezultatą | `OrganizationController`, `ArticleQueryService`, `ArticleRepository` (`ImportanceScore >=`) | `OrganizationSettingsTests`, `FeedTests.GetFeed_ThresholdChangedForA_...` |
| SaaS: API be būsenos | Claims slapuke, raktai faile, duomenys DB | `AddStockiDataProtection`, `AuthController.SignInAsync` | `StatelessApiTests` |
| Paleidimas konteineriuose viena komanda + aplinkos kintamieji | `docker compose up --build`, `.env` | `Dockerfile`, `docker-compose.yml`, `.env.example` | README „Paleidimas su Docker“ |
| Architektūros dokumentas ir AI | Ši medžiaga + `PAAISKINIMAS.md` | – | – |
| Papildomai: AI pagrįsta funkcija | Modelio atsakymas lemia rezultatą; netinkamo atsakymo aptikimas; vertinimas | `NewsAnalyzer`, `SummaryNumberChecker`, `AnalysisResponseSchema`, `Stocki.Evaluation` | `NewsAnalyzerTests`, `SummaryNumberCheckerTests`, `docs/ai-ivertinimas.md`, `evaluation/results/*` |
| Papildomai: diegimas debesyje | Tas pats konteineris Render platformoje | `../render.yaml`, README „Diegimas debesyje“ | Render URL + `/health` |

## 7. AI panaudojimas kuriant darbą (juodraštis – patikslinti pačiam)

| Įrankis ir užduotis | Kas sugeneruota ir panaudota | Ką atmečiau ar perrašiau ir kodėl | Kaip patikrinau |
|---|---|---|---|
| Claude Code (Anthropic), III etapo įgyvendinimas | Organizacijų modelis ir migracija, rolės, nustatymas, juosta, Docker failai, testai, pasiekiamumo skriptai, dokumentacijos juodraščiai | [pildyti: ką pakeitėte peržiūrėdami] | `dotnet test` (visi testai praeina), rankinis paleidimas, kodo peržiūra pagal `PAAISKINIMAS.md` |
| [pildyti: kiti įrankiai, pvz. Gemini/ChatGPT] | | | |

AI kaip sistemos funkcija: žr. `docs/ai-ivertinimas.md` (vaidmuo, tikrinimo sluoksniai, vertinimas).

## 8. Visų testų sąrašas ir ką kiekvienas įrodo

Paleidimas: `dotnet test` (iš viso 141 testo atvejis, įskaitant `[Theory]` variantus).

### Pagrindinis modulis (`Stocki.Tests/Core`) – II etapo testai + nauji

| Testas | Ką įrodo |
|---|---|
| `NewsFeedServiceTests.RefreshAsync_ValidArticle_SavesArticleWithAnalysis` | Įprastas atvejis: naujiena išanalizuojama ir išsaugoma su organizacijos ID, atnaujinamas `LastFetchedAt` |
| `NewsFeedServiceTests.RefreshAsync_OnlyShortArticle_SkipsAnalysisAndReportsNoNews` | Ribinis: per trumpa naujiena neanalizuojama, būsena „nėra aktualių naujienų“ |
| `NewsFeedServiceTests.RefreshAsync_ShortAndValidArticles_AnalyzesOnlyValidOne` | Trumpa praleidžiama, tinkama analizuojama |
| `NewsFeedServiceTests.RefreshAsync_SourceUnavailable_ReturnsStatusWithoutThrowing` | Klaida: NewsAPI neveikia → būsena, ne išimtis |
| `NewsFeedServiceTests.RefreshAsync_SourceRateLimited_ReturnsRateLimitedStatus` | Pasiektas limitas → atskira būsena |
| `NewsFeedServiceTests.RefreshAsync_ArticleWithAlreadySavedUrl_IsNotAnalyzedAgain` | Dublikatas pagal URL neanalizuojamas |
| `NewsFeedServiceTests.RefreshAsync_SameUrlTwiceInResponse_IsAnalyzedOnce` | Dublikatas tame pačiame atsakyme analizuojamas vieną kartą |
| `NewsFeedServiceTests.RefreshAsync_RefreshedWithinCooldown_DoesNotCallSource` | Cooldown: NewsAPI nekviečiamas |
| `NewsFeedServiceTests.RefreshAsync_CooldownExpired_CallsSource` | Pasibaigus cooldown – kviečiamas |
| `NewsFeedServiceTests.RefreshAsync_AnalysisFails_ReturnsFailureAndAllowsImmediateRetry` | AI nepavyko → nieko neišsaugota, galima bandyti iš karto |
| `NewsFeedServiceTests.RefreshAsync_MoreArticlesThanLimit_AnalyzesOnlyNewest` | Analizuojamos tik naujausios `MaxArticlesPerRefresh` |
| `NewsFeedServiceTests.RefreshAsync_HasSavedArticles_RequestsOnlyNewerNews` | Prašoma tik naujesnių už turimas |
| `NewsFeedServiceTests.RefreshAsync_SameUrlSavedByOtherOrganization_IsAnalyzedForThisOrganization` | Dublikatų taisyklė galioja organizacijos ribose |
| `NewsFeedServiceTests.RefreshAsync_OtherOrganizationRefreshedRecently_DoesNotBlockThisOrganization` | Cooldown galioja organizacijos ribose |
| `NewsAnalyzerTests.AnalyzeAsync_ValidResponse_ReturnsAnalysisAfterOneAttempt` | Teisingas atsakymas priimamas iš pirmo karto |
| `NewsAnalyzerTests.AnalyzeAsync_InvalidThenValidResponse_RetriesAndReturnsAnalysis` | Blogas JSON → bandoma iš naujo |
| `NewsAnalyzerTests.AnalyzeAsync_AlwaysInvalidResponse_ReturnsNullAfterThreeAttempts` | Po 3 blogų atsakymų – null, ne daugiau užklausų |
| `NewsAnalyzerTests.AnalyzeAsync_ServiceErrorThenValidResponse_RetriesWithoutThrowing` | Gemini klaida → bandoma iš naujo be išimties |
| `NewsAnalyzerTests.AnalyzeAsync_ServiceAlwaysUnavailable_ReturnsNull` | Gemini visai neveikia → null |
| `NewsAnalyzerTests.AnalyzeAsync_SummaryWithInventedNumberThenValid_RetriesAndReturnsValid` | Haliucinacija atmetama ir bandoma iš naujo |
| `NewsAnalyzerTests.AnalyzeAsync_SummaryAlwaysWithInventedNumber_ReturnsNullAfterThreeAttempts` | Nuolatinė haliucinacija → null po 3 bandymų |
| `NewsAnalyzerTests.AnalyzeWithDetailsAsync_MixedFailures_CountsEachReason` | Atmetimo priežastys skaičiuojamos atskirai (vertinimui) |
| `AnalysisResponseParserTests.TryParse_ValidResponse_ReturnsAnalysis` | Teisingas JSON → analizė |
| `AnalysisResponseParserTests.TryParse_SentimentInDifferentCase_IsAccepted` | Tonas nepriklauso nuo raidžių dydžio |
| `AnalysisResponseParserTests.TryParse_InvalidResponse_IsRejected` (14 atvejų) | Trūkstami / netinkami laukai, ne JSON, svarba ne 1–10 – atmetama |
| `SummaryNumberCheckerTests.FindUnsupportedNumbers_NumbersPresentInArticle_ReturnsEmpty` (8) | Tie patys skaičiai kitu formatu (3,5 / 1 200 / „three“) priimami |
| `SummaryNumberCheckerTests.FindUnsupportedNumbers_InventedNumber_ReturnsIt` (5) | Išgalvoti skaičiai (15 %, 2 mlrd., 2027) aptinkami |
| `SummaryNumberCheckerTests.IsSupported_InventedNumber_ReturnsFalse` | Trumpasis metodas |
| `ArticleQueryServiceTests.GetCompanyArticlesAsync_DefaultThreshold_ReturnsAllArticles` | Numatytasis slenkstis 1 – visos naujienos |
| `ArticleQueryServiceTests.GetCompanyArticlesAsync_ThresholdChangedForA_OnlyAGetsFewerArticles` | Kliento nustatymas veikia tik A |
| `ArticleQueryServiceTests.GetFeedAsync_ThresholdEqualToScore_IncludesArticle` | Ribinis: svarba = slenkstis → rodoma |
| `AuthServiceTests.AuthenticateAsync_*` (3) | Prisijungimas grąžina organizaciją ir rolę; neteisingas slaptažodis / vartotojas → null |
| `AuthServiceTests.SeedUsers_DemoPassword_MatchesStoredHash` (4) | Seed vartotojai gali prisijungti README slaptažodžiu |

### Saugyklos ir išoriniai klientai (`Stocki.Tests/Services`)

| Testas | Ką įrodo |
|---|---|
| `OrganizationIsolationRepositoryTests.GetByCompanyAsync_SameCompany_ReturnsOnlyOwnOrganizationArticles` | A negauna B naujienų tos pačios įmonės |
| `OrganizationIsolationRepositoryTests.GetByIdAsync_OtherOrganizationArticleId_ReturnsNull` | A negali perskaityti B naujienos net žinodama ID |
| `OrganizationIsolationRepositoryTests.GetByIdAsync_OwnArticleId_ReturnsArticle` | Savos organizacijos duomenys gaunami |
| `OrganizationIsolationRepositoryTests.DeleteAsync_OtherOrganizationArticleId_ReturnsFalseAndKeepsArticle` | A negali ištrinti B naujienos |
| `OrganizationIsolationRepositoryTests.DeleteAsync_OwnArticle_DeletesIt` | Savą ištrinti galima |
| `OrganizationIsolationRepositoryTests.GetFeedAsync_ReturnsOnlyOwnOrganizationArticles` | Juosta – tik savos naujienos |
| `OrganizationIsolationRepositoryTests.GetExistingUrlsAsync_UrlSavedByOtherOrganization_IsNotReported` | Dublikatų paieška neperžengia organizacijos ribų |
| `OrganizationIsolationRepositoryTests.UnfollowAsync_CompanyFollowedByOtherOrganization_DoesNotChangeOtherOrganization` | A negali keisti B sekamų įmonių |
| `OrganizationIsolationRepositoryTests.GetFollowedAsync_CompanyFollowedOnlyByOtherOrganization_ReturnsNull` | B sekama įmonė A nematoma kaip sekama |
| `OrganizationIsolationRepositoryTests.UpdateFollowedAsync_ChangesFetchTimeOnlyForOwnOrganization` | `LastFetchedAt` keičiamas tik savo organizacijai |
| `OrganizationIsolationRepositoryTests.UpdateMinImportanceScoreAsync_ChangesOnlyOwnOrganization` | Nustatymas keičiamas tik savo organizacijai |
| `CompanyRepositoryTests.*` (3) | Konkurentų katalogas teisingas ir abipusis |
| `NewsApiClientTests.*` (6) | NewsAPI atsakymo valymas, užklausos parametrai, 429 → RateLimited, kitos klaidos → Unavailable |
| `NewsApiOptionsTests.*` (3) | Be rakto leidžiama tik su `UseSampleData` |
| `GeminiClientTests.GenerateJsonAsync_ValidResponse_ReturnsModelText` | Gemini atsakymo tekstas ištraukiamas |
| `GeminiClientTests.GenerateJsonAsync_SendsPromptToConfiguredModel` | Teisingas modelis ir prompt |
| `GeminiClientTests.GenerateJsonAsync_SendsResponseSchemaAndTemperature` | Siunčiama schema (privalomi laukai, enum, integer), `temperature=0`, `thinkingLevel` |
| `GeminiClientTests.GenerateJsonAsync_EmptyThinkingLevel_DoesNotSendThinkingConfig` | Mąstymo lygį galima išjungti kitiems modeliams |
| `GeminiClientTests.GenerateJsonAsync_ErrorOrEmptyResponse_ThrowsLanguageModelException` (5) | HTTP klaidos ir tušti atsakymai → `LanguageModelException` |
| `GeminiClientTests.GenerateJsonAsync_ServiceUnreachable_ThrowsLanguageModelException` | Nepasiekiamas → `LanguageModelException` |
| `SampleNewsSourceTests.*` (4) | Pavyzdiniai duomenys filtruojami pagal įmonę ir datą, URL unikalūs |

### Integraciniai API testai (`Stocki.Tests/Integration`, `WebApplicationFactory`)

| Testas | Ką įrodo |
|---|---|
| `ApiIsolationTests.GetArticleById_OtherOrganizationArticle_Returns404` | Per HTTP A negauna B naujienos (404) |
| `ApiIsolationTests.GetArticleById_OwnOrganizationArticle_Returns200` | Savą gauna |
| `ApiIsolationTests.GetCompanyArticles_SameCompany_ReturnsOnlyOwnOrganizationArticles` | Įmonės sąraše tik savos naujienos |
| `ApiIsolationTests.DeleteArticle_AdminOfOtherOrganization_Returns404AndKeepsArticle` | A Admin negali ištrinti B naujienos |
| `ApiIsolationTests.FollowChanges_AdminOfOtherOrganization_DoNotChangeOtherOrganization` | A Admin negali keisti B sekamų įmonių |
| `ApiIsolationTests.Refresh_CompanyFollowedOnlyByOtherOrganization_Returns404` | Negalima atnaujinti kitos organizacijos sekamos įmonės |
| `ApiIsolationTests.Me_ReturnsOrganizationAndRoleFromLogin` | `/api/auth/me` grąžina organizaciją ir rolę |
| `ApiRoleTests.DeleteArticle_DependsOnRole` (2) | Viewer 403 / Admin 204 |
| `ApiRoleTests.DeleteArticle_Viewer_ArticleRemains` | Po 403 naujiena lieka |
| `ApiRoleTests.RefreshNews_DependsOnRole` (2) | Viewer 403 / Admin 200 |
| `ApiRoleTests.FollowCompany_DependsOnRole` (2), `UnfollowCompany_DependsOnRole` (2) | Viewer 403 / Admin 204 |
| `OrganizationSettingsTests.GetSettings_Viewer_ReturnsOwnOrganizationSettings` | Nustatymus skaityti gali visi |
| `OrganizationSettingsTests.UpdateSettings_DependsOnRole` (2) | Keisti – tik Admin |
| `OrganizationSettingsTests.UpdateSettings_OutOfRange_Returns400WithLithuanianMessage` (3) | Validacija 1–10, lietuviškas pranešimas |
| `OrganizationSettingsTests.UpdateSettings_ThresholdChangedForA_AGetsFewerArticlesAndBUnchanged` | Nustatymo poveikis tik A |
| `FeedTests.GetFeed_ReturnsOwnFollowedCompaniesNewestFirstWithCompanyName` | Juosta: tik savos sekamos įmonės, naujausios viršuje, su įmonės pavadinimu |
| `FeedTests.GetFeed_ArticlesOfNotFollowedCompany_AreNotIncluded` | Nesekamos įmonės naujienos neįtraukiamos |
| `FeedTests.GetFeed_ThresholdChangedForA_AGetsFewerArticlesAndBUnchanged` | Slenkstis juostoje veikia tik A |
| `ApiFaultToleranceTests.Refresh_ValidNewsAndAnalysis_SavesArticleAndShowsItInFeed` | Pagrindinis scenarijus per visą HTTP kelią |
| `ApiFaultToleranceTests.Refresh_NewsApiUnavailable_ReturnsMessageAndSavedArticles` | NewsAPI neveikia → pranešimas + išsaugotos naujienos |
| `ApiFaultToleranceTests.ReadEndpoints_NewsApiUnavailable_StillReturnSavedArticles` | Skaitymas nepriklauso nuo išorinių API |
| `ApiFaultToleranceTests.Refresh_AiReturnsInvalidJsonThreeTimes_ReturnsAnalysisFailedMessage` | AI 3 kartus blogas JSON → pranešimas, lygiai 3 užklausos |
| `ApiFaultToleranceTests.Refresh_AiUnreachable_ReturnsAnalysisFailedMessageWithoutServerError` | AI nepasiekiamas → ne 500 |
| `HealthAndAuthTests.Health_WithoutLogin_Returns200Healthy` | `/health` veikia be prisijungimo |
| `HealthAndAuthTests.ProtectedEndpoint_WithoutLogin_Returns401` (3) | Neprisijungus `/api/feed` ir kt. → 401 |
| `HealthAndAuthTests.Login_WrongPassword_Returns401WithLithuanianMessage` | Neteisingas prisijungimas → 401 su pranešimu |
| `StatelessApiTests.AuthCookie_FromFirstInstance_WorksOnNewInstanceWithSameKeysAndDatabase` | **Būsenos nelaikymas**: slapukas veikia naujame procese |
| `StatelessApiTests.AuthCookie_OnInstanceWithDifferentKeys_IsRejected` | Kontrolinis: be bendrų raktų – 401 (raktai iš tiesų reikalingi) |
