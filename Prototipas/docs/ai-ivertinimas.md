# AI atsakymų kokybės įvertinimas

## 1. AI vaidmuo sistemoje

Pagrindinis modulis (`NewsFeedService`) kiekvieną naują naujieną siunčia Gemini modeliui per `NewsAnalyzer`.
Modelio atsakymas **lemia rezultatą**, kurį mato naudotojas:

- `summary` – lietuviška santrauka (rodoma kortelėje);
- `sentiment` – tonas Positive / Neutral / Negative (spalvotas ženklelis);
- `importance` – svarba 1–10. Nuo jos priklauso, ar naujiena **apskritai bus parodyta** organizacijai:
  `ArticleQueryService` rodo tik naujienas, kurių `importance >= MinImportanceScore` (kliento nustatymas).

## 2. Kaip tikrinamas AI atsakymas (apsaugų sluoksniai)

| Nr. | Apsauga | Kur kode | Kas atsitinka, jei atsakymas netinkamas |
|---|---|---|---|
| 1 | `responseSchema` (privalomi `summary`, `sentiment` enum, `importance` integer) ir `temperature = 0` | `Stocki.Services/Gemini/AnalysisResponseSchema.cs`, `GeminiClient.cs`, `GeminiOptions.Temperature` | Gemini pats priverstas grąžinti tokią struktūrą; mažiau atsitiktinumo |
| 2 | JSON struktūros tikrinimas (antra apsauga) | `Stocki.Core/Analysis/AnalysisResponseParser.cs` | Atsakymas atmetamas, bandoma iš naujo |
| 3 | Haliucinacijų filtras: kiekvienas santraukos skaičius turi būti straipsnio tekste (Title + Description + Content) | `Stocki.Core/Analysis/SummaryNumberChecker.cs` | Atsakymas atmetamas, bandoma iš naujo |
| 4 | Iki `Analysis:MaxAttempts` (3) bandymų | `Stocki.Core/Analysis/NewsAnalyzer.cs` | Po 3 nesėkmių naujiena neišsaugoma, naudotojui: „Šiuo metu nepavyko automatiškai apdoroti aktualios naujienos.“ |
| 5 | `thinkingLevel = "minimal"` ir 30 s laukimo riba | `GeminiOptions.ThinkingLevel`, `GeminiOptions.Timeout` | Su numatytuoju Gemini 3 mąstymo lygiu dalis užklausų viršydavo 30 s (matuota kuriant: 2–3 iš 6); su „minimal“ atsakymas per ~1 s |

Filtro pavyzdžiai (testai `SummaryNumberCheckerTests`): straipsnyje „3.5%“, santraukoje „3,5 %“ – priimama;
straipsnyje „1,200“, santraukoje „1 200“ – priimama; santraukoje „15 %“, kai straipsnyje 15 nėra – **atmetama**.
Angliški skaičių žodžiai („three“, „third“) laikomi atitinkamais skaičiais.

**Ribojimas:** filtras tikrina tik skaičius. Išgalvoto fakto be skaičių („įmonė įsigijo X“) jis neaptinka –
tam ir skirtas rankinis tono / turinio vertinimas žemiau.

## 3. Vertinimo kriterijus

| Kriterijus | Tikslas | Kaip skaičiuojama |
|---|---|---|
| Tono tikslumas | ≥ 80 % sutapimas su žmogaus nustatytu tonu | `ai_sentiment == expected_sentiment` |
| Haliucinacijų dažnis | kuo mažesnis; galutinėse santraukose 0 išgalvotų skaičių | % straipsnių, kur filtras atmetė bent vieną bandymą |
| Patikimumas | ≥ 95 % straipsnių išanalizuota per 3 bandymus | `analyzed == taip` |
| Bandymų skaičius | vidutiniškai ≤ 1,5 | vidurkis `attempts` |

Kada modulio sprendimu galima pasitikėti (išvada pildoma pagal rezultatus): jei tono sutapimas ≥ 80 % ir
filtras atmeta retai, AI tonu galima remtis kaip orientyru pradedančiajam investuotojui; svarbos balas
naudojamas tik naujienoms rikiuoti / filtruoti, o ne investiciniams sprendimams.

## 4. Pavyzdžių rinkinys

`evaluation/articles.json` – 15 straipsnių:

- 13 iš `Stocki.Services/SampleData/SampleArticles.cs` (išgalvotos demonstracinės naujienos, be skaičių);
- 2 papildomi išgalvoti straipsniai su daug skaičių (`stocki-eval/apple-revenue-numbers`,
  `stocki-eval/tesla-price-cuts`), kad būtų patikrintas haliucinacijų filtras.

Laukas `expectedSentiment` paliktas tuščias – jį užpildo žmogus (Positive / Neutral / Negative)
**prieš** paleidžiant vertinimą. Įrašai su tuščiu `expectedSentiment` praleidžiami.

## 5. Kaip paleisti

```bash
# iš Prototipas katalogo; Gemini raktas – tas pats User Secrets kaip Stocki.Api
dotnet user-secrets set "Gemini:ApiKey" "<raktas>" --project Stocki.Api   # jei dar nenustatytas
# arba:  export Gemini__ApiKey=<raktas>   (PowerShell: $env:Gemini__ApiKey="<raktas>")

dotnet run --project Stocki.Evaluation -- evaluation/articles.json
```

Programa kiekvieną straipsnį siunčia **tikram** Gemini per tą patį `NewsAnalyzer`, kaip ir sistema
(su schema, filtru ir 3 bandymais). Tarp straipsnių daroma 6 s pauzė (nemokamo plano limitas,
keičiama `Stocki.Evaluation/appsettings.json` → `Evaluation:DelayBetweenArticles`). Trukmė ~2 min.

## 6. Kur rezultatai

- Konsolėje: lentelė (mano tonas, AI tonas, sutapo, svarba, bandymų skaičius, ar atmesta filtru, santrauka)
  ir suvestinė (tono sutapimo %, atmestų filtru %, nepavykusių %, vidutinis bandymų skaičius).
- `evaluation/results/ai-evaluation-<data>.csv` – pilni duomenys (skyriklis `;`, atsidaro Excel), įskaitant
  atskirai: blogo JSON, filtro atmetimų ir serviso klaidų skaičių.

Pakartojamas **netinkamo atsakymo** patikrinimas be tikro AI (deterministinis):
`dotnet test --filter "FullyQualifiedName~NewsAnalyzerTests|FullyQualifiedName~SummaryNumberCheckerTests|FullyQualifiedName~ApiFaultToleranceTests"`.

## 7. Rezultatai (užpildyti paleidus)

| Data | Modelis | Straipsnių | Tono sutapimas % | Atmesta filtru % | Nepavyko % | Vid. bandymų | CSV failas |
|---|---|---|---|---|---|---|---|
| | gemini-3-flash-preview | 15 | | | | | |

Nesutapusių atvejų analizė (užpildyti):

| Straipsnis | Mano tonas | AI tonas | Kodėl skiriasi / kas teisus |
|---|---|---|---|
| | | | |

Išvada (užpildyti): ...
