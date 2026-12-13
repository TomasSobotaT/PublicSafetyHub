# Authorization Code Flow s PKCE

Server používá OpenIddict 7.9.0 a Identity pro účty a ověření hesla. Web i nativní mobil používají samostatné veřejné klienty Authorization Code Flow s povinným PKCE **S256**. Host obsluhuje autorizaci, výměnu kódu i obnovu tokenů. Blazor umí obnovit webovou relaci a předat role komponentám. Společný přihlašovací formulář, návratové stránky a napojení menu jsou plánované.

## Registrace klientů

`AuthOptions.Clients` obsahuje původní `public-safety-hub`, webový `public-safety-hub-web` a mobilní `public-safety-hub-mobile`. Obecné `appsettings.json` nastavuje produkční issuer `https://publicsafetyhub.runasp.net/` a povoluje webového klienta s callbackem `https://publicsafetyhub.runasp.net/authentication/login-callback`. `appsettings.Development.json` oba údaje přepisuje pro origin `https://localhost:7102/`. Položky klientů ve vývojovém souboru mají stejné pořadí jako v obecném, protože ASP.NET Core sloučí hodnoty pole podle indexu. Příklad ukazuje ilustrační adresy na společném originu a nativní callback:

```json
{
  "AuthOptions": {
    "Issuer": "https://web.example.cz/",
    "Clients": [
      {
        "ClientId": "public-safety-hub-web",
        "Enabled": true,
        "RedirectUris": [ "https://web.example.cz/authentication/login-callback" ],
        "Scopes": [ "roles", "offline_access", "public-safety-hub-api" ]
      },
      {
        "ClientId": "public-safety-hub-mobile",
        "Enabled": true,
        "RedirectUris": [ "cz.example.publicsafetyhub:/oauth2redirect" ],
        "Scopes": [ "openid", "roles", "offline_access", "public-safety-hub-api" ]
      }
    ]
  }
}
```

Issuer musí být veřejný HTTPS origin bez další cesty, query, fragmentu a user information. Stabilní RSA privátní podpisový a 32bajtový šifrovací klíč nadále patří do user secrets nebo prostředí a musí být společné pro všechny instance. Výchozí životnosti zůstávají 15 minut a 14 dnů. Změna konfigurace vyžaduje restart.

Callbacky musí být přesné absolutní HTTPS adresy nebo nativní schémata s obrácenou doménou. HTTP, wildcardy, fragmenty a user information jsou odmítnuté. Pro MAUI zaregistrujte vlastní schéma také v OS; pokud aplikace má ověřené HTTPS app/universal links, upřednostněte je.

Inicializátor vytváří nebo aktualizuje konfigurované registrace na místě: přepíše public typ, callbacky, oprávnění i PKCE požadavek a odstraní původní password oprávnění. Zapnuté klienty opravňuje k authorization/token, authorization_code/refresh_token, response type code a příslušným scopes. Vypnutý klient má prázdná oprávnění a nemůže provést nové přihlášení ani výměnu tokenů. Pro vypnutí spravované registrace ji ponechte v konfiguraci s `Enabled=false`; pouhé odstranění položky nemaže jiné databázové registrace. Host i TokenService navíc vyžadují zapnutého konfigurovaného klienta.

Migrace nevyžaduje smazání databáze. Při ověřování nad existující DB vypněte původní `DevelopmentDatabase:Enabled`, které při startu v Development databázi samostatně resetuje.

Scope `public-safety-hub-api` je povinný a web vyžaduje také `offline_access` pro obnovu relace. Další scopes se řídí klientskou konfigurací. OpenIddict pro `openid` a `offline_access` nevyžaduje scope permissions. Aplikace proto kontroluje jejich konfigurovaný allowlist výslovně.

Blazor bude na stejném originu jako backend a nativní mobilní aplikace nepodléhá prohlížečovému CORS. Aplikace proto neregistruje CORS politiku ani CORS middleware. Přesné callbacky jsou nadále povinné pro ověření OAuth návratové adresy; s CORS nejsou propojené.

## První přihlášení

