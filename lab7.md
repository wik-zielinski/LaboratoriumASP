# Wiktor Zieliński - Sprawozdanie lab7

## Odpowiedzi na pytania z instrukcji

### Wymagania wstępne

W `Program.cs` dopisałem brakującą politykę `GravityWrite` (dla ról `Admin` i `Editor`) i dodałem `[Authorize(Policy = "GravityWrite")]` do akcji zapisu/edycji/usuwania w kontrolerach obszaru `Gravity`.

Przed zmianami `/Gravity/Books/Create` ładowało z bazy całą tabelę wydawców (2264 elementy `<option>`), więc kod HTML strony był niepotrzebnie duży, a szukanie konkretnego wydawcy na liście było niewygodne.

### Część A - Projekt endpointu (Zadanie A1)

* **Dlaczego nie stosujemy żądania `GET /api/gravity/publishers/harper`?**
  W REST kolejny segment ścieżki po nazwie kolekcji (`/publishers/{id}`) służy do wskazania konkretnego zasobu po jego identyfikatorze, np. `/api/gravity/publishers/882`. Słowo `harper` nie jest ID wydawcy, tylko filtrem na kolekcji, więc powinno iść w query string (`?name=harper&limit=20`). Gdyby wrzucić filtr do ścieżki, kolidowałby z trasą po ID, robiłby problemy ze spacjami czy ukośnikami w nazwach i trudniej byłoby dokładać kolejne parametry jak `limit`.
* **Dlaczego żądanie nie jest typu `POST /api/gravity/publishers/search` z filtrem w ciele żądania?**
  Wyszukiwanie tylko odczytuje dane i nic nie zmienia na serwerze. Metoda `GET` jest bezpieczna, idempotentna i można ją cache'ować. `POST` służy do tworzenia zasobów albo operacji zmieniających stan, a dokładanie czasownika `/search` do adresu nie pasuje do podejścia REST, gdzie URL określa zasób, a metodę działania mówi sam czasownik HTTP.
* **Kiedy `404` byłoby właściwe?**
  `404 Not Found` zwracamy wtedy, gdy ktoś pyta o konkretny, nieistniejący zasób, np. `GET /api/gravity/publishers/999999`, albo wchodzi na zły adres URL. Przy filtrowaniu kolekcji (`?name=xyzqw`) sama kolekcja istnieje, tylko nic nie pasuje do wzorca, więc poprawny wynik to `200 OK` i pusta tablica `[]`.

### Część B i B1 - Kontroler API i 401 zamiast 302

Dodałem kontroler `PublishersApiController` w `Areas/Gravity/Controllers/Api/` (dziedziczy po `ControllerBase`, z atrybutami `[ApiController]`, `[Route("api/gravity/publishers")]`, `[Authorize]`). Zamiast encji `Publisher` zwraca DTO `PublisherOptionDto(int Id, string Name)`, dzięki czemu nie ma problemu z cyklem serializacji (`Publisher` <-> `Book`), a w logach SQL widać `SELECT` tylko dla dwóch kolumn (`publisher_id`, `publisher_name`). Do filtrowania użyłem `EF.Functions.Like`, bo `Contains` w SQLite tłumaczy się na `instr()`, które rozróżnia wielkość liter.

W `Program.cs` w `ConfigureApplicationCookie` podpiąłem zdarzenia `OnRedirectToLogin` i `OnRedirectToAccessDenied` przez pomocniczą metodę `ApiAwareRedirect`, żeby dla ścieżek `/api/...` serwer zwracał `401` i `403` zamiast przekierowania `302` na formularz logowania. Dodatkowo zawęziłem `UseStatusCodePagesWithReExecute` z Lab 3 przez `app.UseWhen`, żeby dla `/api` nie doklejał strony HTML błędu do odpowiedzi `401`.

**Sprawdź w przeglądarce:**

| Adres | Niezalogowany | Zalogowany |
| :--- | :--- | :--- |
| `/api/gravity/publishers?name=harper` | `401` | `200`, pasujący wydawcy (m.in. `882` HarperCollins, `884`, `885`) |
| `/api/gravity/publishers?name=HARPER` | `401` | `200`, taki sam wynik (wielkość liter bez znaczenia) |
| `/api/gravity/publishers?name=xyzqw` | `401` | `200`, `[]` |
| `/api/gravity/publishers?name=h` | `401` | `400`, `ValidationProblemDetails` z `errors.name` |
| `/api/gravity/publishers?name=press&limit=5` | `401` | `200`, 5 elementów |
| `/api/gravity/publishers?name=press&limit=500` | `401` | `400`, `ValidationProblemDetails` z `errors.limit` |

**Dlaczego niezalogowany użytkownik dostaje `401`, a nie `400` przy złych parametrach?**
Przez kolejność warstw w potoku ASP.NET Core. Middleware uwierzytelniania i autoryzacji (`UseAuthentication` -> `UseAuthorization`) działa wcześniej niż model binding i walidacja atrybutów (`[MinLength]`, `[Range]`) z `[ApiController]`. Jeśli użytkownik nie jest zalogowany, żądanie jest odrzucane od razu kodem `401` i w ogóle nie dochodzi do sprawdzania parametrów.

