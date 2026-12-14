# Plán dokončení SEO pro Státní složky

Vychází z místního zadání `docs/PublicSafetyHub-SEO-2026.md`. Veřejné výpisy zůstanou na `/` a `/?kategorie=policie`, `/?kategorie=hasici`, `/?kategorie=armada`. Odkazy u článků povedou na původní zdroje.

## 1. Favicony

- Sdílený `PublicSafetyHub.Blazor/wwwroot/index.html` odkazuje na favicony v kořeni webu a na manifest s českým názvem. Barva motivu `#0062b5` odpovídá středu gradientu hlavičky.
- Ověř sestavení Hostu, dostupnost souborů z kořene a jejich MIME typy. Po nasazení zkontroluj světlou a tmavou kartu na veřejné adrese.

## 2. Náhled úvodní stránky

- Z dodaného `images/system/Preview.png` se publikuje JPEG `images/og-default.jpg` o rozměrech 1200 × 630 px. Host přidává popis, Open Graph a kartu pro X do původního HTML úvodu. Značky platí i při přidání měřicích parametrů. Výpisy kategorie, interní hledání a další routy dostanou odpovídající metadata v navazujícím kroku.
- Absolutní adresy pro sdílení používají `Seo:PublicOrigin`. Výchozí `https://publicsafetyhub.runasp.net` pochází ze zadání a lze ji přepsat přes `Seo__PublicOrigin`. Před nasazením potvrď cílovou veřejnou doménu. Při prvním měření nebylo z tohoto prostředí možné navázat spojení s uvedeným hostem.
- Ověř přítomnost metadat v původním HTML a veřejnou dostupnost obrázku. Po nasazení zkontroluj náhledy sdílení na veřejné adrese.

## 3. Výchozí měření a definice čtyř výpisů

- U každé adresy zaznamenej na cílovém hostu HTTP stav, přesměrování, `X-Robots-Tag`, titulek, canonical, H1, počet článků a odkazy kategorií. Porovnej původní HTML s načtenou stránkou v prohlížeči. Současný host vrací dokument z `index.html` a klient spouští aplikaci z `blazor.webassembly.js`. Původní HTML obsahuje stav „Načítání…“.
- Použij jednu sadu definic pro kategorie, názvy, H1 a popisy ze zadání. Zachovej parametry `kategorie`, `hledat` a `rezim` a existující chování historie. Ověř přímé otevření každé kategorie a návrat tlačítkem Zpět.

## 4. Serverové vykreslení a metadata všech výpisů

- V samostatné změně navrhni serverově vykreslený veřejný výpis nad existující aplikační službou. Ověř dopady na WASM, nasazení, přihlašování a veřejné routy. První odpověď musí obsahovat správný H1, seznam a funkční odkazy i bez JavaScriptu. Při aktivaci klienta převezmi veřejná data a rozliš prázdný výpis od výpadku zdroje.
- Přesuň metadata do společné serverově vykreslované hlavičky a zapoj `HeadOutlet` pro titulky komponent Blazoru. Dodej jeden titulek, popis a absolutní canonical pro každý ze čtyř indexovatelných výpisů. `og:url` použije shodnou adresu bez měřicích parametrů. Interní hledání označ `noindex` bez canonical a bez dotazu v metadatech. Přihlášení a registrace mají mít `noindex`, neplatná kategorie má vrátit 404 a potvrzené aliasy mají trvale přesměrovat.
- Ověř anonymní HTML a změny při přepínání kategorií, hledání a návratu v historii. Zkontroluj, že sdílený výstup neobsahuje personalizovaná data.

## 5. Obsah a strukturovaná data

- Prověř skutečné odkazy v navigaci, `aria-current`, viditelný fokus, H1 výpisu a strukturu karet. U zpráv použij `article`, titulek s odkazem, původní zdroj, dostupný perex a čas publikace. Doplň stručné vysvětlení nezávislého přehledu zdrojů.
- Vlož JSON-LD `WebSite` jen na úvod a sestav jeho adresy z `Seo:PublicOrigin`. Ověř parsovatelnost JSON, odkazů a datumů v původním HTML.

## 6. Sitemap, robots a ověření po nasazení

- Připrav statickou `sitemap.xml` se čtyřmi kanonickými URL a `robots.txt` s odkazem na ni. Prověř stávající pravidla pro roboty, přístup ke statickým souborům a oddělení testovacího prostředí od indexace.
- Ověř sestavením, kontrolou kódu a ruční kontrolou HTTP a navigace. Automatizaci odlož, dokud pravidla projektu dovolí přidávat testy. Pro případ návratu zachovej možnost nasadit předchozí artefakt i s jeho nastavením domény.
- Po nasazení zopakuj měření všech čtyř adres, zkontroluj náhled v nástrojích pro sdílení a odešli sitemapu v Google Search Console a Bing Webmaster Tools. Prověř strukturovaná data, Core Web Vitals a po 2–4 týdnech stav indexace.

## Podklady k prvnímu kroku

- Favicony a přístup robota k ikoně i úvodu. [RealFaviconGenerator](https://realfavicongenerator.net/) · [Google Search Central](https://developers.google.com/search/docs/appearance/favicon-in-search)
- Metadata pro sdílení a doporučený poměr náhledu kolem 1,91 : 1. [Open Graph](https://ogp.me/) · [Meta](https://developers.facebook.com/documentation/sharing/webmasters/images) · [LinkedIn](https://www.linkedin.com/help/linkedin/answer/a525301)
- Úloha `HeadOutlet` a vykreslení metadat na serveru. [Microsoft Learn](https://learn.microsoft.com/en-us/aspnet/core/blazor/components/control-head-content?view=aspnetcore-10.0)
