# První E2E testy PublicSafetyHub

E2E test ovládá web jako uživatel. Playwright otevře Chromium, vyplní formulář nebo klikne a zkontroluje výsledek na obrazovce. Blazor, API i PostgreSQL při tom běží společně. xUnit spouští jednotlivé scénáře a hlásí výsledek. Každý scénář musí fungovat i samostatně.

První test cookie lišty je připravený. Další scénáře jsou návrhy.

## 1. Připrav prostředí

Z kořene řešení v PowerShellu sestav projekt. Sestavení vytvoří skript pro instalaci prohlížeče. Pro příkaz `pwsh` potřebuješ PowerShell 7. Na Windows x64 můžeš použít i [postup bez pwsh](README.md).

```powershell
dotnet build .\PublicSafetyHub.Test.E2E
pwsh .\PublicSafetyHub.Test.E2E\bin\Debug\net10.0\playwright.ps1 install chromium
```

Instalaci Chromium zopakuj po změně verze Playwrightu. Spusť Docker a v prvním terminálu nech běžet Aspire.

```powershell
dotnet run --project .\PublicSafetyHub.AppHost
```

V dashboardu zkontroluj stav Hostu. Otevři `https://localhost:7102/` a ověř, že se zobrazí web bez chyby certifikátu. Při problému s lokálním certifikátem použij `dotnet dev-certs https --trust`. V druhém terminálu poběží testy. `dotnet test` sám aplikaci nespustí.

## 2. Začni jediným scénářem bez připravených článků

V [CookieBannerTests.cs](Tests/CookieBannerTests.cs) spustí xUnit scénář označený `[Theory]` dvakrát. S `[InlineData(false)]` odmítne volitelné cookies a s `[InlineData(true)]` přijme všechny. Každý běh otevře úvodní stránku v čistém kontextu, ověří viditelnou lištu a po kliknutí zkontroluje její zavření. Po obnovení počká na hlavní obsah Blazoru a ověří, že se lišta znovu neukáže. Spuštění popisuje krok 6.

### Další scénář

**Neplatné rozmezí dat** procvičí otevření stránky, kliknutí, vyplnění polí i kontrolu výsledku. Stačí běžící vývojový web. Nepotřebuješ účet ani konkrétní obsah databáze.

1. V čistém prohlížeči si postup nejprve projdi ručně.
2. V `Tests/ArticleFilterTests.cs` přidej scénář s atributem `[Fact]`.
3. **Příprava** — otevři `/`, odmítni volitelné cookies, počkej na připravené ovládání filtru a zapamatuj si URL.
4. **Akce** — otevři filtr, vyplň od `2026-03-15` do `2026-03-10` a potvrď. U polí typu date předávej hodnoty ve formátu ISO.
5. **Kontrola** — ověř, že pole „do“ odpovídá CSS selektoru `input:invalid` a že je po potvrzení neplatné pole zaměřené. Dialog zůstane otevřený, obě hodnoty zůstanou vyplněné a URL se nezmění. Pole mají vzájemně nastavené `min` a `max`. Prohlížeč proto může zastavit odeslání ještě před Blazorem. Nevyžaduj vlastní chybovou hlášku aplikace.
6. Pro samostatné spuštění změň ve filtru z kroku 6 název třídy na `ArticleFilterTests`.

## 3. Jak bude fungovat inicializace

| Kdy | Co připravit |
| --- | --- |
| Před sadou | Spustit Host. Pro datové scénáře připravit samostatnou databázi podle kroku 5. |
| Před každým testem | Třída `Infrastructure/E2ETestBase.cs` dědí z `Microsoft.Playwright.Xunit.PageTest` a nastavuje `BaseURL` podle `E2EConfiguration.BaseUrl`. Playwright zajistí samostatný kontext s čistými cookies a stránku `Page`. |
| Při první návštěvě | Test sám otevře stránku přes `Page.GotoAsync(path)`. Volání `await cookieBanner.RejectOptionalButton.ClickAsync()` patří jen do scénářů, které chtějí odmítnout volitelné cookies v čistém kontextu. |
| Během scénáře | Test zvolí cestu a provede akce. Pro přihlášení použít skutečný formulář. Přihlášení spouštět pouze ve scénářích, které ho potřebují. |
| Po testu | Úklid stránky a kontextu nechat na `PageTest`. Data na serveru přežijí zavření prohlížeče. Úspěšnou relaci ukončit přes menu a pro další běh zajistit známý stav účtu. |

První test může používat lokátory přímo. Jakmile se stejné kroky opakují, přesuň je do `Pages/LoginPage.cs` a `Pages/ArticlesPage.cs`. Tyto třídy dostanou aktuální `IPage` a budou znát prvky a akce. Očekávaný výsledek ponech v testu. Nesdílej statickou stránku ani přihlášení mezi testy.

## 4. Domluva pro data-testid na FE

Atribut dávej na skutečný ovládací prvek. Například `data-testid="filter-apply"` na potvrzovací tlačítko najdeš přes `Page.GetByTestId("filter-apply")`. U `PasswordField` předej atribut až na vnitřní input. Názvy ponech stejné v češtině i angličtině.

