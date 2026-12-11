# Státní složky — návrh webu

Referenční obrázky uložené v projektu: [desktop](Design_web.png) a [mobil](Design_mobile.png).

První implementační krok vytváří společný layout. Hledání, filtrování, autentizace, obsah článků a případné detaily se zapojí samostatně; jejich vizuální návrh neznamená hotovou funkcionalitu.

Úvodní stránka soustředí články o Policii ČR, hasičích a armádě. Z reference přebírá modrou horní lištu, oddělené tematické menu a zpravodajský rytmus. Vlevo v modré liště je bílý slovní název **Státní složky**. Hlavní článek má světlý panel a ostatní články oddělují jemné linky.

| Část | Desktop | Mobil |
|---|---|---|
| Horní lišta | Slovní logo vlevo. Vpravo bílé vyhledávací pole se světle modrým tlačítkem lupy, vedle něj volby Fulltext a Sémantické a na kraji ikona účtu. | Název a ikona účtu v prvním řádku, vyhledávací pole přes šířku ve druhém a režimy pod ním. |
| Kategorie | **Vše · Policie · Hasiči · Armáda**. Aktivní sekci označuje modré podtržení. | Stejné pořadí kategorií v jednom řádku. Na úzkém displeji lze řádek posunout vodorovně. |
| Články | První článek má výraznější nadpis na světle modrém pozadí. Další články mají rubriku a datum vlevo, nadpis a krátký úvod vpravo. | Obsah je v jednom sloupci. Rubrika a datum jsou nad titulkem. |
| Patička | Vlevo název webu, vpravo odkazy **O projektu**, **Kontakt** a **Soukromí**. | Název a odkazy jsou pod sebou. |

## Chování

- **Při scrollování** zůstává modrá lišta i řádek kategorií nahoře. Stejná hlavička a patička se používají na přehledu, v rubrikách, ve výsledcích i na detailu.
- **Vyhledávání** spouští lupa nebo Enter. Checkboxy měří 13 × 13 px. Kliknout lze na celý popisek, který má na mobilu výšku 44 px. Výchozí režim je **Fulltext**. **Sémantické** hledání lze zapnout samostatně nebo společně s fulltextem pro hybridní výsledky. Pokud uživatel odškrtne oba režimy, při odeslání se zobrazí výzva k výběru alespoň jednoho. Výsledky zachovají dotaz i zvolené režimy.
- **Účet** otevírá volně překrytý bílý panel pod ikonou člověka u pravého okraje lišty. Otevřený stav označuje světle modrá linka. Odhlášený uživatel vidí **Přihlásit se** a **Registrovat se**. Přihlášený vidí své zobrazované jméno a **Odhlásit se**. Menu jde zavřít klávesou Escape nebo kliknutím mimo.
- **Články** jsou textové. Na přehledu vede nadpis na detail s titulkem, rubrikou, datem a textem článku. Ukázkové titulky a texty v náhledech slouží jen k předvedení rozložení.

## Vizuální specifikace

- **Moderní responzivní vzhled.** Web musí být přehledný a použitelný na ultrawide a běžných desktopových monitorech, noteboocích, tabletech i mobilech. Rozložení se přizpůsobuje průběžně dostupné šířce, nikoli pouze dvěma rozměrům referenčních obrázků. Na širokých displejích zůstává čitelná maximální šířka obsahu; na menších displejích se prvky skládají a text zalamuje bez překrývání, ořezávání nebo nechtěného vodorovného posouvání celé stránky. Při implementaci ověřovat také mezilehlé šířky, orientaci tabletu a mobilu i zvětšení textu.

- **Barvy.** Vodorovný přechod horní lišty je vzorkovaný z dodaného screenshotu. Zleva doprava má body `#019CE1` (0 %), `#007FCB` (25 %), `#0062B5` (50 %), `#0045A2` (75 %) a `#00288C` (100 %). Pozadí stránky z téhož screenshotu je `#FCFBFE`. Hlavní text má odstín `#071534`.
- **Typografie.** Systémové bezpatkové písmo. Hlavní titulek má přibližně 47 px na desktopu a 30 px na mobilu. Titulky v seznamu mají 21 px a 18 px.
- **Rozměry.** Obsah je široký nejvýše 1 120 px. Na mobilu zůstává po stranách 20 px. Hlavička přechází do mobilního rozložení při šířce do 730 px. Aktivní prvky mají viditelný stav při ovládání klávesnicí.

Náhledy ukazují úvodní stránku v desktopovém a mobilním rozložení. Desktopový náhled zobrazuje otevřené menu odhlášeného uživatele. Mobilní náhled ukazuje běžný stav se zavřeným panelem.
