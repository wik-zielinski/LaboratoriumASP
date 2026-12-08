# Wiktor Zieliński - Sprawozdanie lab5

## Odpowiedzi na pytania z instrukcji

### Część B – Zadanie B1 (analiza wygenerowanych klas modelu)

| Element schematu | Wynik w kodzie | Uwagi |
| :--- | :--- | :--- |
| nazwy `book_id`, `publisher_name` | `BookId`, `PublisherName` + `HasColumnName(...)` | Automatyczna konwersja ze `snake_case` na `PascalCase` zgodnie z konwencją C#; mapowanie na oryginalne nazwy kolumn zachowane we Fluent API. |
| kolumny bez `NOT NULL` | `string?`, `int?` | Schemat bazy dopuszcza wartości `NULL`, więc wygenerowane właściwości są nullable – wymagalność pól należy wymusić walidacją w aplikacji (`Metadata.cs`). |
| `publication_date DATE` | `DateOnly?` | Typ daty bez części czasowej jest mapowany na `DateOnly?` (inaczej niż `DateTime?` z Lab 4). |
| `book_author` (tylko 2 kolumny klucza) | **brak klasy**, kolekcje `Book.Authors` i `Author.Books` | Niejawna relacja wiele-do-wielu (N:M) konfigurowana przez `UsingEntity<Dictionary<string, object>>`. |
| `book_id INTEGER PRIMARY KEY` | `ValueGeneratedNever()` | Brak jawnego `AUTOINCREMENT` w SQLite powoduje, że generator zakłada ręczne podawanie ID – wymaga nadpisania przez `ValueGeneratedOnAdd()` w klasie częściowej kontekstu. |
| klucze obce `NO ACTION` | `ClientSetNull` (domyślne dla opcjonalnych relacji) | Przy usuwaniu encji nadrzędnej EF Core zeruje klucz obcy wyłącznie w załadowanych (śledzonych) encjach zależnych; w bazie nadal obowiązuje ograniczenie klucza obcego. |
| `partial class`, `partial void OnModelCreatingPartial` | miejsca na **własny kod** w osobnych plikach | Pozwalają dopisać własną konfigurację Fluent API i metadane walidacji w osobnych plikach, które przetrwają ponowny scaffolding (`--force`). |
| `virtual` przy nawigacjach | `public virtual BookLanguage? Language`, `public virtual ICollection<Author> Authors` | Umożliwia opcjonalne włączenie ładowania leniwego (*lazy loading*) przy użyciu dynamicznych klas proxy (`Microsoft.EntityFrameworkCore.Proxies`). |

### Część E – Edycja (`_context.Update(book)` vs `FindAsync` + przepisanie pól)
**Czym różnią się oba podejścia w logu SQL oraz przy polach, których nie ma w formularzu?**
* **W logu SQL:** `_context.Update(book)` dołącza obiekt i oznacza **wszystkie** jego kolumny jako `Modified`, przez co EF Core zawsze generuje polecenie `UPDATE book SET ...` aktualizujące każdą kolumnę w tabeli. W podejściu z `FindAsync` i ręcznym przepisaniem właściwości `ChangeTracker` porównuje wartości oryginalne z nowymi i wysyła `UPDATE` wyłącznie dla faktycznie zmienionych kolumn (a przy braku zmian nie wysyła żadnego zapytania).
* **Przy polach nieobecnych w formularzu:** przy `_context.Update(book)` właściwości pominięte w formularzu lub w `[Bind]` przyjmują wartości domyślne (`null`, `0`), co prowadzi do nadpisania i utraty istniejących danych w bazie. Przy `FindAsync` rekord jest najpierw wczytywany z bazy, a modyfikowane są tylko wybrane właściwości, więc pozostałe kolumny pozostają nienaruszone.

### Część F – Ładowanie powiązanych danych (Eager, Lazy, Explicit)