### Część C - Test w Postmanie

Zaimportowałem kolekcję do Lab 7 i ustawiłem `baseUrl` na `http://localhost:5106` (taki port mam w `launchSettings.json`).

* Przed uruchomieniem *Run collection* trzeba było wyczyścić ciasteczka dla `localhost` w Postmanie, bo inaczej zostało ciasteczko `.AspNetCore.Identity.Application` z wcześniejszej próby i pierwsze żądanie zwracało `200` zamiast `401`.
* `GET /Account/Login` pobrało formularz, a skrypt wyciągnął z HTML token `__RequestVerificationToken` do zmiennej `csrf` (zapisało się też ciasteczko antyforgery).
* `POST /Account/Login` (z wyłączonym automatycznym podążaniem za przekierowaniami) zwróciło `302` i zapisało ciasteczko logowania.
* Dalsze żądania sprawdziły `name=harper` (`200`, JSON z polami `id` i `name`), `name=xyzqw` (`200`, `[]`), `name=h` (`400`, `errors.name`), brak `name` (`400`) oraz `limit=0` (`400`, `errors.limit`).
* Dopisałem też żądanie `GET /api/gravity/authors?name=tolkien&limit=10`, które zwróciło `200 OK` i 3 rekordy (`Baillie Tolkien`, `Christopher Tolkien`, `J.R.R. Tolkien`).

### Część D - Formularz z dynamicznym `<select>`

W `BooksController` usunąłem wrzucanie wszystkich wydawców do `ViewData["PublisherId"]`. Przy edycji i po błędzie walidacji pobierana jest tylko nazwa jednego wybranego wydawcy do `ViewBag.PublisherName`, a przed zapisem kontroler sprawdza, czy podane `PublisherId` faktycznie istnieje w bazie. Dodałem widok częściowy `_PublisherLookup.cshtml` (użyty w `Create.cshtml` i `Edit.cshtml`) oraz skrypt `wwwroot/js/publisher-lookup.js` oparty na `fetch`, `encodeURIComponent` i `new Option(...)` (bez składania HTML przez `innerHTML`).

**Wyniki sprawdzenia (Sprawdź):**

1. Po zalogowaniu jako admin i wpisaniu `harper` w `/Gravity/Books/Create` (zakładka *Network* -> *Fetch/XHR*) poszło jedno żądanie `GET /api/gravity/publishers?name=harper&limit=20` ze statusem `200`, a lista `<select>` wypełniła się wynikami.
2. Rozmiar dokumentu HTML dla `/Gravity/Books/Create` spadł z około 114 KB (gdy w formularzu były 2264 opcje `<option>`) do kilku 10,8 KB.
3. Po wybraniu wydawcy i zapisaniu nowej książki w logach SQL pojawił się `INSERT INTO "book"` z ustawionym `publisher_id`, a na stronie `Details` wyświetliła się nazwa wydawcy.
4. Po wysłaniu formularza z pustym tytułem (po ominięciu walidacji klienta) wybrany wydawca pozostał na liście, bo widok wygenerował jego `<option>` z `Model.PublisherId` i `ViewBag.PublisherName`.
5. Po zmianie `value` opcji w DevTools na `999999` i zapisie zadziałała walidacja po stronie serwera - zamiast błędu klucza obcego pojawił się komunikat „Wybrany wydawca nie istnieje”.
6. Po wylogowaniu w drugiej karcie i kliknięciu *Szukaj* API zwróciło `401`, a skrypt pokazał komunikat „Sesja wygasła - zaloguj się ponownie.”.
7. **Debounce - ile żądań widać w *Network* po szybkim wpisaniu `penguin`?**
   Widać tylko 1 żądanie (dla całego słowa `penguin`), wysyłane dopiero po 300 ms od ostatniego wciśnięcia klawisza, bo `clearTimeout(timer)` anuluje poprzednie zaplanowane wywołania. Bez debounce na samym zdarzeniu `input` przeglądarka wysłałaby 6 osobnych zapytań (`pe`, `pen`, `peng`, `pengu`, `pengui`, `penguin`).

### Część E - Testy jednostkowe (xUnit)

Dodałem projekt `tests/LabApp.Tests` (xUnit, .NET 10, `Microsoft.EntityFrameworkCore.Sqlite` 10.0.15), podpiąłem go do solucji i dodałem referencję do `LabApp`.

W `GravityTestDb` każdy test dostaje osobną bazę SQLite w pamięci (`DataSource=:memory:`), tworzoną przez `EnsureCreated()` i wypełnianą kilkoma rekordami w `Seed`. Nie używałem `UseInMemoryDatabase`, bo dostawca InMemory nie obsługuje relacyjnych mechanizmów takich jak `EF.Functions.Like` czy klucze obce.

