# PublicSafetyHub.Test.E2E

[Plán krok za krokem, inicializace, data-testid a první scénáře](PLAN.md)

Projekt používá xUnit a Microsoft Playwright pro scénáře, které projdou uživatelským rozhraním Blazoru až k běžícímu API. První [test cookie lišty](Tests/CookieBannerTests.cs) ověřuje, že po odmítnutí volitelných cookies i po přijetí všech cookies zůstane lišta skrytá i po obnovení stránky.

## Cílová aplikace

Po spuštění projektu PublicSafetyHub.AppHost je web dostupný na adrese https://localhost:7102/. Odpovídá konstantě `E2EConfiguration.BaseUrl`. Databázi určuje spuštěná instance API. Výchozí web v Aspire používá vývojovou databázi `PublicSafetyHub`. Samostatná databáze `PublicSafetyHub_Test` a seed integračních testů se na tento web automaticky nevztahují.

## Instalace Chromium na Windows x64 bez PowerShellu 7

Z kořene řešení spusť po prvním sestavení a po aktualizaci Playwrightu tyto příkazy. Node je součástí výstupu sestavení.

```powershell
dotnet build .\PublicSafetyHub.Test.E2E
$driver = ".\PublicSafetyHub.Test.E2E\bin\Debug\net10.0\.playwright"
& "$driver\node\win32_x64\node.exe" "$driver\package\cli.js" install chromium
```

## Budoucí E2E job v GitHub Actions

Na `ubuntu-latest` zařaď po sestavení E2E projektu v konfiguraci Release a před spuštěním testů tento krok. Přepínač `--with-deps` doinstaluje i systémové knihovny. Web a databázi je potřeba spustit samostatně ve stejném jobu.

```yaml
- name: Install Chromium for Playwright
  run: pwsh ./PublicSafetyHub.Test.E2E/bin/Release/net10.0/playwright.ps1 install --with-deps chromium
```
