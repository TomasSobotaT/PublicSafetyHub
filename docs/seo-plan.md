# Plán dokončení SEO pro Státní složky

Vychází z místního zadání `docs/PublicSafetyHub-SEO-2026.md`. Veřejné výpisy zůstanou na `/` a `/?kategorie=policie`, `/?kategorie=hasici`, `/?kategorie=armada`. Titulky článků zatím odkazují na původní zdroje. Vlastní detail článku je plánovaný na později.

## 1. Favicony

- Sdílený `PublicSafetyHub.Blazor/wwwroot/index.html` odkazuje na favicony v kořeni webu a na manifest s českým názvem. Barva motivu `#0062b5` odpovídá středu gradientu hlavičky.
- Ověř sestavení Hostu, dostupnost souborů z kořene a jejich MIME typy. Po nasazení zkontroluj světlou a tmavou kartu na veřejné adrese.

## 2. Společný náhled sdílení

- Z dodaného `images/system/Preview.png` se publikuje JPEG `images/og-default.jpg` o rozměrech 1200 × 630 px. Host přidává shodný popis, Open Graph a kartu pro X do prvního HTML všech stránek Blazoru. Pro sdílení se používá společná identita úvodu v `og:url`.
- Absolutní adresy pro sdílení používají `Seo:PublicOrigin`. Výchozí `https://publicsafetyhub.runasp.net` pochází ze zadání a lze ji přepsat přes `Seo__PublicOrigin`. Před nasazením potvrď cílovou veřejnou doménu. Při prvním měření nebylo z tohoto prostředí možné navázat spojení s uvedeným hostem.
- Ověř přítomnost metadat v původním HTML a veřejnou dostupnost obrázku. Po nasazení zkontroluj náhledy sdílení na veřejné adrese.

## 3. Výchozí měření a definice čtyř výpisů

- Navigace a viditelný H1 používají stejné definice v `ArticleCategoryHelper`. Výpis si dál vybírá filtr z parametrů `kategorie`, `hledat` a `rezim`. Titulky pro vyhledávače patří k serverovému vykreslení v bodě 4.
- Dne 14. prosince 2026 se ke konfigurované veřejné doméně `publicsafetyhub.runasp.net` z tohoto prostředí nepodařilo připojit ani na jedné ze čtyř adres. Produkční HTTP stav, přesměrování, `X-Robots-Tag`, titulek, canonical, H1, články a odkazy kategorií zůstávají k ověření.
- Lokální ASP.NET Core s routováním Hostu a publikovaným Blazorem vrátil pro všechny čtyři adresy HTTP 200 bez přesměrování a bez hlavičky `X-Robots-Tag`. Původní HTML mělo titulek „Státní složky“, stav „Načítání…“ a společná metadata pro sdílení. V odpovědi chyběl canonical a navigace kategorií, H1 a článků bylo nula.
- Kontrola vykreslené stránky a tlačítka Zpět zbývá. Lokální automatizované spuštění prohlížeče v tomto prostředí nedodalo použitelný výstup.

| Adresa | H1 výpisu v komponentě Blazor |
|---|---|
| `/` | Nejnovější zprávy |
| `/?kategorie=policie` | Policie ČR |
| `/?kategorie=hasici` | Hasiči |
| `/?kategorie=armada` | Armáda ČR |

## 5. Obsah a strukturovaná data

- Navigace používá odkazy, `aria-current` a viditelný fokus. Výpis má H1. Karty používají `article`, H2, perex a známé datum zveřejnění ve značce `time`. Titulek odkazuje na původní zdroj a čtečka obrazovky oznámí otevření v nové kartě. Patička vysvětluje, že jde o nezávislý přehled, a uvádí autora projektu.
- Host vkládá JSON-LD `WebSite` do původního HTML úvodu. Jeho adresy vycházejí z `Seo:PublicOrigin`. Open Graph zůstává společný. Karty, navigaci a datumy ve výchozím HTML bude možné ověřit po bodě 4.

## 6. Sitemap, robots a ověření po nasazení