| Wariant | Liczba zapytań SQL dla 20 książek z autorami, wydawcą i językiem |
| :--- | :--- |
| Bez `Include`, bez lazy | **2** (`COUNT` + `SELECT` listy 20 książek; nawigacje `Authors`, `Language` i `Publisher` są puste) |
| Lazy loading | **ok. 24–62** (problem **N+1**: `COUNT` + `SELECT` listy 20 książek + 20 osobnych zapytań o autorów + po 1 zapytaniu dla każdego unikalnego, niezaładowanego jeszcze `LanguageId` i `PublisherId`) |
| `Include` + `AsSplitQuery` | **3** (stała liczba niezależna od liczby wierszy: `COUNT` + główny `SELECT` książek z `LEFT JOIN` na `book_language` i `publisher` + 1 osobne zapytanie o autorów dla pobranych książek) |

**Kiedy stosować eager, lazy i explicit loading? Dlaczego w aplikacjach webowych zwykle wyłączamy lazy loading?**
* **Eager loading (`Include` / `ThenInclude`):** podstawowy wybór w aplikacjach webowych, gdy z góry wiadomo, jakie relacje będą potrzebne w widoku lub DTO – daje przewidywalną, stałą liczbę zapytań (w połączeniu z `AsSplitQuery()` przy kolekcjach N:M unika iloczynu kartezjańskiego).
* **Explicit loading (`_context.Entry(book).Collection(b => b.Authors).LoadAsync()`):** przydatne, gdy encja jest już śledzona, a powiązane dane trzeba doczytać warunkowo (np. tylko dla konkretnego stanu lub roli użytkownika), z zachowaniem asynchroniczności.
* **Lazy loading:** użyteczne głównie w aplikacjach desktopowych lub skryptach z długim czasem życia kontekstu, gdzie graf obiektów przeglądany jest wybiórczo.
* **Dlaczego wyłączamy lazy loading w aplikacjach webowych:** powoduje trudny do wykrycia problem **N+1** (np. w pętli `@foreach` w widoku), wykonuje wyłącznie **synchroniczne** zapytania blokujące wątki (uruchamiane wewnątrz getterów C#), a po zamknięciu zakresu `DbContext` lub podczas serializacji do JSON prowadzi do wyjątków `ObjectDisposedException` oraz niekontrolowanego ładowania całej bazy.

### Część G – Związki i usuwanie przy kluczach obcych

| # | Operacja | Wynik z kodem ze scaffoldingu | Dlaczego |
| :--- | :--- | :--- | :--- |
| 1 | usuń wydawcę z książkami (np. 882) | `DbUpdateException`: `SQLite Error 19: 'FOREIGN KEY constraint failed'` | książki nie są załadowane, więc EF nie wyzerował `publisher_id` |
| 2 | to samo, ale przed `Remove` załaduj `Include(p => p.Books)` | **usunięcie kończy się sukcesem**; wydawca zostaje usunięty, a w powiązanych wierszach tabeli `book` kolumna `publisher_id` przyjmuje wartość `NULL` | `ClientSetNull` działa na encjach śledzonych – EF najpierw wysyła `UPDATE book SET publisher_id = NULL`, a następnie `DELETE FROM publisher` |
| 3 | usuń książkę bez zamówień, ale z autorami (np. 6) | błąd FK `book_author` | wiersze tabeli łączącej nie są załadowane |
| 4 | jak 3, z `Include(b => b.Authors)` i `book.Authors.Clear()` przed `Remove` | **usunięcie kończy się sukcesem**; usunięta zostaje książka oraz jej wpisy w `book_author`, natomiast rekordy autorów w tabeli `author` pozostają nienaruszone | usunięcie z kolekcji N:M kasuje wiersz `book_author`; autorzy zostają |
| 5 | usuń książkę z zamówieniami (np. 1) | błąd FK `order_line` – nawet po kroku 4 | ograniczenie klucza obcego w bazie (`NO ACTION`) blokuje usunięcie książki powiązanej z pozycjami zamówień |

**Czy wydawcę z książkami lepiej blokować (komunikat) przy usuwaniu, czy „odpinać” jego książki? Kto powinien o tym decydować – kod aplikacji czy definicja klucza w bazie?**  
Bezpieczniejszym rozwiązaniem domenowym jest **blokowanie usunięcia z czytelnym komunikatem** (lub jawna operacja przeniesienia książek do innego wydawcy / archiwizacja), ponieważ automatyczne zerowanie `publisher_id` grozi niezamierzoną utratą powiązań po jednym kliknięciu.

Decyzja powinna być rozdzielona na **oba poziomy**:
* **Baza danych** gwarantuje twardą integralność referencyjną (np. `NO ACTION` / `RESTRICT` na `order_line` chroni historię zamówień niezależnie od tego, jaki kod lub skrypt modyfikuje dane).
* **Kod aplikacji** realizuje logikę biznesową i obsługę interfejsu użytkownika (świadome wyczyszczenie `book_author`, przechwycenie `DbUpdateException` i wyświetlenie komunikatu w `TempData["Error"]` zamiast błędu 500).

### Część H – Zadania dodatkowe (ADO.NET)
* **Zadanie H1 (wyszukanie `' OR 1=1 --` w raporcie):** raport zwraca pustą listę bez błędu SQL. Wartość przekazywana przez parametr `@search` jest traktowana przez silnik SQLite wyłącznie jako dosłowny tekst do dopasowania w `LIKE`, a nie fragment polecenia SQL.
* **Zadanie H2 (porównanie ADO.NET z LINQ):** zapytanie LINQ w EF Core (`_context.Publishers.Select(...)`) dla wielu agregacji na kolekcji nawigacyjnej (`Count`, `Min`, `Max`, `Average`) generuje w SQLite zestaw osobnych, skorelowanych podzapytań w klauzuli `SELECT`. Ręczne zapytanie ADO.NET wykonuje pojedynczy `JOIN` z jednym `GROUP BY`, dając krótszy i bardziej przewidywalny SQL.
* **Zadanie H3 (ponowne scalenie wydawców `885 → 884`):** przy pierwszym uruchomieniu książki zostały przepisane na `publisher_id = 884`, a wydawca `885` został usunięty. Przy powtórzeniu operacji zapytanie sprawdzające `SELECT COUNT(*) FROM publisher WHERE publisher_id IN (@from, @to)` zwraca `1` zamiast `2`, dlatego metoda wywołuje `tx.RollbackAsync()` i rzuca `InvalidOperationException` przed wykonaniem `UPDATE`/`DELETE`.

### Zadania do samodzielnego wykonania (3 i 4)
* **Zadanie 3 (jaki SQL wykonuje EF przy odpinaniu autora z `book.Authors`):** usunięcie autora z załadowanej kolekcji `book.Authors.Remove(author)` i wywołanie `SaveChangesAsync()` generuje polecenie usuwające wyłącznie wpis z tabeli łączącej:
  ```sql
  DELETE FROM "book_author"
  WHERE "author_id" = @p0 AND "book_id" = @p1;
  ```
  Same rekordy w tabelach `book` oraz `author` pozostają nienaruszone.
* **Zadanie 4 (pomiar liczby zapytań i czasu dla strony `Details` dla książki z $k$ autorami):**
  * **Eager (`Include` + `ThenInclude` + `AsSplitQuery`):** stała liczba zapytań (**3** dla grafu książki + opcjonalnie 1 dla statystyk zamówień), najkrótszy i stabilny czas odpowiedzi niezależny od liczby autorów.
  * **Lazy loading:** **$3 + k$** synchronicznych zapytań (książka, język, wydawca, lista autorów + po 1 zapytaniu o pozostałe książki dla każdego z $k$ autorów podczas renderowania widoku) – czas rośnie wraz z liczbą autorów.
  * **Explicit loading:** **$4 + k$** asynchronicznych zapytań (`FirstOrDefaultAsync` + osobne `LoadAsync` dla `Language`, `Publisher`, `Authors` oraz pętla po autorach) – kontrolowane w kodzie, ale wolniejsze od eager przy ładowaniu całego grafu.

## Pytania kontrolne

### 1. Czym różni się *Code First* od *Database First*? Dlaczego dla `GravityContext` nie tworzymy migracji?
W podejściu *Code First* schemat bazy danych powstaje i ewoluuje na podstawie klas C# oraz migracji EF Core (`dotnet ef migrations add`). W podejściu *Database First* punktem wyjścia jest gotowa, istniejąca baza danych, z której narzędzie `dotnet ef dbcontext scaffold` generuje klasy encji i `DbContext`.

Dla `GravityContext` nie tworzymy migracji, ponieważ właścicielem schematu jest zewnętrzna baza `gravity.db`. Utworzenie migracji próbowałoby ponownie zakładać już istniejące tabele; przy zmianach w strukturze bazy model synchronizuje się ponownym uruchomieniem `scaffold --force`.

### 2. Po co klasy częściowe (`partial`) i `OnModelCreatingPartial` w wygenerowanym kodzie? Co się stanie z ręczną zmianą w `Book.cs` po `scaffold --force`?
Polecenie `dotnet ef dbcontext scaffold --force` nadpisuje wszystkie wygenerowane pliki od zera, więc każda ręczna zmiana dopisana bezpośrednio do `Book.cs` (lub `GravityContext.cs`) zostanie bezpowrotnie utracona. Zastosowanie `partial class` oraz metody częściowej `OnModelCreatingPartial` pozwala przenieść własny kod (np. `[ModelMetadataType]` w `Metadata.cs` i `ValueGeneratedOnAdd()` w `GravityContext.Custom.cs`) do osobnych plików, których generator nie nadpisuje.

### 3. Jak EF modeluje tabelę łączącą `book_author`, skoro nie ma dla niej klasy? Jak dodać lub usunąć powiązanie?
Jeśli tabela łącząca składa się wyłącznie z kluczy obcych tworzących klucz złożony, EF Core modeluje ją jako niejawną relację wiele-do-wielu (tzw. *skip navigation*) za pomocą `.HasMany(...).WithMany(...).UsingEntity<Dictionary<string, object>>(...)`, wystawiając w encjach bezpośrednio kolekcje `Book.Authors` oraz `Author.Books`.
* **Dodanie powiązania:** `book.Authors.Add(author); await _context.SaveChangesAsync();`
* **Usunięcie powiązania:** `book.Authors.Remove(author);` (lub `book.Authors.Clear();` dla wszystkich) na załadowanej przez `Include` kolekcji + `await _context.SaveChangesAsync();`.

### 4. Co robi atrybut `[Area]` i plik `_ViewImports.cshtml` w obszarze? Co się dzieje bez nich?
* **`[Area("Gravity")]`** przypisuje kontroler do trasy obszaru `Gravity` i kieruje wyszukiwanie widoków do `Areas/Gravity/Views/<Kontroler>/`. Bez tego atrybutu żądanie `/Gravity/Books` zwraca `404 Not Found`, a kontroler dopasowany przez trasę domyślną szuka widoków w głównym katalogu `Views/`.
* **`_ViewImports.cshtml`** udostępnia widokom w obszarze dyrektywy `@using` oraz rejestruje Tag Helpery (`@addTagHelper *, Microsoft.AspNetCore.Mvc.TagHelpers`). Bez niego Tag Helpery nie działają – atrybuty takie jak `asp-action`, `asp-for` czy `asp-route-id` trafiają dosłownie do wygenerowanego HTML, a linki i formularze przestają poprawnie działać.

### 5. Czym jest problem N+1 i jak go zdiagnozować w logach? Kiedy stosować `AsSplitQuery`?
Problem N+1 polega na wykonaniu 1 zapytania pobierającego listę $N$ rekordów głównych, a następnie $N$ dodatkowych zapytań doczytujących powiązane dane dla każdego rekordu osobno (typowy skutek *lazy loading*). W logach EF Core (`Microsoft.EntityFrameworkCore.Database.Command: Information`) objawia się to serią kilkudziesięciu lub kilkuset powtarzających się zapytań `SELECT ... WHERE id = @__p_0` podczas obsługi jednego żądania HTTP.

`AsSplitQuery()` należy stosować przy ładowaniu kolekcji (`Include` na relacjach 1:N lub N:M), aby zamiast jednego rozbudowanego zapytania z `JOIN` powodującego iloczyn kartezjański (zwielokrotnienie wierszy z tabeli głównej), EF Core podzielił pobieranie na kilka mniejszych, osobnych zapytań SQL.

### 6. Dlaczego `ClientSetNull` nie uchroniło przed błędem klucza obcego przy usuwaniu wydawcy?
Zachowanie `DeleteBehavior.ClientSetNull` jest realizowane wyłącznie po stronie pamięci aplikacji przez `ChangeTracker` na **aktualnie śledzonych (załadowanych)** encjach zależnych. Kiedy wydawca został pobrany przez `FindAsync` bez `.Include(p => p.Books)`, EF Core nie miał w pamięci powiązanych książek i od razu wysłał `DELETE FROM publisher`, które zostało zablokowane przez aktywne w SQLite ograniczenie klucza obcego (`PRAGMA foreign_keys = ON`, `NO ACTION`).

### 7. Jakie są role klas `SqlConnection`, `SqlCommand`, `SqlDataReader`? Czym różnią się `ExecuteReader`, `ExecuteScalar` i `ExecuteNonQuery`?
* **`SqlConnection` / `SqliteConnection`:** reprezentuje połączenie z bazą danych i zarządza transakcjami.
* **`SqlCommand` / `SqliteCommand`:** przechowuje treść polecenia SQL, kolekcję parametrów oraz przypisaną transakcję i uruchamia zapytanie.
* **`SqlDataReader` / `SqliteDataReader`:** szybki, jednokierunkowy strumień służący do sekwencyjnego odczytu wyników zapytania `SELECT` wiersz po wierszu bez ładowania całej tabeli naraz.

Różnice między metodami wykonania polecenia:
* **`ExecuteReader(Async)`** – zwraca `DbDataReader` dla zapytań `SELECT` zwracających zestaw wierszy i kolumn.
* **`ExecuteScalar(Async)`** – zwraca pojedynczą wartość (`object?`, pierwsza kolumna pierwszego wiersza), np. `COUNT(*)`, `MAX`, `SUM`.
* **`ExecuteNonQuery(Async)`** – wykonuje polecenia modyfikujące dane (`INSERT`, `UPDATE`, `DELETE`) i zwraca `int` z liczbą zmienionych wierszy.

### 8. Dlaczego zamknięcie `SqlConnection` (`using`) nie oznacza fizycznego rozłączenia z serwerem (pula połączeń)?
Nawiązywanie nowego fizycznego połączenia z bazą danych (otwarcie gniazda TCP, uwierzytelnianie, inicjalizacja sesji) jest operacją kosztowną czasowo. Dostawca ADO.NET utrzymuje **pulę połączeń (*connection pool*)**: wywołanie `Dispose()` na końcu bloku `using` resetuje stan połączenia i zwraca je do puli jako gotowe do ponownego użycia przez kolejne żądanie, zamiast fizycznie zamykać sesję z serwerem.

### 9. Jak parametry chronią przed SQL injection? Dlaczego interpolacja w `SqlQuery($"...{x}...")` jest bezpieczna, a w `CommandText = $"...{x}..."` nie? Parametryzacja przesyła tekst zapytania SQL oraz wartości parametrów osobno. Silnik bazy parsuje i buduje plan wykonania dla stałej struktury SQL, a wartość parametru traktuje wyłącznie jako literał danych – znaki specjalne (np. `'`, `--`, `OR 1=1`) nie mogą zmienić składni polecenia.  Metoda EF Core `Database.SqlQuery<T>($"... {x} ...")` przyjmuje typ **`FormattableString`**, dzięki czemu nie skleja napisu od razu, lecz rozbija interpolację na szablon i tablicę argumentów, które automatycznie zamienia na bezpieczne parametry (`@p0`). Natomiast `cmd.CommandText` jest zwykłym typem **`string`** – kompilator C# najpierw dokonuje konkatenacji tekstu z surowym wejściem użytkownika, co bezpośrednio umożliwia atak SQL injection.