1. Klient vytvoří samostatné náhodné hodnoty `state` a `code_verifier`. Pro Blazor jejich krátkodobé uložení v `sessionStorage` a výměnu kódu zajistí klientská `AuthService`. Mobil si rozpracovaný pokus drží ve své aplikaci a otevře přihlašovací stránku v systémovém prohlížeči nebo systémové autentizační relaci. Stránka připraví autorizační transakci přes `GET /connect/authorize` s klientovým `client_id`, přesnou `redirect_uri`, `response_type=code`, scopes, `state`, `code_challenge` a `code_challenge_method=S256`. Při použití OIDC se zpracuje také `nonce`.
2. OpenIddict validuje požadavek. Server uloží původní validované parametry pod náhodným 256bitovým ID nejvýše na pět minut a vrátí JSON `AuthorizationTransactionResponse` s `transactionId`. Backend nevytváří HTML ani UI; uživatelskou interakci doplní budoucí Blazor na originu issueru.
3. Password POST na `/connect/authorize` vyžaduje HTTPS, veřejný origin issueru, přesnou jednohodnotovou hlavičku `Origin` issueru, tělo `application/x-www-form-urlencoded` a platnou transakci. Pro přihlášení obsahuje přesně `transaction_id`, `intent=login`, `email`, `password`; pro registraci `intent=register` navíc `confirm_password`. Jde o síťový formát těla, nikoli serverový HTML formulář. Chybějící, `null` i cizí Origin, query parametry, duplicitní pole nebo jakékoli další pole jsou odmítnuté. Limit těla je 16 KiB. Pravidla pro Origin se nevztahují na úvodní navigaci GET z klienta.
4. Transakce se atomicky spotřebuje před ověřením hesla. Middleware obnoví OpenIddictu původní protokolový formulář; klient, callback, scopes, state, nonce i PKCE se tak nemohou změnit. Heslo předá pouze aktuální controller akci, nikdy pokračovacímu OAuth požadavku, URL ani transakčnímu úložišti. OpenIddict celý obnovený požadavek znovu validuje.
5. Identity `CheckPasswordSignInAsync(..., lockoutOnFailure: true)` zachová lockout a kontroly účtu. Při neúspěchu služba vrátí `ApplicationResult` s chybou a Host ji převede na `ProblemDetails`. Blazor může přes `IToastService` zobrazit zprávu z odpovědi. Společná obsluha HTTP odpovědí rozpozná také jednotlivé validační chyby a popis chyby OpenIddictu. Když odpověď nemá zprávu, použije text „Došlo k chybě.“ Prázdná úspěšná odpověď, například výsledek odhlášení, se zpracuje jako úspěch. Před opakováním přihlášení si Blazor vyžádá novou transakci. Při úspěchu OpenIddict vydá kód a přesměruje na registrovanou návratovou adresu.

Všechny autentizační endpointy jsou v `AuthController`: neversionované GET/POST `/connect/authorize` mají neutrální verzi jen na příslušných akcích, ostatní API zachovává verzi 1.0. Application `AuthService` připravuje transakce, získává aktuální požadavek přes IHttpUserContext, kontroluje klienta/scopes a řídí registraci s přihlášením. Transakční úložiště je rovněž Application služba. Controller pouze převádí ApplicationResult přes ToActionResult nebo provede nezbytné OpenIddict SignIn/Forbid. Výsledky Application neobsahují MVC typy. Middleware zajišťuje HTTP ochranu před protokolovou validací; jeho chyby také používají ResultHelper/ApplicationResult a stejný převod do ProblemDetails.

Při `intent=register` server vytvoří účet s `EmailConfirmed = false` a vrátí `200 OK` s prázdným tělem. Tím registrace končí. Autorizační kód vzniká až v samostatném přihlašovacím požadavku. Registrační údaje zůstávají v těle formuláře mimo uložené OAuth parametry.

### Povinné potvrzení e-mailu při registraci

Host registruje token providery Identity a obsluhuje `GET /api/v1/auth/confirm-email?userId=…&confirmationCode=…`. Parametr `confirmationCode` obsahuje token Identity zakódovaný jako Base64URL z jeho UTF-8 bajtů. Identity ověří účel, platnost a vazbu tokenu na účet. Host přesměruje na `/prihlaseni` s výsledným stavem pro toast.