- Host publikuje statickou `sitemap.xml` se čtyřmi veřejnými výpisy a `robots.txt` s odkazem na ni. Oba soubory jsou v `PublicSafetyHub.Host/wwwroot`. Při změně veřejné domény uprav absolutní adresy v obou souborech společně s `Seo:PublicOrigin`.
- Host vkládá do původního HTML canonical ze `Seo:PublicOrigin` pro úvod a tři známé kategorie podle URL uvedených v sitemapě. Měřicí parametry a prázdný dotaz do canonical nesměřují. Interní výsledky hledání, účty a neznámé nebo konfliktní kategorie tuto značku nedostávají.
- Interní hledání s neprázdným dotazem, přihlášení, registrace a dokončení přihlášení mají `noindex` v původním HTML. Neznámá cesta při přímém otevření vrátí HTTP 404 a zobrazí chybovou stránku Blazoru.
- Kontrola publikovaného výstupu 14. prosince 2026 potvrdila lokálně HTTP 200 pro čtyři výpisy i oba soubory, favicony, manifest a obrázek sdílení. Shodovala se doména v metadatech, robots a sitemapě. JSON-LD `WebSite` byl pouze na úvodu. Veřejný host z tohoto prostředí nepřijal spojení na portu 443.
- Ověř sestavením, kontrolou kódu a ruční kontrolou HTTP a navigace. Automatizaci odlož, dokud pravidla projektu dovolí přidávat testy. Pro případ návratu zachovej možnost nasadit předchozí artefakt i s jeho nastavením domény.
- Po nasazení ověř, že oběma souborům i čtyřem uvedeným URL odpovídá cílová veřejná doména, a zkontroluj přístup robotů a oddělení testovacího prostředí od indexace. Až budou veřejné výpisy vracet správný obsah a canonical, odešli sitemapu v Google Search Console a Bing Webmaster Tools. Zkontroluj náhled sdílení, strukturovaná data, Core Web Vitals a po 2–4 týdnech stav indexace.

## 4. Serverové vykreslení první stránky úvodu

- Pouze při přímém `GET /` bez parametrů načítá Host první stránku bez filtru přes `IArticleService`. `HtmlRenderer` vykreslí stejnou komponentu `ArticleList`, jakou po startu používá klient. První HTML obsahuje H1, odkazy kategorií a titulky článků s odkazy na zdroje. Adresy s parametry dál načítá klient včetně kategorií a hledání.
- Na neparametrizovaném úvodu načte Blazor první stránku přes dosavadní API ještě před spuštěním komponent. Serverové HTML zůstane vidět, dokud požadavek neskončí. Komponenta použije připravenou odpověď nebo rovnou zobrazí možnost opakování. Klientská navigace, hledání a další stránky používají stále stejné API.
- Úspěšný prázdný výpis vrací HTTP 200 s hlášením o prázdném seznamu. Při výpadku načtení Host vrátí HTTP 503 se spouštěcím HTML, aby se klient mohl pokusit načíst obsah přes API. První HTML neobsahuje údaje přihlášeného uživatele. Ovládání hledání, účtu a načítání dalších článků se přidá až po startu Blazoru.
- Společný náhled sdílení, canonical, `noindex` a přihlašovací routy používají dosavadní pravidla. Samostatně zbývá určit chování neplatných kategorií a případných aliasů a ověřit vykreslenou stránku, historii, požadavky API a chování při výpadku na cílovém hostu.

## Podklady

- Favicony a přístup robota k ikoně i úvodu. [RealFaviconGenerator](https://realfavicongenerator.net/) · [Google Search Central](https://developers.google.com/search/docs/appearance/favicon-in-search)
- Metadata pro sdílení a doporučený poměr náhledu kolem 1,91 : 1. [Open Graph](https://ogp.me/) · [Meta](https://developers.facebook.com/documentation/sharing/webmasters/images) · [LinkedIn](https://www.linkedin.com/help/linkedin/answer/a525301)
- Úloha `HeadOutlet` a vykreslení metadat na serveru. [Microsoft Learn](https://learn.microsoft.com/en-us/aspnet/core/blazor/components/control-head-content?view=aspnetcore-10.0)
- Název webu ve strukturovaných datech úvodní stránky. [Google Search Central](https://developers.google.com/search/docs/appearance/site-names) · [Schema.org](https://schema.org/WebSite)