Wszystkie napisane testy przeszły na zielono (`dotnet test` / *Unit Tests* w Riderze):
* `PublishersApiControllerTests` - wyszukiwanie bez rozróżniania wielkości liter i sortowanie, `[Theory]` sprawdzające liczbę wyników (w tym `0` dla `"xyz"`), działanie parametru `limit`, pomijanie wydawców z `NULL` w nazwie oraz test escapowania znaków `%` i `_`.
* `BookControllerTests` - testy z atrapą `InMemoryBookService` sprawdzające niepoprawny model w `Create` (zwraca widok formularza z `ViewName == null`, bez dodawania rekordu) oraz `[Theory]` dla nieistniejących ID (`0`, `-5`, `99`) w `Details` (`NotFoundResult`).
* `ValidationTests` - `[Theory]` dla `IsbnAttribute` z sumą kontrolną oraz test z Zadania E2.
* `AuthorsApiControllerTests` - 3 testy jednostkowe (w tym `[Theory]`) dla endpointu autorów.

**Zadanie E1 („Zepsuj” kod):**
Po zamianie `EF.Functions.Like(p.PublisherName, pattern)` na `p.PublisherName.Contains(name.Trim())` wywaliły się testy `Search_ReturnsMatchingPublishers_IgnoringCase_Sorted` i przypadek `"penguin"` w `Search_ReturnsExpectedCount`. W SQLite `Contains` tłumaczy się na `instr()`, które jest wrażliwe na wielkość liter, więc `"harper"` nie znalazło `"HarperCollins"`, a `"penguin"` nie znalazło `"Penguin Books"`. Po sprawdzeniu przywróciłem `EF.Functions.Like`.

**Zadanie E2 (walidacja bez potoku MVC):**
Wywołanie `controller.Search("h")` bezpośrednio w teście jednostkowym pomija potok MVC, więc atrybuty walidacji same się nie odpalają. Sprawdziłem regułę osobno przez `Validator.TryValidateValue("h", new ValidationContext("h"), results, new[] { new MinLengthAttribute(2) })` - metoda zwróciła `false` i zapisała błąd walidacji w `results`.

### Zadania dodatkowe do samodzielnego wykonania

1. **Autorzy książki przez API:** dodałem `AuthorsApiController` (`GET /api/gravity/authors?name=...&limit=...`, DTO `AuthorOptionDto`), widok częściowy `_AuthorLookup.cshtml` z `<select multiple name="AuthorIds">` podpięty do `Create` i `Edit`, obsługę i walidację `int[] AuthorIds` w `BooksController` (z podmienianiem kolekcji `Authors` na wczytanej encji w `Edit`), 3 testy jednostkowe w `AuthorsApiControllerTests` oraz żądanie w Postmanie. W JS zaznaczone opcje (`select.selectedOptions`) są zachowywane przy kolejnych wyszukiwaniach, żeby nie znikały po zmianie filtra.
2. **Ogólna funkcja `loadOptions(url, filter, select, info)` - co trzeba sparametryzować?**
   Żeby nie duplikować kodu dla wydawców i autorów, trzeba przekazać bazowy adres `url` endpointu (`/api/gravity/publishers` albo `/api/gravity/authors`), rozróżnić tryb listy pojedynczej od wielokrotnej (można to odczytać z `select.multiple` - dla pojedynczej wstawiamy opcję pustą, a dla `multiple` zostawiamy zaznaczone opcje i pilnujemy braku duplikatów) oraz opcjonalnie sparametryzować komunikaty w `info`, tekst pustej opcji i `limit`.
3. **Endpointy `GET /api/gravity/publishers/{id:int}` i `POST /api/gravity/publishers` oraz token antyforgery w `fetch`:**
   Dodałem `GetById` zwracające wydawcę z liczbą książek (`404`, jeśli nie istnieje) oraz `Create` z polityką `GravityWrite`, zwracające `201 Created` z nagłówkiem `Location` (przez `CreatedAtAction`) albo `409 Conflict`, gdy nazwa już jest w bazie. Ponieważ w aplikacji działa globalny `AutoValidateAntiforgeryTokenAttribute`, przy wywołaniu `POST` przez `fetch` trzeba wysłać token CSRF w nagłówku `RequestVerificationToken`. Jego wartość odczytuje się ze strony z ukrytego pola `input[name="__RequestVerificationToken"]` (albo z metatagu wygenerowanego przez `IAntiforgery`).
4. **Escapowanie znaków `%` i `_` w `LIKE`:**
   Dopisałem test `Search_EscapesLikeWildcards_PercentAndUnderscore` z frazami `"100%"` i `"a_b"`. Przed poprawką test nie przechodził, bo `"100%"` dopasowywało też `"1000 Press"`, a `"a_b"` pasowało do `"AXB Books"`. Po escapowaniu kolejno `\`, `%` i `_` oraz przekazaniu znaku ucieczki `"\\"` jako trzeciego argumentu `EF.Functions.Like(x, pattern, "\\")` test przeszedł.