1. Formulář `/registrace` odešle e-mail, heslo a potvrzení hesla v nové jednorázové transakci. Po uložení nepotvrzeného účtu `EmailService` vytvoří časově omezený odkaz z `AuthOptions:Issuer` a předá zprávu existujícímu SMTP odesílání. Po přijetí zprávy SMTP serverem stránka vyzve uživatele ke kontrole pošty. Při neúspěšném nebo nejasném odeslání vrátí Host HTTP 503 s kódem `email_confirmation_send_failed`. Účet zůstane uložený a stránka nabídne nové odeslání odkazu.
2. Po ověření správného hesla vrátí místní přihlášení nepotvrzenému účtu HTTP 403 s kódem `email_confirmation_required`. Blazor nabídne nové odeslání po odmítnutém přihlášení i po návratu z neplatného potvrzovacího odkazu. Autorizační kód vznikne až po potvrzení adresy a novém přihlášení.
3. Po potvrzení adresy může uživatel zahájit nové přihlášení. Potvrzovací odkaz má vlastní token. Původní krátkodobá OAuth transakce byla spotřebována při odeslání registrace.

Při validační chybě server vrátí `ProblemDetails`. Chyba s kódem `email_already_registered` nabídne ve formuláři nové odeslání odkazu. Nový pokus o registraci vyžaduje novou transakci z GET. Kontrola obsazeného e-mailu zahrnuje i smazané účty. Registraci obsluhuje soukromá metoda `AuthService` v rozpracované autorizaci s `intent=register`.

Anonymní `POST /api/v1/auth/resend-confirmation` přijímá JSON s polem `email`. `AuthService` během požadavku zavolá `EmailService` jen pro existující nepotvrzený, nesmazaný a neblokovaný účet, nejvýš jednou za pětiminutové okno na účet. Pokud SMTP zprávu nepřijme nebo přijetí nelze ověřit, endpoint vrátí HTTP 503 s kódem `email_confirmation_send_failed` a Blazor zobrazí chybu. Při přijetí zprávy nebo přeskočení pokusu vrací prázdné HTTP 200. Výsledek SMTP je i v logu. Chybný vstup vrací HTTP 400 a překročení limitu podle IP HTTP 429. Limit na účet je v paměti jedné instance Hostu a restartem se vynuluje.

Samotné ověření hesla proběhne bez Identity cookie. Ochranu POSTu proti CSRF zajišťuje přesný `Origin` a náhodná serverová transakce s krátkou platností a atomickým spotřebováním. Odpovědi mají `no-store` a zákaz vložení do rámce. Cookie webové relace vzniká až při výměně kódu webovým klientem.

Blazor má webovou přihlašovací stránku `/prihlaseni` na originu issueru. `GET /connect/authorize` vrací JSON s transakcí. Blazor odešle přihlašovací POST přes `fetch`. Při chybě ponechá uživatele ve formuláři a při úspěchu přejde na `/authentication/login-callback`. Tam ověří `state`, spotřebuje uložený pokus a vymění kód za access token. Token uloží do paměti, prohlížeč přijme cookie webové relace a Blazor nahradí návratovou adresu v historii úvodní stránkou. Napojení nativního klienta je samostatný krok.

