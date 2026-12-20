# Wiktor Zieliński - Sprawozdanie lab6

## Odpowiedzi na pytania z instrukcji

### Część B - Rejestracja, logowanie, wylogowanie (Sprawdź)

* **Rejestracja z hasłem `abc` (`result.Errors`):**
  Przy ustawieniach z części A (`RequiredLength = 8`, `RequireDigit = true`, `RequireUppercase = true`, `RequireNonAlphanumeric = false`) Identity odrzuca hasło i zwraca 3 komunikaty błędów:
  * `Passwords must be at least 8 characters.`
  * `Passwords must have at least one digit ('0'-'9').`
  * `Passwords must have at least one uppercase ('A'-'Z').`
  Po zmianie opcji w `Program.cs` (np. ustawieniu `o.Password.RequireNonAlphanumeric = true`) dochodzi kolejny komunikat: `Passwords must have at least one non alphanumeric character.`.
* **Ciasteczko `.AspNetCore.Identity.Application` (F12 -> *Application* -> *Cookies*):**
  Po zalogowaniu w przeglądarce pojawia się zaszyfrowane ciasteczko sesyjne z ustawioną flagą `HttpOnly` i `SameSite=Lax`. Po kliknięciu przycisku *Wyloguj* (`POST /Account/Logout`) serwer unieważnia je przez nagłówek `Set-Cookie` z przeszłą datą wygaśnięcia i ciasteczko znika z listy.
* **5 błędnych prób logowania (`lockoutOnFailure: true`):**
  Po 5 nieudanych próbach wpisania hasła `PasswordSignInAsync` zwraca wynik z `IsLockedOut = true` i na formularzu wyświetla się komunikat „Konto zablokowane.”. W tabeli `AspNetUsers` pole `LockoutEnd` ustawia się na czas za 5 minut (UTC).
* **Zapis hasła w tabeli `AspNetUsers`:**
  Hasło nie jest przechowywane w postaci jawnej. W kolumnie `PasswordHash` zapisany jest zakodowany w Base64 ciąg (zaczynający się od `AQAAAA...`), zawierający wygenerowaną losowo sól oraz skrót wyliczony algorytmem **PBKDF2** (HMAC-SHA512).

### Część C - Zadanie C1 (konfiguracja hasła)

W tym projekcie hasło startowe administratora (`Seed:AdminPassword`) zostało zapisane bezpośrednio w `appsettings.json` (zgodnie z ustaleniem z wykładowcą, żeby mógł łatwo uruchomić i ocenić projekt bez ręcznego konfigurowania *User Secrets* na swoim stanowisku). Na co dzień w produkcji takiego rozwiązania się nie stosuje – wtedy trzyma się je w *User Secrets* albo zmiennych środowiskowych.

### Część D - `[Authorize]`, role i polityka oparta na roszczeniach

**Czy jako zwykły użytkownik można wejść ręcznie na `/Book/Edit/1` po ukryciu przycisku w widoku?**
Nie. Samo ukrycie linku przez `@if (User.IsInRole("Admin"))` usuwa tylko element z HTML i nie zabezpiecza akcji. Po ręcznym wpisaniu adresu `/Book/Edit/1` w pasek przeglądarki żądanie blokuje dopiero atrybut `[Authorize(Roles = "Admin")]` na kontrolerze, który przekierowuje użytkownika na `/Account/AccessDenied`.

**Tabela dostępu (Sprawdź):**

| Adres | Anonim | `user@...` | `admin@...` |
| :--- | :--- | :--- | :--- |
| `/Book` | `200` | `200` | `200` |
| `/Book/Create` | `302` -> `/Account/Login?ReturnUrl=%2FBook%2FCreate` | `200` | `200` |
| `/Book/Edit/1` | `302` -> `/Account/Login?ReturnUrl=%2FBook%2FEdit%2F1` | `302` -> `/Account/AccessDenied?ReturnUrl=%2FBook%2FEdit%2F1` | `200` |
| `/Book/Delete/1` | `302` -> `/Account/Login?ReturnUrl=%2FBook%2FDelete%2F1` | `302` -> `/Account/AccessDenied?ReturnUrl=%2FBook%2FDelete%2F1` | `200` |
| `/Admin` | `302` -> `/Account/Login?ReturnUrl=%2FAdmin` | `302` -> `/Account/AccessDenied?ReturnUrl=%2FAdmin` | `200` |

*Uwaga: powyższa tabela przedstawia stan bazowy z Części D (przed wdrożeniem zadań dodatkowych z rolą `Editor` i własnością rekordu przez `CreatedBy`, opisanych na końcu sprawozdania).*

