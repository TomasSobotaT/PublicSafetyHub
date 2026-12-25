# Přihlašování do PublicSafetyHub

**Aktuální stav.** Host používá ASP.NET Core Identity pro uživatelské účty a OpenIddict 7.10.1 pro Authorization Code Flow s povinným PKCE **S256**. Blazor WebAssembly na stejném originu už má registraci, potvrzení e-mailu, přihlášení heslem, návratovou stránku, menu, obnovu webové relace a odhlášení. Zapnutý je webový klient. Registrace nativního klienta je vypnutá a napojení mobilní aplikace se teprve plánuje.

**Plán.** [Google a Facebook](#externí-přihlášení-přes-google-a-facebook) mají ověřit externí identitu. O účtu, rolích a vydání kódu dál rozhoduje PublicSafetyHub. Externí přihlášení zatím v kódu není.

[Pravidla pro e-mail](#kdy-ověřit-e-mail) · [Propojení účtu](#propojení-a-smazání-účtu) · [Postup implementace v 15 krocích](#postup-implementace)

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
5. Identity `CheckPasswordSignInAsync(..., lockoutOnFailure: true)` zachová lockout a kontroly účtu. Při neúspěchu služba vrátí `ApplicationResult` s chybou a Host ji převede na `ProblemDetails`. Blazor může přes `IToastService` zobrazit zprávu z odpovědi. Společná obsluha HTTP odpovědí rozpozná také jednotlivé validační chyby a popis chyby OpenIddictu. Když odpověď nemá zprávu, použije text „Došlo k chybě.“ Prázdná úspěšná odpověď, například výsledek odhlášení, se zpracuje jako úspěch. Před opakováním přihlášení si Blazor vyžádá novou transakci. Při úspěchu OpenIddict vydá kód a přesměruje na registrovanou návratovou adresu.

Aplikační akce pro přihlášení a tokeny jsou v `AuthController`. Nečíslované GET/POST `/connect/authorize` mají neutrální verzi jen na příslušných akcích, ostatní API zachovává verzi 1.0. Application `AuthService` připravuje transakce, získává aktuální požadavek přes `IUserContext`, kontroluje klienta/scopes a řídí registraci s přihlášením. Transakční úložiště je rovněž Application služba. Controller pouze převádí ApplicationResult přes ToActionResult nebo provede nezbytné OpenIddict SignIn/Forbid. Výsledky Application neobsahují MVC typy. Middleware zajišťuje HTTP ochranu před protokolovou validací; jeho chyby také používají ResultHelper/ApplicationResult a stejný převod do ProblemDetails.

Při úspěšném `intent=register` server vytvoří účet s `EmailConfirmed = false`, odešle potvrzovací e-mail a vrátí `200 OK` s prázdným tělem. Tím místní registrace končí. Autorizační kód vzniká až v samostatném přihlašovacím požadavku. Registrační údaje zůstávají v těle formuláře mimo uložené OAuth parametry.

### Povinné potvrzení e-mailu při registraci heslem

Host registruje token providery Identity a obsluhuje `GET /api/v1/auth/confirm-email?userId=…&confirmationCode=…`. Parametr `confirmationCode` obsahuje token Identity zakódovaný jako Base64URL z jeho UTF-8 bajtů. Identity ověří účel, platnost a vazbu tokenu na účet. Host přesměruje na `/login` s výsledným stavem pro toast.

1. Formulář `/register` odešle e-mail, heslo a potvrzení hesla v nové jednorázové transakci. Po uložení nepotvrzeného účtu `EmailService` vytvoří časově omezený odkaz z `AuthOptions:Issuer` a předá zprávu existujícímu SMTP odesílání. Po přijetí zprávy SMTP serverem stránka vyzve uživatele ke kontrole pošty. Při neúspěšném nebo nejasném odeslání vrátí Host HTTP 503 s kódem `email_confirmation_send_failed`. Účet zůstane uložený a stránka nabídne nové odeslání odkazu.
2. Po ověření správného hesla vrátí místní přihlášení nepotvrzenému účtu HTTP 403 s kódem `email_confirmation_required`. Blazor nabídne nové odeslání po odmítnutém přihlášení i po návratu z neplatného potvrzovacího odkazu. Autorizační kód vznikne až po potvrzení adresy a novém přihlášení.
3. Po potvrzení adresy může uživatel zahájit nové přihlášení. Potvrzovací odkaz má vlastní token. Původní krátkodobá OAuth transakce byla spotřebována při odeslání registrace.

Při validační chybě server vrátí `ProblemDetails`. Chyba s kódem `email_already_registered` nabídne ve formuláři nové odeslání odkazu. Nový pokus o registraci vyžaduje novou transakci z GET. Kontrola obsazeného e-mailu zahrnuje i smazané účty. Registraci obsluhuje soukromá metoda `AuthService` v rozpracované autorizaci s `intent=register`.

Anonymní `POST /api/v1/auth/resend-confirmation` přijímá JSON s polem `email`. `AuthService` během požadavku zavolá `EmailService` jen pro existující nepotvrzený, nesmazaný a neblokovaný účet, nejvýš jednou za pětiminutové okno na účet. Pokud SMTP zprávu nepřijme nebo přijetí nelze ověřit, endpoint vrátí HTTP 503 s kódem `email_confirmation_send_failed` a Blazor zobrazí chybu. Při přijetí zprávy nebo přeskočení pokusu vrací prázdné HTTP 200. Výsledek SMTP je i v logu. Chybný vstup vrací HTTP 400 a překročení limitu podle IP HTTP 429. Limit na účet je v paměti jedné instance Hostu a restartem se vynuluje.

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

Blazor volá `POST /api/v1/auth/web/refresh` s prázdným formulářovým tělem. Host zkontroluje `Origin`. Bez cookie vrátí HTTP 204. U platné relace použije serverový refresh token a při úspěchu uloží jeho novou hodnotu. Transakce nad relací koordinuje souběžnou obnovu a odhlášení. Produkční složka `../private/keys` nastavuje perzistenci klíčů Data Protection. Explicitní ochrana klíčů na disku zůstává úkolem pro produkční nasazení.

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

**Návrh pro web.** Uživatel na `/login` zvolí „Pokračovat přes Google“ nebo „Pokračovat přes Facebook“. Po návratu získá stejnou relaci a stejná oprávnění jako při přihlášení heslem ke stejnému účtu. Každý poskytovatel se zapíná samostatně. Místní přihlášení funguje i s oběma vypnutými.

**Gmail a ověřený Google Workspace.** Při první registraci stačí potvrdit založení účtu. PublicSafetyHub neposílá e-mail s kódem ani odkazem a pokračuje rovnou v přihlášení. Při dalších návštěvách rozhoduje uložená vazba na Google. [Pravidla pro ostatní adresy](#kdy-ověřit-e-mail) se použijí jen při zakládání účtu.

### Poskytovatelé a návratové adresy

Host vystupuje vůči Googlu a Facebooku jako důvěrný klient. Blazor zůstává veřejným klientem OpenIddict s PKCE S256. Přihlašovací údaje poskytovatelů patří do konfigurace Hostu mimo `AuthOptions.Clients`. V Blazoru není potřeba SDK poskytovatele.

| Poskytovatel | Handler v Hostu | Vývojová adresa pro registraci u poskytovatele | Produkční adresa pro registraci u poskytovatele |
| --- | --- | --- | --- |
| [Google](https://developers.google.com/identity/openid-connect/openid-connect) | `AddOpenIdConnect("Google", …)` | `https://localhost:7102/signin-google` | `https://publicsafetyhub.runasp.net/signin-google` |
| [Facebook](https://learn.microsoft.com/aspnet/core/security/authentication/social/facebook-logins?view=aspnetcore-10.0) | `AddFacebook()` | `https://localhost:7102/signin-facebook` | `https://publicsafetyhub.runasp.net/signin-facebook` |

Při změně veřejného originu aktualizujte také registrace u poskytovatelů. V Google Cloud vytvořte webového OAuth klienta. V Meta nastavte Facebook Login, přesné povolené návratové adresy a oprávnění `email`. I při správném nastavení může e-mail chybět. Žádejte jen údaje potřebné pro přihlášení.

| Navržené nastavení Hostu | Uložení |
| --- | --- |
| `ExternalAuthOptions:Google:Enabled`, `ExternalAuthOptions:Facebook:Enabled` | Obě hodnoty v `appsettings.json` zpočátku `false`. |
| `ExternalAuthOptions:Google:ClientId`, `ExternalAuthOptions:Google:ClientSecret` | User Secrets projektu Host ve vývoji, tajné nastavení prostředí při nasazení. |
| `ExternalAuthOptions:Facebook:AppId`, `ExternalAuthOptions:Facebook:AppSecret` | Stejně jako u Googlu. V proměnných prostředí se dvojtečka zapisuje jako `__`. |

Při startu ověřit úplnost údajů zapnutých poskytovatelů. Chyba smí uvést název chybějícího klíče, nikdy jeho hodnotu. Blazor obdrží pouze názvy zapnutých možností. Hodnotu `provider` mapuje Host přes výslovný seznam `Google` a `Facebook` na povolená schémata.

- **Google přes OpenID Connect.** V [OIDC handleru ASP.NET Core](https://learn.microsoft.com/aspnet/core/security/authentication/configure-oidc-web-authentication?view=aspnetcore-10.0) nastavit `Authority = https://accounts.google.com`, `CallbackPath = /signin-google`, `ResponseType = code`, `ResponseMode = query`, `UsePkce = true`, `MapInboundClaims = false` a scopes `openid email`. Ověření podpisu, vydavatele, publika, platnosti, korelace a `nonce` zajišťuje handler. Z úspěšně ověřeného ID tokenu číst `sub`, `email`, `email_verified` a `hd`. Tuto variantu volíme kvůli rozhodování o vlastnictví adresy. Samotné `AddGoogle()` používá [OAuth handler](https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.authentication.google.googlehandler?view=aspnetcore-10.0) a takovou validaci ID tokenu nezajišťuje.
- **Facebook přes OAuth 2.0.** [FacebookHandler](https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.authentication.facebook.facebookhandler?view=aspnetcore-10.0) ověří stav a korelaci, na serveru vymění kód a načte profil. Použít jeho mapování `id` na `ClaimTypes.NameIdentifier`. Facebooku nepřisuzovat kontroly OIDC `nonce` ani ID tokenu.

### Průběh přihlášení k propojenému účtu

```text
Blazor /login → GET /connect/authorize → jednorázové transaction_id
              → POST /api/v1/auth/external/start → Google nebo Facebook
              → /signin-google nebo /signin-facebook                 (middleware Hostu)
              → /api/v1/auth/external/callback?flow=…                (ověření účtu)
              → /connect/authorize?resume=…                          (vydání kódu)
              → /authentication/login-callback?code=…&state=…        (Blazor)
              → POST /api/v1/auth/token → webová relace
```

1. **Příprava.** Klientská `AuthService` znovu použije `PrepareWebAuthorizationAsync(storePendingLogin: true)`. Pro každé kliknutí vznikne nový pokus. Blazor uchová `state`, `code_verifier` a `redirect_uri` v aktuální kartě. Verifier se použije až při výměně kódu PublicSafetyHub.
2. **Odchod ze stránky.** Samostatný HTML formulář odešle na `POST /api/v1/auth/external/start` přesně jednu hodnotu `transaction_id` a jednu `provider`. Prohlížeč následuje přesměrování v téže kartě. Host vyžaduje HTTPS, přesný origin issueru a jedinou shodnou hlavičku `Origin`, `application/x-www-form-urlencoded`, limit 16 KiB a prázdnou query. Odmítne další pole včetně `returnUrl`, hesla a OAuth parametrů. Běžný `fetch` pro heslo zůstává beze změny.
3. **Zahájení u poskytovatele.** Host atomicky spotřebuje původní `transaction_id`. Z ověřených parametrů vytvoří serverový záznam `tx` s účelem přihlášení, vybraným poskytovatelem, náhodným označením pokusu `flow` a platností nejvýše pět minut. Do chráněných `AuthenticationProperties.Items` uloží odkaz na `tx` a poskytovatele. Pro `Challenge` sestaví pouze interní `RedirectUri` na pevné cestě `/api/v1/auth/external/callback` s vlastním `flow`. Middleware spravuje vlastní `state` a korelační cookie. Google má navíc vlastní `nonce` a PKCE. Tyto hodnoty jsou oddělené od pokusu Blazoru vůči OpenIddict.
4. **Návrat k Hostu.** Cestu `/signin-google` nebo `/signin-facebook` obslouží příslušný handler. Po úspěchu uloží ověřenou identitu a vlastnosti do krátkodobé cookie `Identity.External` a přesměruje na interní callback. Kód poskytovatele tím splnil svůj účel. Do Blazoru se nepředává.
5. **Kontrola účtu.** `GET /api/v1/auth/external/callback?flow=…` výslovně načte externí cookie. Host porovná `flow`, `tx`, skutečné schéma a poskytovatele s uloženým pokusem. Application podle pravidel níže vyhledá uživatele. U povoleného propojeného účtu atomicky změní stav z „čeká na poskytovatele“ na „připraveno k autorizaci“ a uloží místní ID a security stamp. Opakování přechodu selže. Následuje interní přesměrování na `/connect/authorize?resume=<flow>`.
6. **Dokončení autorizace.** Před `UseAuthentication()` rozšířený [AuthorizationLoginMiddleware](../PublicSafetyHub.Host/Middlewares/AuthorizationLoginMiddleware.cs) rozezná GET s jediným parametrem `resume`. Vyžaduje stejnou externí cookie, shodu pokusu a připravený stav. Atomicky spotřebuje `tx`, odstraní dočasnou cookie a nahradí celou query původními uloženými OAuth parametry. Údaj o ověřeném uživateli předá pouze v kontextu aktuálního požadavku. Samotné `flow` z URL k přihlášení nestačí.
7. **Vydání kódu.** OpenIddict znovu validuje obnovený požadavek. Akce `PrepareAuthorization` v `AuthController` rozliší serverem ověřené pokračování od úvodního GET, který dále vrací JSON. Serverová `AuthService` znovu zkontroluje klienta, scopes, účet, vazbu a stamp. Vytvoří stejný místní principal a autorizaci jako po ověření hesla. Teprve tady Host vrátí `SignIn` ve schématu serveru OpenIddict. [Host](../PublicSafetyHub.Host/BuilderExtensions/AuthServiceCollectionExtension.cs) má pro vydání kódu registrovaný pouze `/connect/authorize`. [OpenIddict](https://documentation.openiddict.com/integrations/aspnet-core) na interním callbacku kód nevydá.
8. **Webová relace.** OpenIddict vrátí vlastní kód a původní `state` na ověřenou `redirect_uri`. Blazor provede stávající kontrolu `state` a výměnu s PKCE. Až zde vzniká webová relace. Role, lokální `sub`, security stamp i odvolání relace se řídí pravidly PublicSafetyHub.

### Kdo drží stav a kdy ho spotřebuje

| Údaj | Kdo ho drží | Kdy končí |
| --- | --- | --- |
| Webové `state`, `code_verifier`, `redirect_uri` | Blazor v `sessionStorage` aktuální karty | Při zpracování odpovídajícího návratu, zrušení nebo vypršení. |
| Původní `transaction_id` | Host v `AuthTransactionService` | Jednou při startu externího přihlášení nebo při místním POST. |
| Externí `state`, korelační cookie a u Googlu také `nonce` a vlastní PKCE | Handler poskytovatele v ASP.NET Core | Při návratu na příslušnou `/signin-…` cestu. |
| `tx` a jeho veřejné označení `flow` | Host drží parametry a fázi, prohlížeč přenáší chráněný odkaz a označení | Každou fázi lze dokončit jen jednou. Pokus končí obnovením autorizace, ukončením nebo expirací. Lhůta se neprodlužuje. |
| Dočasná cookie `Identity.External` | Prohlížeč, výslovně ji čte Host | Po předání do autorizace nebo při ukončení pokusu. Sama neotevírá API. |
| Kód PublicSafetyHub | Blazor ho předá token endpointu | Jedna výměna s vlastním verifierem. [Obnova a odhlášení](#tokeny-a-api) zůstávají stejné. |

`AddIdentityCore()` zde nepřidává externí cookie. V Hostu ji zaregistrovat přes [AddExternalCookie](https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.identity.identitycookieauthenticationbuilderextensions.addexternalcookie?view=aspnetcore-10.0) a nastavit oběma handlerům `SignInScheme = IdentityConstants.ExternalScheme` a `SaveTokens = false`. Pro dočasnou cookie použít `HttpOnly`, `Secure`, `SameSite=Lax`, cestu pokrývající callback i `/connect/authorize`, maximálně pět minut a vypnuté prodlužování. Korelační cookie spravuje handler samostatně. Výchozí schéma API zůstává OpenIddict Validation. Webové cookies s `SameSite=Strict` se nemění.

### První návštěva a propojení účtu

Identitu vyhledat přes `UserManager.FindByLoginAsync(loginProvider, providerKey)`. [Model Identity](../PublicSafetyHub.Data/Migrations/PublicSafetyHubDbContextModelSnapshot.cs) už obsahuje `AspNetUserLogins` s klíčem `(LoginProvider, ProviderKey)`. Pro Google použít dvojici `(Google, sub)` z ověřeného ID tokenu, pro Facebook `(Facebook, id)` z ověřeného profilu. Schéma určuje server. Chybějící nebo nejednoznačný identifikátor ukončí pokus. Lokální `sub` v tokenech PublicSafetyHub je vždy `UserEntity.Id`.

| Situace | Výsledek |
| --- | --- |
| Vazba existuje a místní účet je aktivní s potvrzeným e-mailem | Pokračovat v autorizaci. Změněný nebo chybějící e-mail v profilu nepřepisuje lokální adresu. |
| Účet je smazaný, blokovaný, uzamčený nebo nemá potvrzenou adresu | Nevydat kód a nevytvářet náhradní účet. U nepotvrzeného účtu nabídnout stávající potvrzení e-mailu. |
| Vazba chybí a e-mail už patří místnímu účtu | Nic automaticky nepropojovat. Uživatel se přihlásí dosavadním způsobem a výslovně přidá poskytovatele v nastavení účtu. |
| Vazba chybí a e-mail je volný | Nabídnout registraci bez hesla. Po souhlasu uživatele postupovat podle tabulky níže. |
| Poskytovatel novému uživateli nepředal e-mail | Nabídnout formulář s prázdným polem a ověřit doplněnou adresu. Adresa je v [datovém modelu](../PublicSafetyHub.Data/Configurations/UserConfiguration.cs) povinná a jedinečná. |
| Vazba patří jinému účtu nebo je rezervovaná smazaným účtem | Operaci odmítnout. Vazbu nepřesouvat. Při kontrole obsazenosti zahrnout v repository i smazané účty a jejich vazby. |

### Kdy ověřit e-mail

Nejprve vyhledat existující vazbu. Tato tabulka platí výhradně pro **nový účet s volnou adresou**. Při přihlášení k již propojenému aktivnímu účtu se žádný e-mail neposílá.

| Zdroj adresy | Co musí Host ověřit | Postup pro nový účet |
| --- | --- | --- |
| Gmail | Platný Google ID token obsahuje adresu s přesnou doménou `gmail.com`. | Přijmout adresu bez dalšího ověřování. |
| Google Workspace | Platný Google ID token obsahuje e-mail, `email_verified = true` a neprázdný claim `hd`. | Přijmout adresu bez dalšího ověřování. |
| Google účet s cizí schránkou, například `@seznam.cz` | Google nespravuje schránku. Samotné `email_verified = true` bez `hd` zde nestačí. | Odeslat potvrzovací odkaz. |
| Facebook, ručně doplněná nebo změněná adresa | Uživatel prokáže přístup k dané schránce. | Odeslat potvrzovací odkaz. |

[Google popisuje, kdy ručí za vlastnictví adresy](https://developers.google.com/identity/gsi/web/guides/verify-google-id-token). Výjimka platí jen pro adresu převzatou přímo z ověřeného tokenu. Host nesmí převzít příznak ověření, `hd` ani klíč identity z formuláře. Neplatný token znamená konec pokusu. **Ani ověřená adresa neopravňuje k automatickému propojení existujícího účtu.**

### Dokončení registrace bez hesla

1. **Souhlas.** U nové identity přejít z callbacku na `/register/external?flow=…`. Host drží ověřenou identitu u `tx` ve fázi čekání na souhlas. Po kontrole `flow`, cookie a fáze vrátí `GET /api/v1/auth/external/registration?flow=…` pouze název poskytovatele a případný e-mail pro předvyplnění. Do URL e-mail nepatří. Samotný návrat od poskytovatele účet nezakládá.
2. **Odeslání formuláře.** Tlačítko „Vytvořit účet“ odešle `POST /api/v1/auth/external/register` s `flow` a adresou. Host ověří origin, cookie, fázi a platnost pokusu. Zkontroluje formát a dostupnost adresy. O dalším postupu rozhodne server podle tabulky výše.
3. **Gmail nebo ověřený Workspace.** Po souhlasu uložit účet s potvrzeným e-mailem a vazbou. Stejný pokus přejde do fáze „připraveno k autorizaci“. Pokračovat [obnovením autorizace](#průběh-přihlášení-k-propojenému-účtu) přes `/connect/authorize?resume=<flow>` bez SMTP, opisování kódu nebo druhého přihlášení.
4. **Adresa vyžadující ověření.** Ukončit původní autorizaci, odstranit dočasnou cookie a záznam v kartě. Pro ověřenou externí identitu a normalizovanou adresu vytvořit samostatný časově omezený registrační pokus vázaný na prohlížeč. Přes `EmailService` poslat jednorázový odkaz. GET pouze zobrazí potvrzení. Až výslovný POST s ověřeným odkazem a vazbou na pokus účet založí. Při opětovném odeslání zneplatnit starý odkaz a omezit počet odeslání. Po dokončení nabídnout nové přihlášení. Stávající potvrzovací odkaz pro registraci heslem vyžaduje už uloženého uživatele a zůstává samostatný.

**Společné uložení pro obě větve.** Před zápisem atomicky převzít platný pokus a znovu ověřit dostupnost e-mailu i vazby včetně smazaných účtů. V jedné transakci `IUnitOfWork` založit přes `UserRepository` uživatele s `UserName = Email`, `EmailConfirmed = true` a `UserManager.CreateAsync(user)` bez hesla. Přidat vazbu přes [AddLoginAsync](https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.identity.usermanager-1.addloginasync?view=aspnetcore-10.0). Chyba či souběh nesmí zanechat účet bez vazby. Nepřebírat role od poskytovatele.

### Propojení a smazání účtu

- **Přidání dalšího způsobu přihlášení.** Uživatel v přihlášeném účtu zvolí „Propojit Google“ nebo „Propojit Facebook“. Chráněná akce přes `ApiAccess` po novém ověření dosavadním způsobem připraví jednorázový pokus pro propojení. Host ho sváže s místním ID, aktuální relací, security stampem a cílovým poskytovatelem. Po návratu ověří trvající platnost relace, shodu pokusu a výslovné potvrzení uživatele. `AddLoginAsync` přidá vazbu ke stávajícímu účtu. Google i Facebook tak vedou na stejné místní `sub`. Tento postup nevydává nový přihlašovací kód.
- **Smazání účtu bez hesla.** Vyžádat nové ověření již propojenou identitou. Výsledek musí odpovídat uživateli, relaci a účelu smazání. Tiché obnovení relace samo nestačí. Pokud poskytovatel nedoloží čerstvé ověření, vyžádat potvrzení odkazem na místní e-mail. Až výslovné potvrzení přes chráněný `DELETE /api/v1/auth/delete-user` spotřebuje krátkodobý důkaz a provede stávající smazání, změnu stampu a zrušení relací. Samotný callback nesmí účet smazat. U účtu s heslem zůstává současná kontrola hesla.

### Chyby, souběh a ochrana údajů

- **Zrušení a chyba poskytovatele.** [OnAccessDenied a OnRemoteFailure](https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.authentication.remoteauthenticationevents?view=aspnetcore-10.0) mohou nastat před interním callbackem. Ukončit odpovídající pokus, pokud je bezpečně rozpoznaný, a vyčistit jeho dočasné údaje. Nepřebírat neověřené ID z chybové query. Bez ověřeného kontextu nechat záznam vypršet.
- **Vypršení, restart a opakování.** Expirovaný, spotřebovaný nebo neznámý pokus odmítnout. Restart jedné instance zneplatní rozpracované pokusy v paměti. Více instancí potřebuje společné klíče Data Protection a sdílené úložiště s atomickými přechody. Zachovat limit úložiště a obsluhu jeho zaplnění.
- **Dvě karty.** `sessionStorage` patří kartě, ale dočasná cookie je společná. Při neshodě `flow` a cookie odmítnout návrat bez přihlášení nebo propojení cizího účtu. Nemazat pokus jiné karty. Nové kliknutí vždy získá novou transakci.
- **Návrat při chybě.** Pro web použít pevnou cestu `/login` a povolený stav pro lokalizovanou zprávu, například `external_cancelled`, `external_expired` nebo `external_failed`. V Blazoru odstranit příslušný rozpracovaný pokus i při návratu mimo `LoginCallback`. Navenek neprozrazovat blokaci, smazání ani vlastníka vazby. Nevypisovat původní chybový text poskytovatele.
- **HTTP.** U citlivých odpovědí nastavit `Cache-Control: no-store` a `Referrer-Policy: no-referrer`. Přesný `Origin` kontrolovat u formulářů z vlastního webu. Návrat od poskytovatele chrání jeho handler korelací a kontrolou stavu. Nikam nelogovat kódy, tokeny, cookies, verifier, tajné klíče ani celé návratové URL. Odhlášení z PublicSafetyHub ukončí místní relaci a zachová propojení.

## Postup implementace

Postupovat po jednom bodu. Všechny položky níže jsou plánované. Každý bod uvádí konkrétní změnu a výsledek, který se má před pokračováním ověřit. První funkční verzi Googlu lze ve vývoji vyzkoušet po kroku 10. Facebook přichází až po dokončení společné správy účtů.

Po každém kroku s úpravou kódu zkontrolovat změny a z kořene repozitáře sestavit Host včetně Blazoru. Příkaz nespouští vývojový databázový kontejner.

```powershell
dotnet build PublicSafetyHub.Host/PublicSafetyHub.Host.csproj -p:StartDevelopmentDatabase=false
```

Očekávaný výsledek je sestavení bez chyb. Nepřidávat testy ani testovací závislosti. Kontroly v prohlížeči provádět až u zapojených funkcí. Do předání kroku uvést provedené kontroly i to, co zůstává neověřené. Při vývoji ponechat poskytovatele v produkci vypnuté.

### A. Příprava Hostu

- [ ] **1. Přidat konfiguraci poskytovatelů.** V `PublicSafetyHub.Core/Configurations` přidat `IExternalAuthOptions` a `ExternalAuthOptions`. Načíst je v [DependencyInjectionExtension](../PublicSafetyHub.Host/BuilderExtensions/DependencyInjectionExtension.cs) přes `RegisterConfigurations`. Ověřit, že s oběma přepínači `false` Host nevyžaduje externí klíče a přihlášení heslem funguje.
- [ ] **2. Připravit Google ve vývoji.** Zaregistrovat vývojovou adresu z tabulky, nastavit User Secrets Hostu a v `PublicSafetyHub.Host.csproj` přidat `Microsoft.AspNetCore.Authentication.OpenIdConnect` ve verzi odpovídající ASP.NET Core projektu. V [AuthServiceCollectionExtension](../PublicSafetyHub.Host/BuilderExtensions/AuthServiceCollectionExtension.cs) zapojit `Identity.External` a schéma `Google`. Ověřit, že samotná externí cookie nestačí pro `ApiAccess` a v klientských souborech nejsou tajné údaje.
- [ ] **3. Oddělit druhy transakcí.** Rozšířit [AuthTransactionService](../PublicSafetyHub.Application/Services/AuthTransactionService.cs), `IAuthTransactionService` a modely v `ApplicationModels` o účel, fázi, `flow`, poskytovatele a expiraci. Uchovat původní parametry. Kontrolou ověřit, že přechody jsou atomické, nesprávná fáze selže a externí `tx` nelze použít jako místní `transaction_id`.
- [ ] **4. Zpřístupnit povolené možnosti.** V [AuthController](../PublicSafetyHub.Host/Controllers/AuthController.cs) přidat anonymní `GET /api/v1/auth/external/providers`. Vrací jen seznam názvů zapnutých schémat. Ověřit odpovědi `[]` a `["Google"]`. Vypnutí poskytovatele musí vynutit i server při startu přihlášení.

### B. Přihlášení přes Google

- [ ] **5. Zahájit přesměrování.** Přidat anonymní `POST /api/v1/auth/external/start` a mapování na `Challenge` v Hostu. Application převezme původní transakci a připraví `tx`. Ověřit odmítnutí cizího originu, duplicitních polí, neznámého poskytovatele, `returnUrl` a opakovaného použití ID.
- [ ] **6. Zpracovat návrat a zrušení.** Zapojit anonymní `GET /api/v1/auth/external/callback`, kontrolu cookie, `flow`, schématu a externího klíče. Obsloužit `OnAccessDenied` a `OnRemoteFailure`. Do zapojení dalších kroků pokus bezpečně ukončit. Ověřit, že chyba ani zrušení nevytvoří účet, kód ani webovou relaci.
- [ ] **7. Vyhledat místní účet.** V [serverové AuthService](../PublicSafetyHub.Application/Services/AuthService.cs) rozlišit aktivní vazbu, nedostupný účet a neznámou identitu. Do `IUserRepository` a [UserRepository](../PublicSafetyHub.Data/Repositories/UserRepository.cs) doplnit kontrolu obsazenosti vazby včetně smazaných účtů. Ověřit, že shodný e-mail nemůže sám vybrat účet pro přihlášení.
- [ ] **8. Obnovit autorizaci.** Doplnit větev `resume` v middleware a předání výsledku do `AuthService` přes `IUserContext`. Sdílet s přihlášením heslem sestavení místního principalu a vytvoření autorizace. Ověřit, že běžný GET vrací JSON, pouze ověřené pokračování vydá kód a změna stampu či opakovaný návrat ho zablokuje.
- [ ] **9. Přidat tlačítko do Blazoru.** V [Login.razor](../PublicSafetyHub.Blazor/Pages/Login.razor) zobrazit jen dostupné poskytovatele. V klientské `IAuthService` a `AuthService` připravit transakci a samostatný formulář. Doplnit úklid pokusu a lokalizaci v `AuthMessages.resx` a `AuthMessages.en.resx` pro klienta i server. Ověřit odchod ve stejné kartě bez vyplnění hesla, zrušení a nový pokus.
- [ ] **10. Dokončit registraci Gmailu a Workspace.** Postupovat ve třech dílčích změnách.
  1. V Application vyhodnotit [pravidla pro e-mail](#kdy-ověřit-e-mail) z ověřeného tokenu. Změněnou adresu a cizí schránku bez `hd` zatím nepřijmout bez potvrzení.
  2. Do `IUserRepository` a `UserRepository` přidat `CreateUserAsync(UserEntity user)`. Uložení uživatele a vazby musí být atomické i při souběhu.
  3. Zapojit `PublicSafetyHub.Blazor/Pages/ExternalRegister.razor`, GET pro předvyplnění, POST pro souhlas a pokračování přes `resume`. Ověřit první i další přihlášení bez SMTP, jediný účet, stejný místní identifikátor a funkční obnovu i odhlášení.

### C. Ostatní adresy a správa účtu

- [ ] **11. Potvrdit další adresy odkazem.** Rozšířit `IEmailService`, [EmailService](../PublicSafetyHub.Application/Services/EmailService.cs) a registrační formulář o samostatné potvrzení externí registrace. Ověřit Google s cizí schránkou bez `hd`, změnu předvyplněné adresy, chybějící adresu, chybu SMTP, expiraci a opakované otevření odkazu. Bez platného potvrzení se účet neuloží.
- [ ] **12. Propojit existující účet.** V nastavení účtu v Blazoru a v `AuthController` přidat chráněnou přípravu a potvrzení propojení. Pro přesměrování použít jednorázový pokus s účelem propojení. Ověřit zachování ID, rolí a historie. Změna relace nebo vazba patřící jinému uživateli musí operaci zastavit.
- [ ] **13. Umožnit smazání účtu bez hesla.** Doplnit nové ověření propojené identity, `DeleteUserRequest`, [DeleteUserRequestValidator](../PublicSafetyHub.Application/Validators/DeleteUserRequestValidator.cs) a `AuthService.DeleteUserAsync`. Ověřit, že pouhé vynechání hesla nestačí, důkaz nejde použít dvakrát a po smazání selže obnova všech relací. U místního účtu dál vyžadovat heslo.

### D. Facebook a nasazení

- [ ] **14. Připojit Facebook.** Nastavit aplikaci v Meta, přidat odpovídající `Microsoft.AspNetCore.Authentication.Facebook` do Hostu a zaregistrovat `AddFacebook()`. Použít společné kroky 3–13. Ověřit přihlášení s e-mailem i bez něj, odmítnutí souhlasu a přístup přes Google i Facebook ke stejnému výslovně propojenému účtu.
- [ ] **15. Ověřit nasazení.** Prověřit veřejné HTTPS adresy, konfiguraci proxy, dostupnost klíčů Data Protection a odstranění citlivých údajů z logů. V prohlížeči ověřit dvě karty, návrat po restartu, obnovu stránky, odhlášení, vypnutí jednoho poskytovatele i [původní přihlášení](#provozní-ověření-současného-přihlášení). V UI zkontrolovat češtinu, angličtinu, mobilní i desktopovou šířku, klávesnici a chyby konzole. Zapínat každého poskytovatele zvlášť.