Pro S256 se `code_verifier` vytvoří jako Base64URL bez výplně z 32 kryptograficky náhodných bajtů. `code_challenge` je Base64URL bez výplně z výsledku SHA‑256 nad ASCII textem verifieru. Při zahájení autorizace klient posílá challenge, při výměně kódu původní verifier. [PKCE, RFC 7636](https://www.rfc-editor.org/rfc/rfc7636.html#section-4.1) · [Nativní přihlášení, RFC 8252](https://www.rfc-editor.org/rfc/rfc8252.html#section-6)

`prompt=none` vrací `login_required`. `prompt=login` i další nová interaktivní autorizace vyžadují nové ověření uživatele. Refresh probíhá bez interakce.

Úložiště má limit 4096 transakcí na instanci, expirované položky čistí při vytváření dalších a při zaplnění vrátí 503. Restart zneplatní rozpracované pokusy. Při více instancích musí přípravný GET i přihlašovací POST pracovat se stejnou transakcí. Pro distribuovaný provoz lze použít sdílené úložiště s atomickým spotřebováním. Cookie webové relace vzniká až po výměně kódu, tedy po dokončení této transakce.

Za proxy nastavte důvěryhodné forwarded headers před routováním: aplikace musí vidět veřejné HTTPS schéma/Host a skutečnou IP pro limiter. Nedůvěřujte libovolným forwarded hlavičkám. Na proxy i v telemetrii vypněte logování těl login/token požadavků a redigujte kódy, verifier, hesla i tokeny. Aplikace přihlašovací údaje neloguje.

## Tokeny a API

Obě adresy token endpointu zůstávají: POST `/api/v1/auth/token` a `/api/v1.0/auth/token`; discovery publikuje první. Pro výměnu kódu odešle klient `grant_type=authorization_code`, `client_id`, `code`, původní `redirect_uri` a `code_verifier`. OpenIddict kontroluje binding klienta, callback, PKCE, platnost a jednorázovost kódu. `password` grant a `plain` challenge nejsou podporované.

TokenService přebírá autentizovaný principal kódu/refresh tokenu ze serverového schématu. Zachovává protokolový kontext včetně nonce, ověřuje relaci, účet, blokaci/lockout a security stamp a obnovuje role z databáze. Stamp se nedostává do veřejných claims. Application vrací `TokenExchangeResult`; Host provádí `SignIn`/`Forbid`.

Refresh token se vydává při udělení `offline_access`. Mobil ho uloží do zabezpečeného úložiště zařízení a obnovuje přes token endpoint s `grant_type=refresh_token`, `client_id`, `refresh_token` a případně užším `scope`. Nový refresh token nahradí předchozí. Bez scope se zachová původní množina. Rozšíření scopes je odmítnuté a platí i aktuální allowlist klienta. Rotace OpenIddict je zapnutá a reuse leeway je nula.

Při webové výměně odebere Host refresh token z odpovědi, ochrání ho pomocí ASP.NET Core Data Protection a uloží k webové relaci v PostgreSQL. Prohlížeč dostane access token a cookie `HttpOnly`, `Secure`, `SameSite=Strict` s náhodným identifikátorem relace. Blazor používá `POST /api/v1/auth/web/refresh` s prázdným formulářovým tělem. Host zkontroluje `Origin`, použije serverový refresh token a při úspěchu uloží jeho novou hodnotu. Transakce nad relací koordinuje souběžnou obnovu a odhlášení. Produkční složka `../private/keys` nastavuje perzistenci klíčů Data Protection. Explicitní ochrana klíčů na disku zůstává úkolem pro produkční nasazení.

Chráněné API má jedinou politiku `ApiAccess` s explicitním validačním schématem OpenIddict, audience a scope `public-safety-hub-api`. Token se získává jen z `Authorization: Bearer ...`; cookie, query ani body ho nenahradí. Veřejné články a registrace zůstávají anonymní. Access token patří do API, ID token identifikuje uživatele klientovi a refresh token patří pouze na token endpoint.

`POST /api/v1/auth/logout` pod platným access tokenem odvolá autorizaci i všechny tokeny dané relace. `DELETE /api/v1/auth/delete-user` odvolá všechny relace a tokeny uživatele a změní security stamp. API nadále kontroluje záznamy tokenů i autorizací, takže platná JWT signatura po revokaci nestačí.

`POST /api/v1/auth/web/logout` používá cookie webové relace a vyžaduje stejný HTTPS origin jako přihlášení. Po odvolání autorizace a jejích tokenů vrací HTTP 200 s prázdným tělem a smaže cookie. Stejně skončí opakované odhlášení bez platné relace. Při souběžné změně autorizace, která znemožní odvolání, vrátí HTTP 409 a prohlížeč může odhlášení zopakovat se stejnou cookie.

## Role v Blazor WASM

Web má nakonfigurované scopes `roles offline_access public-safety-hub-api`. `WebAuthenticationStateService` čte přímo access token z paměti `AuthService`. Claim `sub` mapuje na identifikátor uživatele, `name` na uživatelské jméno a každou hodnotu `role` na samostatný role claim.

Uživatel s rolemi `PowerUser` a `Admin` splní obě kontroly `IsInRole`. Provider při změně tokenu upozorní `AuthorizeView` na nový stav. Komponenty role používají pro zobrazení webu. Server autorizuje operace z ověřeného access tokenu.

## Instalovatelný web

PWA bude samostatný frontendový krok na stejném originu. Zachová webové přihlášení a obnovu pomocí cookie. Service worker nesmí ukládat odpovědi autentizačních ani chráněných API endpointů do cache. Přihlášení v nativní aplikaci používá systémový prohlížeč a její vlastní registrovanou návratovou adresu i po zpřístupnění PWA. [Dokumentace Blazor PWA](https://learn.microsoft.com/aspnet/core/blazor/progressive-web-app/?view=aspnetcore-10.0)

## Rozsah ověření a provozní akceptace

Ověření této změny používá sestavení a kontrolu kódu podle pokynů projektu. Následující scénáře jsou předávací postup pro provozní ověření, nikoli tvrzení o provedených integračních kontrolách:

- Discovery `/.well-known/openid-configuration`: authorization endpoint `/connect/authorize`, kanonický token endpoint `/api/v1/auth/token`, granty authorization_code/refresh_token, response type code, scopes openid/roles/offline_access/API a pouze S256 v `code_challenge_methods_supported`; žádný password grant. Metadata tvoří standardní OpenIddict handlery ze server options.
- Ve webovém klientovi ověřit návrat s platným `state`, výměnu kódu, nastavení webové cookie, obnovu relace po načtení stránky a odhlášení. Na mobilu ověřit systémový prohlížeč, návrat do nativní aplikace, výměnu kódu a obnovu vlastním refresh tokenem.
- Ověřit přípravu autorizační transakce, odeslání formuláře, chybné či neshodné heslo a obsazený e-mail. U opakovaného pokusu ověřit nové transakční ID a odmítnutí starého.
- Po doplnění potvrzování e-mailu ověřit odmítnutí přihlášení nepotvrzenému účtu, odmítnutí neplatného nebo vypršelého odkazu a úspěšné přihlášení po potvrzení adresy.
- Zamítnout chybějící/plain challenge, chybný verifier, opakovaný kód, jiného klienta/callback, expirovanou nebo souběžně použitou transakci, podvržená OAuth pole/query a chybějící/null/cizí Origin. Neplatný klient/callback nesmí získat interaktivní transakci.
- Ověřit zobrazení pro dvě role `PowerUser` a `Admin`, jednu roli i účet bez rolí. Zkontrolovat nepřítomnost security stampu v ID a access tokenu.
- Ověřit API s Bearer tokenem a odmítnutí cookie samotné i tokenu v query/body. Po Logout musí selhat API i refresh odvolané relace, jiná relace zůstane platná; po DeleteUser selžou všechny. Smazaný, blokovaný či zamčený účet nesmí dostat nové tokeny.
- Inicializátor spustit opakovaně nad existující DB, změnit callback/scopes a vypnout klienta. Ověřit aktualizaci stejného záznamu bez resetu DB. Na společném originu ověřit discovery, webovou výměnu kódu a přístup k chráněnému API přes Bearer.

Reference: [PKCE](https://documentation.openiddict.com/configuration/proof-key-for-code-exchange), [oprávnění aplikací](https://documentation.openiddict.com/configuration/application-permissions), [claim destinations](https://documentation.openiddict.com/configuration/claim-destinations).

## User administration

Reusable OpenIddict-specific helpers live in Base/OpenIddictAuth (namespace PublicSafetyHub.Base.OpenIddictAuth); the AuthOptions configuration section retains its name.

The ApiAccess policy and Admin role protect these endpoints:

- GET /api/v1/admin/users: FilteredRequest<UserFilter> with SearchValue (case-insensitive email substring), IsBlocked, and standard validated pagination and sorting (Id, Email, CreatedAt, UpdatedAt, IsBlocked). Deleted users are excluded. Only the User DTO is projected; password hashes, stamps and other Identity internals are never returned.
- PUT /api/v1/admin/users/{id}/blocked: body {"isBlocked":true} blocks, false unblocks.
- DELETE /api/v1/admin/users/{id}: soft deletes an account.

Mutations return HTTP 200 on success, 404 for a missing/deleted user and 400 for invalid input. An administrator cannot block or delete their own account through these endpoints. Blocking or deleting updates the security stamp and revokes all authorizations and tokens within one UnitOfWork transaction. Unblocking does not reactivate revoked sessions.
