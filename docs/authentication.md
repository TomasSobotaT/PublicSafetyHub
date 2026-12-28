# Přihlašování do PublicSafetyHub

**Aktuální stav.** Host používá ASP.NET Core Identity pro uživatelské účty a OpenIddict 7.10.1 pro Authorization Code Flow s povinným PKCE **S256**. Blazor WebAssembly na stejném originu už má registraci, potvrzení e-mailu, přihlášení heslem i přes Google, návratovou stránku, menu, obnovu webové relace a odhlášení. Zapnutý je webový klient. Registrace nativního klienta je vypnutá a napojení mobilní aplikace se teprve plánuje.

**[Externí přihlášení](#externí-přihlášení-přes-google-a-facebook).** Přes Google se už lze přihlásit. Novým uživatelům s volnou ověřenou adresou Gmailu nebo Google Workspace se účet vytvoří automaticky. Zbývá dořešit ostatní adresy, propojení existujícího účtu a smazání účtu bez hesla. Facebook má připravenou konfiguraci. Microsoft a GitHub jsou možnosti dalšího rozšíření.

[Co zachovat a co doplnit](#co-zachovat-a-co-doplnit) · [Pravidla pro e-mail](#kdy-ověřit-e-mail) · [Propojení účtu](#propojení-a-smazání-účtu) · [Postup implementace](#postup-implementace) · [Další poskytovatelé](#další-poskytovatelé)

## Registrace klientů

`AuthOptions.Clients` obsahuje původní `public-safety-hub`, mobilní `public-safety-hub-mobile` a webový `public-safety-hub-web`. [Produkční konfigurace](../PublicSafetyHub.Host/appsettings.json) používá issuer `https://publicsafetyhub.runasp.net/` a webový callback `https://publicsafetyhub.runasp.net/authentication/login-callback`. [Vývojová konfigurace](../PublicSafetyHub.Host/appsettings.Development.json) oba údaje přepisuje pro origin `https://localhost:7102/`. ASP.NET Core slučuje pole podle indexu, proto v obou souborech zachovejte stejné pořadí klientů.

Následující příklad zachovává pořadí klientů a ukazuje i **budoucí zapnutí mobilu** s ilustrační adresou. Jde o výřez konfigurace s fiktivním webovým originem.

```json
{
  "AuthOptions": {
    "Issuer": "https://web.example.cz/",
    "Clients": [
      {
        "ClientId": "public-safety-hub",
        "Enabled": false,
        "RedirectUris": [],
        "Scopes": [ "openid", "roles", "offline_access", "public-safety-hub-api" ]
      },
      {
        "ClientId": "public-safety-hub-mobile",
        "Enabled": true,
        "RedirectUris": [ "cz.example.publicsafetyhub:/oauth2redirect" ],
        "Scopes": [ "openid", "roles", "offline_access", "public-safety-hub-api" ]
      },
      {
        "ClientId": "public-safety-hub-web",
        "Enabled": true,
        "RedirectUris": [ "https://web.example.cz/authentication/login-callback" ],
        "Scopes": [ "roles", "offline_access", "public-safety-hub-api" ]
      }
    ]
  }
}
```

Issuer musí být veřejný HTTPS origin bez další cesty, query, fragmentu a user information. Stabilní RSA privátní podpisový a 32bajtový šifrovací klíč nadále patří do user secrets nebo prostředí a musí být společné pro všechny instance. Výchozí životnosti zůstávají 15 minut a 14 dnů. Změna konfigurace vyžaduje restart.

Callbacky musí být přesné absolutní HTTPS adresy nebo nativní schémata s obrácenou doménou. HTTP, wildcardy, fragmenty a user information jsou odmítnuté. Pro MAUI zaregistrujte vlastní schéma také v OS; pokud aplikace má ověřené HTTPS app/universal links, upřednostněte je.

Inicializátor vytváří nebo aktualizuje konfigurované registrace na místě: přepíše public typ, callbacky, oprávnění i PKCE požadavek a odstraní původní password oprávnění. Zapnuté klienty opravňuje k authorization/token, authorization_code/refresh_token, response type code a příslušným scopes. Vypnutý klient má prázdná oprávnění a nemůže provést nové přihlášení ani výměnu tokenů. Pro vypnutí spravované registrace ji ponechte v konfiguraci s `Enabled=false`; pouhé odstranění položky nemaže jiné databázové registrace. Host i TokenService navíc vyžadují zapnutého konfigurovaného klienta.

V prostředí Development [DatabaseMigrationInitializer](../PublicSafetyHub.Host/BuilderExtensions/DatabaseServiceCollectionExtension.cs) při startu Hostu volá `MigrateAsync()`. Databázi nemaže. Pro jiné prostředí je potřeba aplikovat migrace v rámci nasazení. Při pouhém sestavení lze vypnout start vývojového kontejneru pomocí `-p:StartDevelopmentDatabase=false`.

Scope `public-safety-hub-api` je povinný a web vyžaduje také `offline_access` pro obnovu relace. Další scopes se řídí klientskou konfigurací. OpenIddict pro `openid` a `offline_access` nevyžaduje scope permissions. Aplikace proto kontroluje jejich konfigurovaný allowlist výslovně.

Blazor běží na stejném originu jako backend. Nativní aplikace při volání z vlastního HTTP klienta nepodléhá prohlížečovému CORS. Aplikace neregistruje CORS politiku ani CORS middleware. Přesné callbacky jsou povinné pro ověření návratové adresy OAuth.

## Přihlášení heslem a registrace

1. Při odeslání formuláře připraví [klientská AuthService](../PublicSafetyHub.Blazor/Services/AuthService.cs) náhodné `state` a `code_verifier`. Zavolá `GET /connect/authorize` s `client_id`, přesnou `redirect_uri`, `response_type=code`, scopes, `state`, `code_challenge` a `code_challenge_method=S256`. Při použití OIDC se zpracuje také `nonce`.
2. OpenIddict a serverová `AuthService` validují požadavek. Server uloží ověřené parametry pod náhodným 256bitovým ID nejvýše na pět minut a vrátí JSON `AuthorizationTransactionResponse` s `transactionId`. Při přihlášení si Blazor po úspěšném GET uloží `state`, `code_verifier` a `redirect_uri` do `sessionStorage` aktuální karty. Při registraci je neukládá.
3. Formulářový `POST` na `/connect/authorize` vyžaduje HTTPS, veřejný origin issueru, přesnou jednohodnotovou hlavičku `Origin` issueru, tělo `application/x-www-form-urlencoded` a platnou transakci. Pro přihlášení obsahuje přesně `transaction_id`, `intent=login`, `email`, `password`. Při registraci se použije `intent=register` a přidá se `confirm_password`. Jde o síťový formát těla, nikoli serverový HTML formulář. Chybějící, `null` i cizí Origin, query parametry, duplicitní pole nebo jakékoli další pole jsou odmítnuté. Limit těla je 16 KiB. Pravidla pro Origin se nevztahují na úvodní navigaci GET z klienta.
4. Transakce se atomicky spotřebuje před ověřením hesla. Middleware obnoví OpenIddictu původní protokolový formulář; klient, callback, scopes, state, nonce i PKCE se tak nemohou změnit. Heslo předá pouze aktuální controller akci, nikdy pokračovacímu OAuth požadavku, URL ani transakčnímu úložišti. OpenIddict celý obnovený požadavek znovu validuje.
5. U účtu bez místního hesla služba vrátí stejnou chybu jako u neplatných údajů, aniž by zvýšila počet neúspěšných pokusů. U účtu s heslem zavolá `CheckPasswordSignInAsync(..., lockoutOnFailure: true)`. Při neúspěchu služba vrátí `ApplicationResult` s chybou a Host ji převede na `ProblemDetails`. Blazor může přes `IToastService` zobrazit zprávu z odpovědi. Společná obsluha HTTP odpovědí rozpozná také jednotlivé validační chyby a popis chyby OpenIddictu. Když odpověď nemá zprávu, použije text „Došlo k chybě.“ Prázdná úspěšná odpověď, například výsledek odhlášení, se zpracuje jako úspěch. Před opakováním přihlášení si Blazor vyžádá novou transakci. Při úspěchu OpenIddict vydá kód a přesměruje na registrovanou návratovou adresu.

Nečíslované GET a POST na `/connect/authorize` v `AuthController` mají neutrální verzi, ostatní API používá verzi 1.0. [AuthService](../PublicSafetyHub.Application/Services/AuthService.cs) získá požadavek přes `IUserContext`, kontroluje klienta a scopes a dokončuje autorizaci. [AuthRegistrationService](../PublicSafetyHub.Application/Services/AuthRegistrationService.cs) zajišťuje místní registraci a potvrzení e-mailu. [AuthExternalService](../PublicSafetyHub.Application/Services/AuthExternalService.cs) vyhodnocuje externí identitu a řídí založení účtu bez hesla. Host zajišťuje kontroly HTTP, práci s cookies, přesměrování a převod aplikačních výsledků na HTTP odpovědi. Aplikační vrstva nepoužívá MVC typy.

Při úspěšném `intent=register` server vytvoří účet s `EmailConfirmed = false`, odešle potvrzovací e-mail a vrátí `200 OK` s prázdným tělem. Tím místní registrace končí. Autorizační kód vzniká až v samostatném přihlašovacím požadavku. Registrační údaje zůstávají v těle formuláře mimo uložené OAuth parametry.

### Povinné potvrzení e-mailu při registraci heslem

Host registruje token providery Identity a obsluhuje `GET /api/v1/auth/confirm-email?userId=…&confirmationCode=…`. Parametr `confirmationCode` obsahuje token Identity zakódovaný jako Base64URL z jeho UTF-8 bajtů. Identity ověří účel, platnost a vazbu tokenu na účet. Host přesměruje na `/login` s výsledným stavem pro toast.

1. Formulář `/register` odešle e-mail, heslo a potvrzení hesla v nové jednorázové transakci. Po uložení nepotvrzeného účtu `EmailService` vytvoří časově omezený odkaz z `AuthOptions:Issuer` a předá zprávu existujícímu SMTP odesílání. Po přijetí zprávy SMTP serverem stránka vyzve uživatele ke kontrole pošty. Při neúspěšném nebo nejasném odeslání vrátí Host HTTP 503 s kódem `email_confirmation_send_failed`. Účet zůstane uložený a stránka nabídne nové odeslání odkazu.
2. Po ověření správného hesla vrátí místní přihlášení nepotvrzenému účtu HTTP 403 s kódem `email_confirmation_required`. Blazor nabídne nové odeslání pro tuto adresu. Nabídku zobrazí také po návratu z neplatného potvrzovacího odkazu. Chybné heslo nabídku nevyvolá. Autorizační kód vznikne až po potvrzení adresy a novém přihlášení.
3. Po potvrzení adresy může uživatel zahájit nové přihlášení. Potvrzovací odkaz má vlastní token. Původní krátkodobá OAuth transakce byla spotřebována při odeslání registrace.

Při validační chybě server vrátí `ProblemDetails`. Při chybě `email_already_registered` formulář oznámí, že účet už existuje, a ponechá odkaz na přihlášení bez nabídky nového odeslání. Nový pokus o registraci vyžaduje novou transakci z GET. Kontrola obsazeného e-mailu zahrnuje i smazané účty. Při `intent=register` předá `AuthService` registraci metodě `AuthRegistrationService.RegisterUserAsync`.

Anonymní `POST /api/v1/auth/resend-confirmation` přijímá JSON s polem `email`. `AuthRegistrationService` během požadavku zavolá `EmailService` jen pro existující nepotvrzený, nesmazaný a neblokovaný účet, nejvýš jednou za pětiminutové okno na účet. Pokud SMTP zprávu nepřijme nebo přijetí nelze ověřit, endpoint vrátí HTTP 503 s kódem `email_confirmation_send_failed` a Blazor zobrazí chybu. Při přijetí zprávy nebo přeskočení pokusu vrací prázdné HTTP 200. Výsledek SMTP je i v logu. Chybný vstup vrací HTTP 400 a překročení limitu podle IP HTTP 429. Limit na účet je v paměti jedné instance Hostu a restartem se vynuluje.

Samotné ověření hesla proběhne bez Identity cookie. Ochranu POSTu proti CSRF zajišťuje přesný `Origin` a náhodná serverová transakce s krátkou platností a atomickým spotřebováním. Odpovědi mají `no-store` a zákaz vložení do rámce. Cookie webové relace vzniká až při výměně kódu webovým klientem.

Blazor odešle přihlašovací POST přes `fetch`. Při chybě ponechá uživatele ve formuláři. Při úspěchu ověří cílovou adresu a přejde na `/authentication/login-callback`. [LoginCallback.razor](../PublicSafetyHub.Blazor/Pages/LoginCallback.razor) předá kód a `state` klientské `AuthService`. Ta zkontroluje shodu pokusu, odstraní odpovídající záznam z `sessionStorage` a vymění kód za access token. Token uloží do paměti, prohlížeč přijme cookie webové relace a Blazor nahradí návratovou adresu v historii úvodní stránkou.

**Budoucí mobilní klient** vytvoří vlastní `state` a `code_verifier`, ponechá si je v aplikaci a otevře společnou stránku v systémovém prohlížeči. Stránka použije parametry mobilní autorizace. Mobil přijme kód na své registrované adrese, ověří `state` a sám kód vymění. Dnešní webová `AuthService` připravuje pouze webového klienta.

Pro S256 se `code_verifier` vytvoří jako Base64URL bez výplně z 32 kryptograficky náhodných bajtů. `code_challenge` je Base64URL bez výplně z výsledku SHA‑256 nad ASCII textem verifieru. Při zahájení autorizace klient posílá challenge, při výměně kódu původní verifier. [PKCE, RFC 7636](https://www.rfc-editor.org/rfc/rfc7636.html#section-4.1) · [Nativní přihlášení, RFC 8252](https://www.rfc-editor.org/rfc/rfc8252.html#section-6)

`prompt=none` vrací `login_required`. `prompt=login` i další nová interaktivní autorizace vyžadují nové ověření uživatele. Refresh probíhá bez interakce.

Úložiště má limit 4096 transakcí na instanci, expirované položky čistí při vytváření dalších a při zaplnění vrátí 503. Restart zneplatní rozpracované pokusy. Při více instancích musí přípravný GET i přihlašovací POST pracovat se stejnou transakcí. Pro distribuovaný provoz lze použít sdílené úložiště s atomickým spotřebováním. Cookie webové relace vzniká až po výměně kódu, tedy po dokončení této transakce.

Za proxy nastavte důvěryhodné forwarded headers před routováním: aplikace musí vidět veřejné HTTPS schéma/Host a skutečnou IP pro limiter. Nedůvěřujte libovolným forwarded hlavičkám. Na proxy i v telemetrii vypněte logování těl login/token požadavků a redigujte kódy, verifier, hesla i tokeny. Aplikace přihlašovací údaje neloguje.

## Tokeny a API

Obě adresy token endpointu zůstávají: POST `/api/v1/auth/token` a `/api/v1.0/auth/token`; discovery publikuje první. Pro výměnu kódu odešle klient `grant_type=authorization_code`, `client_id`, `code`, původní `redirect_uri` a `code_verifier`. OpenIddict kontroluje binding klienta, callback, PKCE, platnost a jednorázovost kódu. `password` grant a `plain` challenge nejsou podporované.

`TokenService` přebírá autentizovaný principal kódu/refresh tokenu ze serverového schématu. Zachovává protokolový kontext včetně nonce, přes `AuthService.RefreshAsync` ověřuje relaci, účet, blokaci, uzamčení a security stamp a obnovuje role z databáze. Stamp se nedostává do veřejných claims. Application vrací `TokenExchangeResult`; Host provádí `SignIn`/`Forbid`.

Refresh token se vydává při udělení `offline_access`. Budoucí mobilní klient ho uloží do zabezpečeného úložiště zařízení a bude obnovovat přes token endpoint s `grant_type=refresh_token`, `client_id`, `refresh_token` a případně užším `scope`. Nový refresh token nahradí předchozí. Bez scope se zachová původní množina. Rozšíření scopes je odmítnuté a platí i aktuální allowlist klienta. Rotace OpenIddict je zapnutá a reuse leeway je nula.

Při webové výměně odebere Host refresh token z odpovědi, ochrání ho pomocí ASP.NET Core Data Protection a uloží k webové relaci v PostgreSQL. Prohlížeč dostane access token a stejný náhodný identifikátor relace ve [dvou cookies](../PublicSafetyHub.Host/Auth/WebSessionHttpHelper.cs) s různými názvy a cestami `/api/v1/auth/web` a `/api/v1.0/auth/web`. Obě mají `HttpOnly`, `Secure` a `SameSite=Strict`. Při odhlášení se odstraní obě.

Blazor volá `POST /api/v1/auth/web/refresh` s prázdným formulářovým tělem. Host zkontroluje `Origin`. Bez cookie vrátí HTTP 204. U platné relace použije serverový refresh token a při úspěchu uloží jeho novou hodnotu. Transakce nad relací koordinuje souběžnou obnovu a odhlášení.

**Data Protection na MonsterASP.** Před nasazením do `Production` nahraj soubor `dataprotection.pfx` s privátním RSA klíčem do `/private/certs` vedle `/wwwroot`. V administraci webu v části Scripting → Environment variables nastav `DataProtection__CertificatePassword` a restartuj aplikaci. Heslo v `appsettings.json` zůstává prázdné. Bez přístupného PFX se správným heslem se produkční Host nespustí. Vývojové prostředí používá výchozí nastavení ASP.NET Core. [Pokyny hostingu](https://help.monsterasp.net/websites/configuration/data-protection-keys)

Zachovej název aplikace `PublicSafetyHub` a obsah `/private/keys`. Certifikát chrání nově vytvářené klíče. [Dříve uložené klíče se zpětně nezašifrují](https://learn.microsoft.com/aspnet/core/security/data-protection/implementation/key-immutability?view=aspnetcore-10.0) a mohou být dál potřeba pro platné relace. Zálohuj klíče i PFX a heslo ulož odděleně. Před výměnou certifikátu zajisti možnost číst starší klíče původním certifikátem.

Chráněné API má jedinou politiku `ApiAccess` s explicitním validačním schématem OpenIddict, audience a scope `public-safety-hub-api`. Token se získává jen z `Authorization: Bearer ...`; cookie, query ani body ho nenahradí. Veřejné články a registrace zůstávají anonymní. Access token patří do API, ID token identifikuje uživatele klientovi a refresh token patří pouze na token endpoint.

`POST /api/v1/auth/logout` pod platným access tokenem odvolá autorizaci i všechny tokeny dané relace. `DELETE /api/v1/auth/delete-user` dnes vyžaduje platný Bearer token a ověření místního hesla. Po úspěchu účet označí jako smazaný, odvolá všechny relace a tokeny uživatele a změní security stamp. API nadále kontroluje záznamy tokenů i autorizací, takže platná JWT signatura po revokaci nestačí.

`POST /api/v1/auth/web/logout` používá cookie webové relace a vyžaduje stejný HTTPS origin jako přihlášení. Po odvolání autorizace a jejích tokenů vrací HTTP 200 s prázdným tělem a smaže cookie. Stejně skončí opakované odhlášení bez platné relace. Při souběžné změně autorizace, která znemožní odvolání, vrátí HTTP 409 a prohlížeč může odhlášení zopakovat se stejnou cookie.

## Role v Blazor WASM

Web má nakonfigurované scopes `roles offline_access public-safety-hub-api`. `WebAuthenticationStateService` čte přímo access token z paměti `AuthService`. Claim `sub` mapuje na identifikátor uživatele, `name` na uživatelské jméno a každou hodnotu `role` na samostatný role claim.

Uživatel s rolemi `PowerUser` a `Admin` splní obě kontroly `IsInRole`. Provider při změně tokenu upozorní `AuthorizeView` na nový stav. Komponenty role používají pro zobrazení webu. Server autorizuje operace z ověřeného access tokenu.

## Instalovatelný web

PWA bude samostatný frontendový krok na stejném originu. Zachová webové přihlášení a obnovu pomocí cookie. Service worker nesmí ukládat odpovědi autentizačních ani chráněných API endpointů do cache. Přihlášení v nativní aplikaci používá systémový prohlížeč a její vlastní registrovanou návratovou adresu i po zpřístupnění PWA. [Dokumentace Blazor PWA](https://learn.microsoft.com/aspnet/core/blazor/progressive-web-app/?view=aspnetcore-10.0)

## Provozní ověření současného přihlášení

Následující scénáře slouží k ruční kontrole při nasazení. Samotné sestavení jejich výsledek neprokazuje. Scénáře pro mobil se použijí až po jeho zapojení.

- Discovery `/.well-known/openid-configuration`: authorization endpoint `/connect/authorize`, kanonický token endpoint `/api/v1/auth/token`, granty authorization_code/refresh_token, response type code, scopes openid/roles/offline_access/API a pouze S256 v `code_challenge_methods_supported`; žádný password grant. Metadata tvoří standardní OpenIddict handlery ze server options.
- Ve webovém klientovi ověřit návrat s platným `state`, výměnu kódu, nastavení webové cookie, obnovu relace po načtení stránky a odhlášení. Na mobilu ověřit systémový prohlížeč, návrat do nativní aplikace, výměnu kódu a obnovu vlastním refresh tokenem.
- Ověřit přípravu autorizační transakce, odeslání formuláře, chybné či neshodné heslo a obsazený e-mail. U opakovaného pokusu ověřit nové transakční ID a odmítnutí starého.
- Ověřit odmítnutí přihlášení nepotvrzenému účtu, odmítnutí neplatného nebo vypršelého odkazu a úspěšné přihlášení po potvrzení adresy.
- Zamítnout chybějící/plain challenge, chybný verifier, opakovaný kód, jiného klienta/callback, expirovanou nebo souběžně použitou transakci, podvržená OAuth pole/query a chybějící/null/cizí Origin. Neplatný klient/callback nesmí získat interaktivní transakci.
- Ověřit zobrazení pro dvě role `PowerUser` a `Admin`, jednu roli i účet bez rolí. Zkontrolovat nepřítomnost security stampu v ID a access tokenu.
- Ověřit API s Bearer tokenem a odmítnutí cookie samotné i tokenu v query/body. Po Logout musí selhat API i refresh odvolané relace, jiná relace zůstane platná; po DeleteUser selžou všechny. Smazaný, blokovaný či zamčený účet nesmí dostat nové tokeny.
- Inicializátor spustit opakovaně nad existující DB, změnit callback/scopes a vypnout klienta. Ověřit aktualizaci stejného záznamu bez resetu DB. Na společném originu ověřit discovery, webovou výměnu kódu a přístup k chráněnému API přes Bearer.

Reference: [PKCE](https://documentation.openiddict.com/configuration/proof-key-for-code-exchange), [oprávnění aplikací](https://documentation.openiddict.com/configuration/application-permissions), [claim destinations](https://documentation.openiddict.com/configuration/claim-destinations).

## Správa uživatelů

[UsersController](../PublicSafetyHub.Host/Controllers/UsersController.cs) vyžaduje politiku `ApiAccess` a roli `Admin`. Pomocné typy OpenIddict jsou v `PublicSafetyHub.Base/OpenIddictAuth`. Konfigurační sekce se dál jmenuje `AuthOptions`.

| Operace | Výsledek |
| --- | --- |
| `GET /api/v1/admin/users` | `FilteredRequest<UserFilter>` filtruje část e-mailu bez rozlišení velikosti písmen přes `SearchValue` a stav přes `IsBlocked`. Podporuje stránkování a řazení podle `Id`, `Email`, `CreatedAt`, `UpdatedAt` a `IsBlocked`. Vrací jen modely `User` bez smazaných účtů a interních údajů Identity. |
| `PUT /api/v1/admin/users/{id}/blocked` | Tělo `{"isBlocked":true}` účet zablokuje, hodnota `false` jej odblokuje. |
| `DELETE /api/v1/admin/users/{id}` | Označí účet jako smazaný. |

Změny vrací HTTP 200 při úspěchu, 404 pro chybějící či smazaný účet a 400 pro neplatný vstup. Správce nemůže zablokovat ani smazat vlastní účet. Při blokaci a smazání se v jedné transakci změní security stamp a odvolají všechny autorizace a tokeny. Odblokování zrušené relace neobnoví.

## Externí přihlášení přes Google a Facebook

**Webové přihlášení.** Na `/login` se vždy zobrazuje tlačítko „Pokračovat přes Google“. Webová relace a oprávnění se řídí stejnými pravidly jako při přihlášení heslem. Přihlášení heslem funguje i bez nastavení Googlu. Pro Facebook je zatím připravená pouze konfigurace.

**Ověřené adresy Gmailu a Google Workspace.** Při prvním přihlášení s dosud volnou adresou vznikne místní účet bez hesla a vazba na Google přímo v callbacku. Uživatel už nemusí registraci potvrzovat. PublicSafetyHub neposílá e-mail a pokračuje rovnou v přihlášení. Při dalších návštěvách rozhoduje uložená vazba na Google. [Pravidla pro ostatní adresy](#kdy-ověřit-e-mail) se použijí jen při zakládání účtu.

### Poskytovatelé a návratové adresy

Host vystupuje vůči Googlu jako důvěrný klient. Blazor zůstává veřejným klientem OpenIddict s PKCE S256. Přihlašovací údaje poskytovatelů patří do konfigurace Hostu mimo `AuthOptions.Clients`. V Blazoru není potřeba SDK poskytovatele.

| Poskytovatel | Handler v Hostu | Vývojová adresa pro registraci u poskytovatele | Produkční adresa pro registraci u poskytovatele |
| --- | --- | --- | --- |
| [Google](https://developers.google.com/identity/openid-connect/openid-connect) | `AddOpenIdConnect("Google", …)` | `https://localhost:7102/signin-google` | `https://publicsafetyhub.runasp.net/signin-google` |
| [Facebook](https://learn.microsoft.com/aspnet/core/security/authentication/social/facebook-logins?view=aspnetcore-10.0) | Plánovaný `AddFacebook()` | `https://localhost:7102/signin-facebook` | `https://publicsafetyhub.runasp.net/signin-facebook` |

Při změně veřejného originu aktualizujte také registrace u poskytovatelů. V Google Cloud vytvořte webového OAuth klienta. Při budoucím zapojení Facebooku nastavte v Meta Facebook Login, přesné povolené návratové adresy a oprávnění `email`. I při správném nastavení může e-mail chybět. Žádejte jen údaje potřebné pro přihlášení.

| Nastavení Hostu | Uložení |
| --- | --- |
| `GoogleAuthOptions:ClientId`, `GoogleAuthOptions:ClientSecret` | Prázdné v `appsettings.json`, hodnoty patří do User Secrets projektu Host ve vývoji a do tajného nastavení prostředí při nasazení. |
| `FacebookAuthOptions:AppId`, `FacebookAuthOptions:AppSecret` | Stejně jako u Googlu. V proměnných prostředí se dvojtečka zapisuje jako `__`. |

Host zaregistruje schéma `Google` jen při vyplnění obou hodnot `ClientId` a `ClientSecret`. Při nasazení je lze předat Hostu jako proměnné prostředí `GoogleAuthOptions__ClientId` a `GoogleAuthOptions__ClientSecret`. Server při zahájení přihlášení kontroluje konfiguraci a přijímá pouze `provider=Google`. Pokud některý údaj chybí, uživatel se po kliknutí vrátí na přihlášení s chybovou zprávou.

- **Google přes OpenID Connect.** V [OIDC handleru ASP.NET Core](https://learn.microsoft.com/aspnet/core/security/authentication/configure-oidc-web-authentication?view=aspnetcore-10.0) je nastaveno `Authority = https://accounts.google.com`, `CallbackPath = /signin-google`, `ResponseType = code`, `ResponseMode = query`, `UsePkce = true`, `MapInboundClaims = false` a scopes `openid email`. Ověření podpisu, vydavatele, publika, platnosti, korelace a `nonce` zajišťuje handler. Host z ověřeného ID tokenu čte `sub`, `email`, `email_verified` a `hd`. Tuto variantu volíme kvůli rozhodování o vlastnictví adresy. Samotné `AddGoogle()` používá [OAuth handler](https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.authentication.google.googlehandler?view=aspnetcore-10.0) a takovou validaci ID tokenu nezajišťuje.
- **Plánované přihlášení přes Facebook a OAuth 2.0.** [FacebookHandler](https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.authentication.facebook.facebookhandler?view=aspnetcore-10.0) ověří stav a korelaci, na serveru vymění kód a načte profil. Použít jeho mapování `id` na `ClaimTypes.NameIdentifier`. Facebooku nepřisuzovat kontroly OIDC `nonce` ani ID tokenu.

### Průběh přihlášení k propojenému účtu

```text
Blazor /login → GET /connect/authorize → jednorázové transaction_id
              → POST /api/v1/auth/external/start → Google
              → /signin-google                                       (middleware Hostu)
              → /api/v1/auth/external/callback?flow=…                (ověření účtu)
              → /connect/authorize?resume=…                          (vydání kódu)
              → /authentication/login-callback?code=…&state=…        (Blazor)
              → POST /api/v1/auth/token → webová relace
```

1. **Příprava.** Klientská `AuthService` znovu použije `PrepareWebAuthorizationAsync(storePendingLogin: true)`. Pro každé kliknutí vznikne nový pokus. Blazor uchová `state`, `code_verifier` a `redirect_uri` v aktuální kartě. Verifier se použije až při výměně kódu PublicSafetyHub.
2. **Odchod ze stránky.** Samostatný HTML formulář odešle na `POST /api/v1/auth/external/start` přesně jednu hodnotu `transaction_id` a jednu `provider`. Prohlížeč následuje přesměrování v téže kartě. Host vyžaduje HTTPS, přesný origin issueru a jedinou shodnou hlavičku `Origin`, `application/x-www-form-urlencoded`, limit 16 KiB a prázdnou query. Odmítne další pole včetně `returnUrl`, hesla a OAuth parametrů. Běžný `fetch` pro heslo zůstává beze změny. Při chybě odeslaného formuláře vrátí Host prohlížeč na `/login?external_error=external_failed`, kde Blazor zobrazí přeloženou zprávu. Přímé požadavky API dostávají při chybě `ProblemDetails` s příslušným HTTP stavem.
3. **Zahájení u poskytovatele.** Host atomicky spotřebuje původní `transaction_id`. Z ověřených parametrů vytvoří serverový záznam `tx` s účelem přihlášení, vybraným poskytovatelem, náhodným označením pokusu `flow` a platností nejvýše pět minut. Do chráněných `AuthenticationProperties.Items` uloží odkaz na `tx`, označení `flow` a poskytovatele. Pro `Challenge` sestaví pouze interní `RedirectUri` na pevné cestě `/api/v1/auth/external/callback` s vlastním `flow`. Middleware spravuje vlastní `state` a korelační cookie. Google má navíc vlastní `nonce` a PKCE. Tyto hodnoty jsou oddělené od pokusu Blazoru vůči OpenIddict.
4. **Návrat k Hostu.** Cestu `/signin-google` obslouží OIDC handler Googlu. Po úspěchu uloží ověřenou identitu a vlastnosti do krátkodobé cookie `Identity.External` a přesměruje na interní callback. Kód poskytovatele tím splnil svůj účel. Do Blazoru se nepředává.
5. **Kontrola účtu.** `GET /api/v1/auth/external/callback?flow=…` výslovně načte externí cookie. Host ověří schéma při přijetí identity. V callbacku zkontroluje shodu `flow` s cookie a předá `ExternalCallbackData` službě `AuthExternalService`. Ta vyhledá účet podle dvojice `(Google, sub)` a při změně fáze ověří příslušnost k uloženému pokusu. U povoleného propojeného účtu atomicky změní stav z „čeká na poskytovatele“ na „připraveno k autorizaci“ a uloží místní ID a security stamp. Opakování přechodu selže. Následuje interní přesměrování na `/connect/authorize?resume=<flow>`.
6. **Dokončení autorizace.** Před `UseAuthentication()` rozšířený [AuthorizationLoginMiddleware](../PublicSafetyHub.Host/Middlewares/AuthorizationLoginMiddleware.cs) rozezná GET s jediným parametrem `resume`. Vyžaduje stejnou externí cookie, shodu pokusu a připravený stav. Přes `AuthExternalTransactionService.TryResumeExternalAuthorization` ověří poskytovatele a atomicky spotřebuje `tx`, odstraní dočasnou cookie a nahradí celou query původními uloženými OAuth parametry. Údaj o ověřeném uživateli předá pouze v kontextu aktuálního požadavku. Samotné `flow` z URL k přihlášení nestačí.
7. **Vydání kódu.** OpenIddict znovu validuje obnovený požadavek. Metoda `AuthService.PrepareAuthorizationAsync` rozliší serverem ověřené pokračování od úvodního GET, který dále vrací JSON. Znovu zkontroluje klienta, scopes, účet, security stamp i přesnou vazbu `(LoginProvider, ProviderKey)`. Vytvoří stejný místní principal a autorizaci jako po ověření hesla. Teprve tady Host vrátí `SignIn` ve schématu serveru OpenIddict. [Host](../PublicSafetyHub.Host/BuilderExtensions/AuthServiceCollectionExtension.cs) má pro vydání kódu registrovaný pouze `/connect/authorize`. [OpenIddict](https://documentation.openiddict.com/integrations/aspnet-core) na interním callbacku kód nevydá.
8. **Webová relace.** OpenIddict vrátí vlastní kód a původní `state` na ověřenou `redirect_uri`. Blazor provede stávající kontrolu `state` a výměnu s PKCE. Až zde vzniká webová relace. Role, lokální `sub`, security stamp i odvolání relace se řídí pravidly PublicSafetyHub.

### Kdo drží stav a kdy ho spotřebuje

| Údaj | Kdo ho drží | Kdy končí |
| --- | --- | --- |
| Webové `state`, `code_verifier`, `redirect_uri` | Blazor v `sessionStorage` aktuální karty | Při zpracování odpovídajícího návratu, zrušení nebo vypršení. |
| Původní `transaction_id` | Host v `AuthTransactionService` | Jednou při startu externího přihlášení nebo při místním POST. |
| Externí `state`, korelační cookie a u Googlu také `nonce` a vlastní PKCE | Handler poskytovatele v ASP.NET Core | Při návratu na příslušnou `/signin-…` cestu. |
| `tx` a jeho veřejné označení `flow` | `AuthExternalTransactionService` v paměti Hostu, prohlížeč přenáší chráněný odkaz a označení | Každou fázi lze dokončit jen jednou. Pokus končí obnovením autorizace, ukončením nebo expirací. Lhůta se neprodlužuje. |
| Dočasná cookie `Identity.External` | Prohlížeč, výslovně ji čte Host | Po předání do autorizace nebo při ukončení pokusu. Sama neotevírá API. |
| Kód PublicSafetyHub | Blazor ho předá token endpointu | Jedna výměna s vlastním verifierem. [Obnova a odhlášení](#tokeny-a-api) zůstávají stejné. |

Host registruje dočasnou cookie přes [AddExternalCookie](https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.identity.identitycookieauthenticationbuilderextensions.addexternalcookie?view=aspnetcore-10.0). Google používá `SignInScheme = IdentityConstants.ExternalScheme` a `SaveTokens = false`. Cookie má `HttpOnly`, `Secure`, `SameSite=Lax`, cestu `/` a platnost pět minut bez prodlužování. Korelační cookie spravuje handler samostatně. Výchozí schéma API zůstává OpenIddict Validation. Webové cookies s `SameSite=Strict` se nemění.

### První návštěva a propojení účtu

[UserRepository.GetUserByExternalLoginAsync](../PublicSafetyHub.Data/Repositories/UserRepository.cs) vyhledá účet včetně smazaných podle dvojice `(Google, sub)` z ověřeného ID tokenu. [Model Identity](../PublicSafetyHub.Data/Migrations/PublicSafetyHubDbContextModelSnapshot.cs) má pro `AspNetUserLogins` klíč `(LoginProvider, ProviderKey)`. Schéma určuje server. Chybějící identifikátor ukončí pokus. Lokální `sub` v tokenech PublicSafetyHub je vždy `UserEntity.Id`.

| Situace | Výsledek |
| --- | --- |
| Vazba existuje a místní účet je aktivní s potvrzeným e-mailem | Pokračovat v autorizaci. Změněný nebo chybějící e-mail v profilu nepřepisuje lokální adresu. |
| Účet je smazaný, blokovaný, uzamčený nebo nemá potvrzenou adresu | Přihlášení skončí obecnou chybou. Kód ani náhradní účet nevzniknou. |
| Vazba chybí a e-mail už patří místnímu účtu | Dnes automatická registrace skončí obecnou chybou. Podle [rozhodnutí pro krok 12](#propojení-a-smazání-účtu) má uživatel po přihlášení původním způsobem rovnou dostat nabídku propojení. |
| Vazba chybí a adresa je volná | U ověřené adresy Gmailu nebo Google Workspace vznikne účet automaticky. U dalších adres web nabídne registraci e-mailem a heslem. |
| Google nepředal e-mail | Automatická registrace není možná. Web nabídne místní registraci. Adresa je v [datovém modelu](../PublicSafetyHub.Data/Configurations/UserConfiguration.cs) povinná a jedinečná. |
| Vazba patří jinému účtu nebo je rezervovaná smazaným účtem | Operaci odmítnout. Vazbu nepřesouvat. Při kontrole obsazenosti zahrnout v repository i smazané účty a jejich vazby. |

### Kdy ověřit e-mail

Nejprve vyhledat existující vazbu. Tato tabulka platí výhradně pro **nový účet s volnou adresou**. Při přihlášení k již propojenému aktivnímu účtu se žádný e-mail neposílá.

| Zdroj adresy | Co musí Host ověřit | Postup pro nový účet |
| --- | --- | --- |
| Gmail | Platný Google ID token obsahuje adresu s přesnou doménou `gmail.com` a `email_verified = true`. | Přijmout adresu bez dalšího ověřování. |
| Google Workspace | Platný Google ID token obsahuje e-mail, `email_verified = true` a neprázdný claim `hd`. | Přijmout adresu bez dalšího ověřování. |
| Google účet s cizí schránkou, například `@seznam.cz` | Google nespravuje schránku. Samotné `email_verified = true` bez `hd` zde nestačí. | Dnes pouze místní registrace. V [kroku 11](#jednorázové-ověření-e-mailu-při-registraci) doplnit ověření adresy bez hesla. |
| Chybějící, ručně doplněná nebo změněná adresa, případně adresa z Facebooku | Uživatel musí prokázat přístup k dané schránce. | Nechat doplnit nebo upravit adresu a před založením účtu ji jednorázově ověřit. |

[Google popisuje, kdy ručí za vlastnictví adresy](https://developers.google.com/identity/gsi/web/guides/verify-google-id-token). Výjimka platí jen pro adresu převzatou přímo z ověřeného tokenu. Host nesmí převzít příznak ověření, `hd` ani klíč identity z formuláře. Neplatný token znamená konec pokusu. **Ani ověřená adresa neopravňuje k automatickému propojení existujícího účtu.**

### Dokončení registrace bez hesla

1. **Důvěryhodná adresa.** Pokud je adresa Gmailu nebo Google Workspace ověřená a volná, zavolá `AuthExternalService` přímo z callbacku `TryBeginAccountCreation`. Jen platný pokus ve fázi `WaitingForProvider` může přejít do `CreatingAccount`. Opakované zpracování téhož pokusu další účet nezaloží.
2. **Uložení účtu.** Služba znovu ověří dostupnost adresy i vazby včetně smazaných účtů. Nastaví `UserName = Email`, `EmailConfirmed = true`, `CreatedAt = DateTime.UtcNow` a `UpdatedAt = null`. V jedné transakci `IUnitOfWork` zavolá `UserManager.CreateAsync(user)` bez hesla a [AddLoginAsync](https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.identity.usermanager-1.addloginasync?view=aspnetcore-10.0). Po potvrzení transakce přepne `TryFinishAccountCreation` pokus do `ReadyToAuthorize`. Následuje [obnovení autorizace](#průběh-přihlášení-k-propojenému-účtu). Role se od Googlu nepřebírají.
3. **Jiná nebo chybějící adresa.** Host uloží identitu k pokusu ve fázi `WaitingForRegistrationConsent` a přesměruje na `/register/external?flow=…`. Po kontrole cookie, `flow` a fáze vrátí `GET /api/v1/auth/external/registration?flow=…` poskytovatele, případný e-mail a příznak `emailVerificationRequired`. E-mail se do URL nepřidává. Pokud je nutné další ověření, Blazor nabídne místní registraci nebo návrat na přihlášení. Ani přímý `POST /api/v1/auth/external/register` s jinou či neověřenou adresou účet nezaloží.
4. **Zrušení.** Obě volby odešlou formulářový `POST /api/v1/auth/external/cancel` s polem `flow`. Host ověří origin, cookie a fázi. Zruší pouze odpovídající čekající pokus a odstraní jeho cookie. Blazor smaže rozpracovanou autorizaci v aktuální kartě a otevře `/register` nebo `/login`. Při neshodě nebo expiraci vrátí Host HTTP 400 a ponechá cookie jiné karty beze změny.

### Jednorázové ověření e-mailu při registraci

**Rozhodnuto pro krok 11.** Pokud poskytovatel nedoloží vlastnictví adresy, uživatel ji při zakládání účtu doplní nebo upraví a jednorázově potvrdí. Heslo si vytvářet nemusí. Pokud adresa již patří existujícímu účtu, pokračovat [propojením v kroku 12](#propojení-a-smazání-účtu). Potvrzení schránky samo o sobě k propojení nestačí.

**Návrh ověření šestimístným kódem (OTP).** Ukončit původní autorizaci a založit samostatný časově omezený pokus (15 minut) identifikovaný náhodným `confirmationId` bez závislosti na potvrzovací cookie. Uchovávat externí identitu, normalizovanou adresu, SHA-256 otisk kódu a počet zbývajících pokusů (5 pokusů). Přes `EmailService` poslat šestimístný kód. Uživatel se vrátí do původního formuláře na webu, v PWA nebo v budoucí mobilní aplikaci a kód zadá. POST s `confirmationId` a šestimístným kódem jednorázově ověří kód, znovu zkontroluje obsazenost adresy i externí identity a založí účet s vazbou v jedné transakci. Po dokončení nabídnout nové přihlášení. Kód nevyžaduje stejný prohlížeč ani potvrzovací GET endpoint. Samostatný limit odesílání e-mailů se nevede; chrání globální limit autentizačních požadavků 30/min na IP a nutnost předchozího ověření u poskytovatele. Stávající odkaz pro registraci heslem vyžaduje už uloženého uživatele a zůstává samostatný.

### Návrat po delší době

Vypršení webové relace ani odhlášení z PublicSafetyHub nemaže uloženou vazbu v `AspNetUserLogins`. Pro plánované přihlášení přes Facebook platí stejný postup jako pro Google.

- **Facebook už je propojený.** Po úspěšném ověření stejného účtu u Facebooku Host vyhledá vazbu podle poskytovatele a jeho ID. Pokud je místní účet aktivní a má potvrzenou adresu, přihlásí uživatele i po měsících bez dalšího potvrzovacího e-mailu. Změna nebo absence adresy v profilu Facebooku vazbu nemění.
- **Facebook uživatel zkouší poprvé.** Pokud se dříve registroval heslem nebo přes Google, nabídnout přihlášení původním způsobem a výslovné propojení podle kroku 12. Pokud Facebook vrátí jinou adresu nebo žádnou, aplikace podle ní původní účet nepozná. Doporučením je nabídnout před vytvořením účtu volbu „Už mám účet“. Uživatel se přihlásí původním způsobem a z přihlášeného účtu zahájí nové propojení s Facebookem.

### Propojení a smazání účtu

**Rozhodnuto pro krok 12 – nabídnout propojení hned po původním přihlášení.** Pokud už adresa patří místnímu účtu, uživatel se přihlásí dosavadním způsobem a rovnou dostane možnost potvrdit propojení. Nemusí ho hledat v nastavení. Samotná shoda e-mailu ani úspěšné přihlášení vazbu nevytvoří. Tento postup zatím v aplikaci chybí.

1. **Návrat na přihlášení.** Pokud novou externí identitu nelze zaregistrovat kvůli obsazené adrese, nabídnout přihlášení dosavadním způsobem. Před ověřením uživatele neprozrazovat stav účtu ani jeho přihlašovací metody. Záměr propojit uchovat krátce na serveru, svázat s prohlížečem a oddělit od běžné autorizace.
2. **Ověření původního účtu.** Vyžádat nové přihlášení heslem nebo již propojenou službou. Samotná obnova relace nestačí. Host ověří, že přihlášený uživatel je vlastníkem dotčeného místního účtu. Při přihlášení k jinému účtu nabídku nezobrazí a záměr zruší.
3. **Okamžitá nabídka.** Zobrazit místní účet i externí identitu a volby „Propojit Google“ a „Přeskočit“. Název služby přizpůsobit poskytovateli. Při přeskočení ponechat původní přihlášení a odstranit rozpracované propojení.
4. **Potvrzení a uložení.** Chráněná akce přes `ApiAccess` ověří jednorázový pokus s účelem `ExternalLink`, místní ID, aktuální relaci, security stamp, poskytovatele a klíč ověřené externí identity. Při expiraci vyžádat nové ověření. Po výslovném potvrzení znovu zkontrolovat dostupnost vazby včetně smazaných účtů a zavolat `AddLoginAsync`. Zachovat místní `sub`, role i historii. Propojení nevydává další přihlašovací kód.

**Zvažovaná varianta pro běžné účty.** Ověření původního účtu by mohl zajistit jednorázový přihlašovací odkaz na adresu už dříve potvrzenou v PublicSafetyHub. Tím by přístup ke schránce stačil k přidání dalšího způsobu přihlášení. Odkaz musí mít vlastní účel, krátkou platnost a vazbu na původní prohlížeč i konkrétní pokus. Samotné otevření odkazu účty nepropojí. Po ověření uživatel propojení výslovně potvrdí. Pro administrátory zachovat ověření původním způsobem.

**Krok 13 – smazání účtu bez hesla.** Dnes smazání vlastního účtu vyžaduje místní heslo. Pro účet bez něj vyžádat nové ověření již propojenou identitou. Výsledek musí odpovídat uživateli, relaci a účelu smazání. Tiché obnovení relace samo nestačí. Pokud poskytovatel nedoloží čerstvé ověření, vyžádat potvrzení odkazem na místní e-mail. Až výslovné potvrzení přes chráněný `DELETE /api/v1/auth/delete-user` spotřebuje krátkodobý důkaz a provede stávající smazání, změnu stampu a zrušení relací. Samotný callback nesmí účet smazat. U účtu s heslem zůstává současná kontrola hesla.

### První heslo po externí registraci

Účet vytvořený přes Google dnes vzniká bez místního hesla. [AuthService.LoginAsync](../PublicSafetyHub.Application/Services/AuthService.cs) přihlášení e-mailem a heslem v takovém případě odmítne. Propojení další služby samo heslo nevytvoří. Pokud už uživatel heslo má, po propojení mu zůstane.

**Návrh pro nastavení vlastního účtu.** Kdo chce vedle externího přihlášení používat také e-mail a heslo, zvolí „Můj účet → Zabezpečení → Nastavit heslo“. Heslo si nastaví sám bez zásahu administrátora. Tato funkce zatím chybí.

1. Uživatel se přihlásí propojenou službou. Před přidáním hesla vyžádat čerstvé ověření vlastníka účtu. Pouhé obnovení relace nestačí.
2. Zobrazit potvrzenou místní adresu, pole pro nové heslo a jeho zopakování. Při prvním nastavení se původní heslo nezadává.
3. Server určí účet z přihlášené identity, ověří stav účtu a použije [UserManager.AddPasswordAsync](https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.identity.usermanager-1.addpasswordasync?view=aspnetcore-10.0). Tato metoda přidá heslo jen účtu, který ho ještě nemá. Změna existujícího hesla a obnova zapomenutého hesla mají vlastní postup.
4. Ověřit, že oba způsoby přihlášení vedou ke stejnému místnímu ID, rolím a historii. Propojení s poskytovatelem zůstane zachované.

### Chyby, souběh a ochrana údajů

- **Zrušení a chyba poskytovatele.** [OnAccessDenied a OnRemoteFailure](https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.authentication.remoteauthenticationevents?view=aspnetcore-10.0) mohou nastat před interním callbackem. Ukončit odpovídající pokus, pokud je bezpečně rozpoznaný, a vyčistit jeho dočasné údaje. Nepřebírat neověřené ID z chybové query. Bez ověřeného kontextu nechat záznam vypršet.
- **Vypršení, restart a opakování.** Expirovaný, spotřebovaný nebo neznámý pokus odmítnout. Restart jedné instance zneplatní rozpracované pokusy v paměti. Více instancí potřebuje společné klíče Data Protection a sdílené úložiště s atomickými přechody. Zachovat limit úložiště a obsluhu jeho zaplnění.
- **Dvě karty.** `sessionStorage` patří kartě, ale dočasná cookie je společná. Při neshodě `flow` a cookie odmítnout návrat bez přihlášení nebo propojení cizího účtu. Nemazat pokus jiné karty. Nové kliknutí vždy získá novou transakci.
- **Návrat při chybě.** Pro web použít pevnou cestu `/login` a povolený stav pro lokalizovanou zprávu, například `external_cancelled`, `external_expired` nebo `external_failed`. V Blazoru odstranit příslušný rozpracovaný pokus i při návratu mimo `LoginCallback`. Navenek neprozrazovat blokaci, smazání ani vlastníka vazby. Nevypisovat původní chybový text poskytovatele.
- **HTTP.** Autorizační endpoint a externí operace používají `Cache-Control: no-store` a `Referrer-Policy: no-referrer`. Pro HTML účtu Host nastavuje `no-store` a `Referrer-Policy: same-origin`, aby vlastní formuláře mohly předat `Origin`. Přesný `Origin` kontrolovat u formulářů z vlastního webu. Návrat od poskytovatele chrání jeho handler korelací a kontrolou stavu. Nikam nelogovat kódy, tokeny, cookies, verifier, tajné klíče ani celé návratové URL. Odhlášení z PublicSafetyHub ukončí místní relaci a zachová propojení.

## Co zachovat a co doplnit

**Pro samotné přihlášení přes Google stačí současný tok.** Další práci potřebují hlavně lidé, kteří už mají místní účet nebo používají Google s cizí schránkou. Příkladem je uživatel s adresou `@seznam.cz`. Dnes může dokončit místní registraci heslem, ale tím si Google k účtu nepřipojí.

| Oblast | Co zachovat | Co ještě doplnit |
| --- | --- | --- |
| Identita | Vazbu `(Google, sub)` v `AspNetUserLogins` a místní `UserEntity.Id` pro role, historii a relace. | Každý další poskytovatel dodá vlastní stabilní klíč. Shoda e-mailů nikdy sama nespojí účty. |
| Přihlášení | Kontrolu `Origin`, jednorázovou transakci, dočasnou cookie, `resume`, OpenIddict s PKCE, obnovu relace a odhlášení. | Pro každou novou službu doplnit handler, mapování identity a tlačítko. |
| Nový účet | Automatickou registraci ověřeného Gmailu a Workspace, vytvoření uživatele a vazby v jedné transakci. | Vyřešit chybějící nebo nedůvěryhodnou adresu jednou pro všechny poskytovatele (krok 11). |
| Existující účet | Kontroly blokace, smazání, uzamčení, potvrzení adresy a security stampu. | Umožnit přidání dalšího způsobu přihlášení (krok 12) a smazání účtu založeného bez hesla (krok 13). |

### Příprava společného kódu

Přihlášení zatím podporuje jen Google. Přípravu dalších služeb dělíme na malé samostatné změny.

- [x] **Dostupnost služby při zahájení přihlášení.** [AuthController](../PublicSafetyHub.Host/Controllers/AuthController.cs) a middleware získávají přes DI `IExternalAuthHttpHelper` s životností jednoho požadavku. [ExternalAuthHttpHelper](../PublicSafetyHub.Host/Auth/ExternalAuthHttpHelper.cs) dostává `IAuthenticationSchemeProvider` v konstruktoru. Povolí pouze Google a ověří, že Host schéma zaregistroval. Neznámou nebo vypnutou službu odmítne před spotřebováním transakce.
- [x] **Návrat od poskytovatele.** Host porovná schéma handleru s poskytovatelem z chráněných údajů pokusu. V callbacku ověří shodu `flow` s cookie a podle poskytovatele vybere způsob čtení identity. Zatím podporuje jen `ReadGoogleIdentity`. Neznámého poskytovatele nebo chybějící klíč odmítne.
- [x] **Pravidla pro e-mail.** V [AuthExternalService](../PublicSafetyHub.Application/Services/AuthExternalService.cs) kontroluje `IsTrustedExternalEmail` shodu adresy s údajem od poskytovatele. `IsTrustedGoogleEmail` posuzuje ověřené adresy Gmailu a Workspace. Bez výslovného pravidla pro danou službu se adresa automaticky nepotvrdí.
- [x] **Tlačítka v Blazoru.** V [Login.razor](../PublicSafetyHub.Blazor/Pages/Login.razor) předává tlačítko název poskytovatele společné metodě `StartExternalLoginAsync`. Po dobu přesměrování se zablokuje celý formulář. Zatím je dostupný jen Google.

**Kontrola před rozšířením.** Stávající uživatel Googlu se po změně vrátí ke stejnému místnímu ID. Nový ověřený Gmail projde bez SMTP. Cizí schránka se automaticky nepotvrdí. Neshoda schématu, cookie nebo pokusu přihlášení zastaví. Přihlášení heslem funguje i při vypnutých externích službách.

## Postup implementace

Kroky 1–10 a [příprava společného kódu](#příprava-společného-kódu) popisují současný stav přihlášení přes Google. Zaškrtnutí značí stav implementace, provozní ověření s poskytovatelem probíhá samostatně. Další kroky zahrnují dokončení registrace a správy účtu na Googlu (11–13) a poté přidání jedné další služby (14). Kontroly z kroku 15 zopakovat před nasazením každé služby, včetně Googlu.

Po každém kroku s úpravou kódu zkontrolovat změny a z kořene repozitáře sestavit Host včetně Blazoru. Příkaz nespouští vývojový databázový kontejner.

```powershell
dotnet build PublicSafetyHub.Host/PublicSafetyHub.Host.csproj -p:StartDevelopmentDatabase=false
```

Očekávaný výsledek je sestavení bez chyb. Nepřidávat testy ani testovací závislosti. Kontroly v prohlížeči provádět až u zapojených funkcí. Do předání kroku uvést provedené kontroly i to, co zůstává neověřené. Při vývoji ponechat poskytovatele v produkci vypnuté.

### A. Příprava Hostu

- [x] **1. Konfigurace poskytovatelů.** [AddGoogleOpenIdConnect](../PublicSafetyHub.Host/BuilderExtensions/AuthServiceCollectionExtension.cs) načítá `GoogleAuthOptions` a [RegisterConfigurations](../PublicSafetyHub.Host/BuilderExtensions/DependencyInjectionExtension.cs) načítá `FacebookAuthOptions`. Prázdné nebo chybějící údaje Googlu nebrání přihlášení heslem.
- [x] **2. Google ve vývoji.** [AuthServiceCollectionExtension](../PublicSafetyHub.Host/BuilderExtensions/AuthServiceCollectionExtension.cs) registruje `Identity.External` a podmíněně schéma `Google`. Pro ověření ve vývoji je nutná registrace návratové adresy u Googlu a oba klíče v User Secrets Hostu. Samotná externí cookie nestačí pro `ApiAccess`.
- [x] **3. Oddělené transakce.** [AuthTransactionService](../PublicSafetyHub.Application/Services/AuthTransactionService.cs) spravuje původní autorizaci. [AuthExternalTransactionService](../PublicSafetyHub.Application/Services/AuthExternalTransactionService.cs) uchovává externí pokus, jeho účel, fázi, `flow`, poskytovatele, expiraci a původní parametry. Každý přechod ověřuje příslušnou fázi pod zámkem.
- [x] **4. Dostupnost Googlu.** Tlačítko se zobrazuje vždy. Dostupnost kontroluje Host při zahájení přihlášení. Blazor nečte příznak z HTML ani seznam poskytovatelů z API.

### B. Přihlášení přes Google

- [x] **5. Zahájit přesměrování.** Přidat anonymní `POST /api/v1/auth/external/start` a mapování na `Challenge` v Hostu. Application převezme původní transakci a připraví `tx`. Ověřit odmítnutí cizího originu, duplicitních polí, neznámého poskytovatele, `returnUrl` a opakovaného použití ID.
- [x] **6. Návrat a zrušení.** Anonymní `GET /api/v1/auth/external/callback` načte ověřenou identitu z cookie a zkontroluje `flow`. Události `OnAccessDenied` a `OnRemoteFailure` obsluhují zrušení a chybu před callbackem. Neplatný návrat nesmí zrušit pokus v jiné kartě.
- [x] **7. Vyhledat místní účet.** V [AuthExternalService](../PublicSafetyHub.Application/Services/AuthExternalService.cs) rozlišit aktivní vazbu, nedostupný účet a neznámou identitu. Do `IUserRepository` a [UserRepository](../PublicSafetyHub.Data/Repositories/UserRepository.cs) doplnit kontrolu obsazenosti vazby včetně smazaných účtů. Ověřit, že shodný e-mail nemůže sám vybrat účet pro přihlášení.
- [x] **8. Obnovit autorizaci.** Doplnit větev `resume` v middleware a předání výsledku do `AuthService` přes `IUserContext`. Sdílet s přihlášením heslem sestavení místního principalu a vytvoření autorizace. Ověřit, že běžný GET vrací JSON, pouze ověřené pokračování vydá kód a změna stampu či opakovaný návrat ho zablokuje.
- [x] **9. Přidat tlačítko do Blazoru.** V [Login.razor](../PublicSafetyHub.Blazor/Pages/Login.razor) zobrazit tlačítko Google. V klientské `IAuthService` a `AuthService` připravit transakci a samostatný formulář. Doplnit úklid pokusu a lokalizaci v `AuthMessages.resx` a `AuthMessages.en.resx`. Ověřit odchod ve stejné kartě bez vyplnění hesla, zrušení a nový pokus.
- [x] **10. Automatická registrace Gmailu a Workspace.**
  1. `AuthExternalService` vyhodnotí [pravidla pro e-mail](#kdy-ověřit-e-mail) z ověřeného tokenu a před vytvořením účtu převezme platný pokus.
  2. Služba uloží uživatele a vazbu přes `UserManager` v jedné transakci a pokračuje přes `resume` bez SMTP.
  3. Pro adresy vyžadující další ověření nabízí [ExternalRegister.razor](../PublicSafetyHub.Blazor/Pages/ExternalRegister.razor) místní registraci nebo zrušení pokusu.

### C. Ostatní adresy a správa účtu

- [ ] **Volitelné první heslo.** Doplnit [nastavení hesla ve vlastním účtu](#první-heslo-po-externí-registraci). Ověřit odmítnutí přepsání existujícího hesla a zachování externího přihlášení.

- [ ] **11. Jednorázově ověřit ostatní adresy bez hesla.** [Postup potvrzení při registraci](#jednorázové-ověření-e-mailu-při-registraci)
  - [x] [EmailService](../PublicSafetyHub.Application/Services/EmailService.cs) umí sestavit a odeslat zprávu se šestimístným ověřovacím kódem (OTP) pro externí registraci bez potvrzovacího odkazu. Funguje stejně pro web, PWA i budoucí mobilní aplikaci.
  - [x] `AuthExternalTransactionService` nahradí čekající pokus samostatným potvrzením na 15 minut s náhodným `confirmationId`, SHA-256 otiskem 6místného kódu a limitem 5 pokusů. Nový pokus stejné externí identity zneplatní předchozí kód. Samostatný limit odesílání e-mailů ani potvrzovací cookie se nepoužívají. Restart Hostu rozpracovaná potvrzení zruší.
  - [x] `AuthExternalService.RequestExternalEmailConfirmationAsync` ověří adresu, její obsazenost i dostupnost externí identity. Připraví `confirmationId` a 6místný kód, zavolá odeslání mimo zámek a při neúspěchu SMTP pokus odstraní. `ConfirmExternalEmailAsync` ověří `confirmationId` a 6místný kód a založí účet s vazbou v jedné transakci.
  - [x] Doplněny POST endpointy `POST /api/v1/auth/external/request-email-confirmation` a `POST /api/v1/auth/external/confirm-email` (bez potvrzovací cookie a bez GET potvrzovacího odkazu).
  - [x] Napojen formulář v [ExternalRegister.razor](../PublicSafetyHub.Blazor/Pages/ExternalRegister.razor) pro zadání e-mailu i 6místného kódu (s `AuthService.RequestExternalEmailConfirmationAsync` a `ConfirmExternalEmailAsync` a českou i anglickou lokalizací). Zbývá ručně ověřit Google s cizí schránkou bez `hd`, změnu předvyplněné adresy, chybějící adresu, chybu SMTP, limit 5 neplatných pokusů a [návrat po delší době](#návrat-po-delší-době).
- [x] **12. Automatické propojení existujícího účtu po ověřeném e-mailu (varianta A).** Pokud už adresa patří aktivnímu, potvrzenému, neblokovanému a ne-admin účtu a e-mail je ověřený (důvěryhodný Google `@gmail.com` / `hd` nebo náš 6místný OTP kód), `AuthExternalService` připojí externí identitu přes `AddLoginAsync` v transakci. Smazané, blokované, uzamčené, nepotvrzené a `Admin` účty se automaticky nepropojují.
- [ ] **13. Umožnit smazání účtu bez hesla.** Doplnit nové ověření propojené identity, `DeleteUserRequest`, [DeleteUserRequestValidator](../PublicSafetyHub.Application/Validators/DeleteUserRequestValidator.cs) a `AuthService.DeleteUserAsync`. Ověřit, že pouhé vynechání hesla nestačí, důkaz nejde použít dvakrát a po smazání selže obnova všech relací. U místního účtu dál vyžadovat heslo.

### D. První další poskytovatel a nasazení

- [x] **14. Připojit jednoho dalšího poskytovatele (Facebook).** Přidán balíček `Microsoft.AspNetCore.Authentication.Facebook` do Hostu, registrace `AddFacebookOAuth` s `OAuthEvents`, podpora `Facebook` v `ExternalAuthHttpHelper` i `AuthExternalService` a tlačítko „Pokračovat přes Facebook“ v [Login.razor](../PublicSafetyHub.Blazor/Pages/Login.razor). Zbývá nastavit aplikaci v Meta Developer Console, uložit `FacebookAuthOptions:AppId` a `AppSecret` a ručně ověřit přihlášení s e-mailem i bez něj, odmítnutí souhlasu a automatické propojení po 6místném OTP kódu.
- [ ] **15. Ověřit nasazení.** Prověřit veřejné HTTPS adresy, konfiguraci proxy, dostupnost klíčů Data Protection a odstranění citlivých údajů z logů. V prohlížeči ověřit dvě karty, návrat po restartu, obnovu stránky, odhlášení, vypnutí jednoho poskytovatele i [původní přihlášení](#provozní-ověření-současného-přihlášení). V UI zkontrolovat češtinu, angličtinu, mobilní i desktopovou šířku, klávesnici a chyby konzole. Zapínat každého poskytovatele zvlášť.

## Další poskytovatelé

Pro každou službu zvlášť zaregistrovat aplikaci a přesnou návratovou adresu, uložit tajné údaje v Hostu, zapojit handler, namapovat identitu a přidat lokalizované tlačítko. Společný callback, správa účtu a vydání tokenů zůstanou stejné. Do `AuthOptions.Clients` se kvůli tomu další klient nepřidává.

| Služba | Klíč externí identity | Co vyřešit při zapojení |
| --- | --- | --- |
| Google (funguje) | [`sub` z ověřeného ID tokenu](https://developers.google.com/identity/openid-connect/openid-connect) | Zachovat název schématu `Google` i klíče existujících vazeb. Výjimky pro e-mail popisuje [tabulka výše](#kdy-ověřit-e-mail). |
| Facebook (pouze konfigurace) | `id` z profilu přes [FacebookHandler](https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.authentication.facebook.facebookhandler?view=aspnetcore-10.0) | Počítat s chybějícím e-mailem i po žádosti o oprávnění `email`. |
| Microsoft (možnost) | Pro OIDC navrhujeme dvojici ověřeného vydavatele `iss` a `sub` v rámci jedné registrace aplikace. [Význam údajů v ID tokenu](https://learn.microsoft.com/en-us/entra/identity-platform/id-token-claims-reference) | Nejdřív vybrat osobní účty, pracovní a školní účty, nebo obě skupiny. Podle volby nastavit povolené vydavatele. E-mail ani `preferred_username` neslouží jako klíč. |
| GitHub (možnost) | [Trvalé číselné `id` z profilu](https://docs.github.com/en/enterprise-cloud%40latest/apps/oauth-apps/building-oauth-apps/best-practices-for-creating-an-oauth-app), uživatelské jméno se může změnit. | Pro začátek doporučujeme umožnit ruční doplnění skryté adresy. Pokud má OAuth aplikace načítat i soukromé adresy, [`GET /user/emails`](https://docs.github.com/en/rest/users/emails#list-email-addresses-for-the-authenticated-user) vyžaduje oprávnění `user:email`. |

### Co lze odložit

- **Dostupnost tlačítek.** U samotného Googlu lze ponechat současné chování. Před zapnutím druhé služby rozhodnout, jak Blazoru předat seznam zapnutých poskytovatelů. Doporučení je zobrazit jen dostupné služby a na serveru vždy znovu ověřit výběr.
- **Odpojení poskytovatele.** Řešit až po propojení účtů. Před odebráním vazby musí uživateli zbýt jiný použitelný způsob přihlášení.
- **Microsoft a GitHub.** Konkrétní knihovny, oprávnění a registrace aplikací zvolit až při výběru dané služby. Pro dokončení Googlu nejsou potřeba.
- **Více instancí Hostu.** Dokud běží jediná instance, mohou rozpracované pokusy zůstat v paměti. Před rozšířením na více instancí zajistit sdílené úložiště s atomickými přechody a společné klíče Data Protection.