| Komponenta | Navržené hodnoty |
| --- | --- |
| CookieConsent | `cookie-banner`, `cookie-reject-optional`, `cookie-accept-all`, `cookie-save-preferences` |
| ArticleSearch — filtr | `filter-open`, `filter-dialog`, `filter-from`, `filter-to`, `filter-apply` |
| ArticleSearch — hledání | `search-input`, `filter-clear` |
| Navigace a Home | `category-police`, `filter-summary`, `result-count` |
| ArticleList | `article-list`, `articles-empty`, `articles-load-more`, `articles-load-error` |
| ArticleCard | `article-card`, `article-title`, `article-content`, `article-toggle` |
| AccountMenu | `account-toggle`, `account-login`, `account-email`, `account-logout` |
| Login a chybová zpráva | `login-email`, `login-password`, `login-submit`, `toast-error` |

Každá karta má stejné `article-card`. V rámci `article-list` vyber kartu obsahující přesný známý titulek a teprve uvnitř ní hledej `article-toggle` a `article-content`. Tím se test obejde bez pořadí karet i databázových ID. Hlavní článek je samostatná komponenta.

## 5. Připrav opakovatelná data a další scénáře

Výchozí Host v Aspire používá `PublicSafetyHub`. Seed integračních testů na něj nemá vliv. **Na výchozí databázi nespouštěj žádný reset.** Pro další kroky navrhuji samostatný profil Hostu s databází `PublicSafetyHub_E2E`. Zachovej HTTPS a pro přihlašování ověř, že adresa odpovídá registrované návratové adrese webového klienta. Stejný port lze využít po zastavení původního Hostu.

1. V budoucím profilu vypni importy článků a embeddingy. Připrav schéma a běžnou inicializaci Identity a OpenIddict. V logu ověř cílovou databázi bez výpisu hesel. Přípravu dat povol jen pro výslovně určenou E2E databázi.
2. Před sadou vlož nebo aktualizuj následující záznamy podle stabilních klíčů. Opakované spuštění nesmí přidat duplicity. Pro přesné počty vycházej z čisté E2E databáze. Časy nastav na poledne UTC a prohlížeč pro datové scénáře na Europe/Prague.

| Titulek | Kategorie | Publikováno | Obsah |
| --- | --- | --- | --- |
| Maják Sever | Policie | 12. 3. 2026 | Přes 220 znaků, na konci „Konec hlášení Sever“ |
| Maják Jih | Hasiči | 12. 3. 2026 | Krátký text |
| Maják Západ | Policie | 5. 3. 2026 | Krátký text |
| Hlídka Východ | Policie | 12. 3. 2026 | Krátký text bez hledaného výrazu |

3. Pro auth připrav běžný účet s potvrzeným e-mailem. Zpřístupni údaje jen auth scénářům přes `PSH_E2E_EMAIL` a `PSH_E2E_PASSWORD`. Při chybějících údajích ohlas chybějící název proměnné. Hesla neukládej v repozitáři ani nevypisuj do logů. Pro chybný pokus použij samostatnou neexistující adresu.

### Doporučené pořadí po prvním testu

| Scénář | Kroky | Co ověřit |
| --- | --- | --- |
| Rozbalení článku | Na úvodu najdi Maják Sever, rozbal a znovu sbal. | Závěrečná věta se objeví pouze po rozbalení. `aria-expanded` se změní z false na true a zpět. |
| Kombinace filtrů | Zvol Policii, vyhledej „Maják“ Enterem v režimu FullText, nastav 10.–15. 3. 2026 a obnov stránku. | Nejdřív najdeš Sever a Západ, po omezení data jen Sever. Po obnově zůstane jeden výsledek i parametry `category=police`, `search=Maják`, `publishedFrom` a `publishedTo`. Porovnej dekódované hodnoty bez závislosti na pořadí. |
| Prázdný výsledek a vyčištění | V Policii vyhledej `nenalezenoxyz`. Otevři filtr a vyčisti ho. | Nejdřív se zobrazí prázdný stav bez chyby načítání. Poté zůstanou tři policejní články a URL `/?category=police`. |
| Neúspěšné přihlášení | Na `/login` odešli syntakticky platný neexistující e-mail a neprázdné heslo. | Zobrazí se příslušná chyba přihlášení, formulář je znovu použitelný a v menu zůstane možnost přihlášení. |
| Přihlášení, obnova a odhlášení | Z menu otevři přihlášení, odešli platné údaje, po návratu otevři menu. Obnov stránku, znovu otevři menu, odhlas se a opět obnov stránku. | Před první obnovou i po ní vidíš e-mail testovacího účtu. Po odhlášení a obnově je v otevřeném menu přihlášení a žádný e-mail. |
| Další stránka | Přidej 21 článků s unikátními titulky a společným samostatným slovem „StrankovaniXYZ“. Vyhledej toto slovo a klikni na načtení dalších. | Počet karet vzroste z 20 na 21, původní zůstanou, titulky se neopakují a tlačítko zmizí. |

## 6. Spuštění a ladění po doplnění testů

```powershell
# První scénář s viditelným prohlížečem
dotnet test .\PublicSafetyHub.Test.E2E --filter "FullyQualifiedName~CookieBannerTests" -- Playwright.LaunchOptions.Headless=false

# Celý projekt
dotnet test .\PublicSafetyHub.Test.E2E
```

Adresa Hostu musí odpovídat konstantě `E2EConfiguration.BaseUrl`. Databázi vybírá Host.

Při selhání nejdřív zkontroluj adresu, dostupnost Hostu a konkrétní prvek v prohlížeči. Použij čekání Playwrightu přes `Expect(...)` na viditelný výsledek, správný text nebo počet karet. Nepoužívej pevné pauzy. Před kontrolou nepřítomnosti prvku počkej na dokončení příslušné akce, například na zobrazení prázdného stavu. Každý nový scénář spusť samostatně, potom dvakrát s celou sadou bez ruční opravy dat.