**Dlaczego w zakładce *Network* widać kod `302` zamiast `401` / `403`?**
Aplikacja używa uwierzytelniania opartego na ciasteczkach (*Cookie Authentication*), które jest przystosowane do obsługi w przeglądarce. Zamiast zwracać surowe kody `401 Unauthorized` (brak logowania) lub `403 Forbidden` (brak roli/roszczenia), handler ciasteczek zamienia je na przekierowanie `302 Found` na ścieżki skonfigurowane w `LoginPath` (`/Account/Login`) oraz `AccessDeniedPath` (`/Account/AccessDenied`), żeby użytkownik dostał formularz logowania albo czytelną stronę z informacją o braku uprawnień. Surowe `401`/`403` zwraca się w Web API (np. przy JWT).

### Część E - Atak XSS i Zadanie E1 (CSP)

* **Reflected XSS (`/Book/Xss`):**
  * Dla adresu `/Book/Xss?comment=<script>alert('XSS')</script>` Razor zakodował znaki specjalne – w zakładce *Elements* widać `&lt;script&gt;alert('XSS')&lt;/script&gt;`, więc kod wyświetlił się tylko jako tekst.
  * Po dodaniu `&unsafeMode=true` widok użył `@Html.Raw(ViewBag.Comment)` i przeglądarka wykonała `alert('XSS')`.
* **Stored XSS (`Book/Create` + `Book/Details`):**
  * Po zapisaniu książki z tytułem `<img src=x onerror=alert(document.cookie)>` standardowe `@Model.Title` na liście i w szczegółach bezpiecznie wyświetliło sam tekst.
  * Po tymczasowej zmianie w `Details.cshtml` na `@Html.Raw(Model.Title)` przeglądarka uruchomiła `alert(document.cookie)` (skrypt załadowany bezpośrednio z bazy). W okienku nie było jednak ciasteczka `.AspNetCore.Identity.Application`, bo ma ono flagę `HttpOnly` i JS nie ma do niego dostępu. Po teście przywrócono `@Model.Title`.
* **Wnioski (pkt 5):**
  * **Co chroni domyślnie:** zwykłe wypisywanie danych w Razorze (`@Model.Title`, `@ViewBag.Comment`) automatycznie koduje znaki HTML.
  * **Kiedy ochrona przestaje działać:** przy użyciu `@Html.Raw(...)`, wstawianiu danych użytkownika w JS przez `innerHTML` zamiast `textContent` oraz przy podawaniu niezweryfikowanego adresu od użytkownika w atrybutach typu `href="javascript:..."` (samo kodowanie HTML nie usuwa schematu `javascript:`).
  * **Jak ograniczać ryzyko:** zawsze zostawiać domyślne kodowanie w Razorze, ustawiać `HttpOnly` na ciasteczkach sesyjnych (chroni sesję przed kradzieżą przez JS) oraz wysyłać nagłówek `Content-Security-Policy`.
* **Zadanie E1 (`Content-Security-Policy`):**
  Po dodaniu middleware wysyłającego nagłówek `Content-Security-Policy: default-src 'self'; script-src 'self' https://cdnjs.cloudflare.com` otwarcie podatnego adresu z `&unsafeMode=true` nie wywołuje już okienka `alert`. W konsoli przeglądarki pojawia się błąd blokady CSP dla skryptu inline (`Refused to execute inline script because it violates the following Content Security Policy directive...`). Inline-owy skrypt z `Views/Book/Index.cshtml` został przeniesiony do osobnego pliku `wwwroot/js/book-index.js`, dzięki czemu działa poprawnie w ramach reguły `'self'`.

### Część F - Atak CSRF, token antyforgery i Zadanie F1

* **Ukryty token w formularzu `Create`:**
  Tag Helper `<form method="post">` automatycznie dopisał w HTML ukryte pole `<input name="__RequestVerificationToken" type="hidden" value="..." />`, a serwer wystawił powiązane ciasteczko `.AspNetCore.Antiforgery.*`.
* **Żądanie `POST /Book/Create` bez tokenu:**
  Wysłanie `POST` z dołączonym ciasteczkiem sesji admina (`.AspNetCore.Identity.Application`), ale bez pola `__RequestVerificationToken`, zostało odrzucone przez serwer z kodem **`400 Bad Request`**.
* **Symulacja ataku z `evil.html` (port `5110` -> aplikacja na `http://localhost:5106`):**
  * Przy aktywnym `[ValidateAntiForgeryToken]` na `DeleteConfirmed` strona `evil.html` wysłała formularz z ciasteczkiem admina, ale serwer zwrócił `400 Bad Request` i książka nie została usunięta.
  * Po tymczasowym zdjęciu `[ValidateAntiForgeryToken]` otwarcie `http://localhost:5110/evil.html` usunęło wybraną książkę bez wiedzy zalogowanego admina. Po teście atrybut przywrócono.
  * **Porównanie `SameSite=Lax` vs `SameSite=None`:** dla ciasteczek port nie zmienia „site”, więc `localhost:5110` i `localhost:5106` są *same-site* i ciasteczko przechodzi nawet przy `SameSite=Lax`. Przy żądaniu z innego hosta/schematu (np. `http://127.0.0.1:5110` na `https://localhost:7013`) domyślne `SameSite=Lax` blokuje wysłanie ciasteczka w `POST` (serwer przekierowuje na `/Account/Login`), natomiast po ustawieniu `SameSiteMode.None` (wymagającym HTTPS) ciasteczko znowu jest dołączane i wtedy jedyną ochroną pozostaje token antyforgery.
