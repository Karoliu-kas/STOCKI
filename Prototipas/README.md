# Stocki

Prototipas pradedantiesiems investuotojams: naujienos apie pasirinktas įmones gaunamos iš NewsAPI,
analizuojamos Gemini AI (santrauka, emocija, svarbos balas) ir rodomos vienoje vietoje.

## Struktūra

| Projektas | Atsakomybė |
|---|---|
| `Stocki.Core` | Modeliai, sąsajos ir pagrindinė logika (`NewsFeedService`, `NewsAnalyzer`, `AuthService`). Nepriklauso nuo jokių išorinių servisų. |
| `Stocki.Services` | Sąsajų įgyvendinimai: SQLite (EF Core), NewsAPI ir Gemini klientai. |
| `Stocki.Api` | ASP.NET Core Web API, autentifikacija ir frontend (`wwwroot`). |
| `Stocki.Tests` | xUnit testai su netikrais (fake) servisais. |

## Paleidimas

1. API raktai saugomi User Secrets (ne kode):

   ```
   dotnet user-secrets set "NewsApi:ApiKey" "<NewsAPI raktas>" --project Stocki.Api
   dotnet user-secrets set "Gemini:ApiKey" "<Gemini raktas>" --project Stocki.Api
   ```

2. Paleisti programą (duomenų bazė sukuriama automatiškai):

   ```
   dotnet run --project Stocki.Api --launch-profile http
   ```

3. Atidaryti naršyklėje: http://localhost:5094

## Testai

```
dotnet test
```

## Nustatymai (`Stocki.Api/appsettings.json`)

| Nustatymas | Reikšmė |
|---|---|
| `NewsApi:UseSampleData` | `true` – vietoj NewsAPI naudojamos išgalvotos pavyzdinės naujienos (atsarginis režimas, kai pasiektas limitas ar nėra ryšio). NewsAPI rakto tada nereikia |
| `Gemini:Model` | Naudojamas Gemini modelis |
| `NewsFeed:RefreshCooldown` | Minimalus laikas tarp tos pačios įmonės atnaujinimų |
| `NewsFeed:MaxArticlesPerRefresh` | Kiek naujienų daugiausiai analizuojama per kartą |
| `NewsFeed:MinTextLength` | Trumpesnės naujienos neanalizuojamos |
| `Analysis:MaxAttempts` | Kiek kartų bandoma gauti teisingą AI atsakymą |