* **Dlaczego zwykły `GET` zmieniający stan (np. `GET /Book/Remove/4`) jest jeszcze gorszy?**
  * Do wywołania ataku nie trzeba nawet formularza ani JavaScriptu – wystarczy wstawić na dowolnej stronie lub w mailu tag `<img src="http://localhost:5106/Book/Remove/4">` albo zwykły link.
  * `SameSite=Lax` nie blokuje ciasteczek dla zwykłej nawigacji metodą `GET`, więc atak działa również z zupełnie innej domeny.
  * Globalny `AutoValidateAntiforgeryTokenAttribute` nie sprawdza żądań `GET`, ponieważ według specyfikacji HTTP metoda `GET` ma być bezpieczna i nie zmieniać stanu.
  * Nawet bez ataku taki link mogą przypadkowo wywołać mechanizmy wstępnego ładowania stron w przeglądarce (*prefetch*) lub podgląd linków w komunikatorach.
* **Dlaczego token antyforgery nie chroni przed XSS?**
  Token CSRF zakłada, że obca strona nie może odczytać zawartości naszego formularza (chroni to *Same-Origin Policy*). Przy podatności XSS złośliwy skrypt wykonuje się bezpośrednio w kontekście naszej własnej domeny, więc bez problemu odczytuje wartość pola `__RequestVerificationToken` z DOM (lub pobiera ją przez `fetch`) i wysyła w pełni poprawne żądanie `POST` razem z tokenem i ciasteczkiem sesyjnym.
* **Zadanie F1 (globalny `AutoValidateAntiforgeryTokenAttribute` i wpływ na REST API w Lab 7):**
  Dodanie `o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute())` w `AddControllersWithViews` zabezpiecza automatycznie wszystkie akcje modyfikujące stan (`POST`, `PUT`, `PATCH`, `DELETE`) w kontrolerach MVC, nawet jeśli gdzieś zabraknie `[ValidateAntiForgeryToken]`.
  * **Wpływ na REST API:** klienci API (Postman, aplikacje mobilne, SPA) nie korzystają z widoków Razor i nie wysyłają pola `__RequestVerificationToken`, przez co żądania `POST`/`PUT`/`PATCH`/`DELETE` do kontrolerów API zaczną zwracać `400 Bad Request`.
  * **Rozwiązanie:** oznaczenie kontrolera API atrybutem `[IgnoreAntiforgeryToken]` oraz uwierzytelnianie API tokenem **JWT** przesyłanym w nagłówku `Authorization: Bearer ...` zamiast ciasteczek. Ponieważ przeglądarka nie dokleja takiego nagłówka automatycznie do obcych żądań (w przeciwieństwie do `Cookie`), podatność CSRF dla bezstanowego API z JWT nie występuje.

### Zadania do samodzielnego wykonania

1. **`Account/Manage` (zmiana hasła):** dodano model `ChangePasswordViewModel`, akcje `Manage` (`GET` i `POST` z `[Authorize]`) w `AccountController` korzystające z `_users.ChangePasswordAsync(...)` oraz `_signIn.RefreshSignInAsync(user)`, widok `Views/Account/Manage.cshtml` oraz link na nazwie zalogowanego użytkownika w `_LoginPartial.cshtml`.
2. **Rola `Editor` i polityka `CanEdit`:** w `DbSeeder` dodano inicjalizację roli `Editor` (wraz z kontem testowym `editor@bookstore.local`), w `Program.cs` zdefiniowano politykę `CanEdit` (`p.RequireRole("Admin", "Editor")`), a na akcjach `Edit` w `BookController` oraz w widokach zaktualizowano warunki dostępu.
3. **`IAuthorizationHandler` i pole `CreatedBy` (nieobowiązkowe):** dodano pole `CreatedBy` do encji `Book` (wraz z migracją i zabezpieczeniem przed nadpisywaniem na `null` w `EfBookService.UpdateAsync`), zapis nazwy użytkownika w `BookController.Create`, klasę `BookOwnerAuthorizationHandler` dziedziczącą po `AuthorizationHandler<BookOwnerRequirement, Book>` oraz weryfikację przez `IAuthorizationService.AuthorizeAsync(User, book, "BookOwner")` w akcjach `Edit`.