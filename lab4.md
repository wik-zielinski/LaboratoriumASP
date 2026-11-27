# Wiktor Zieliński - Sprawozdanie lab4

## Odpowiedzi na pytania z instrukcji

### Część D – Zadanie D1 (zmiana `AddScoped` na `AddSingleton`)
**Co się dzieje po zmianie rejestracji `IBookService` z `AddScoped` na `AddSingleton`?**  
W trybie `Development` aplikacja nie uruchamia się i zgłasza wyjątek walidacji zakresów (`AggregateException` / `InvalidOperationException`):  
`Cannot consume scoped service 'LabApp.Models.Ef.AppDbContext' from singleton 'LabApp.Models.IBookService'.`  

`AppDbContext` jest rejestrowany jako serwis typu **Scoped**, ponieważ nie jest bezpieczny wątkowo i śledzi zmiany w ramach jednego żądania. Wstrzyknięcie go do serwisu typu **Singleton** powodowałoby błąd *captive dependency* (uwięzienie zależności o krótszym cyklu życia). Domyślna w trybie `Development` walidacja zakresów (`ValidateScopes`) wykrywa ten problem już na etapie startu kontenera DI. Po zaobserwowaniu błędu przywrócono `AddScoped`.

### Część D – Zadanie D2 (zależność od `IBookService` zamiast `AppDbContext`)
**Dlaczego kontroler zależy od `IBookService`, a nie bezpośrednio od `AppDbContext`? Wskaż korzyść dla testów (Lab 7).**  
Zależność od interfejsu `IBookService` realizuje zasadę odwrócenia zależności (DIP) oraz rozdzielenia odpowiedzialności (SRP) – kontroler zajmuje się wyłącznie obsługą żądań HTTP, walidacją wejścia i wyborem widoków/kodów odpowiedzi, a logika zapytań LINQ i komunikacja z bazą danych są zamknięte w warstwie serwisu. Pozwala to również podmienić źródło danych bez modyfikowania kontrolera.

**Korzyść dla testów (Lab 7):** w testach jednostkowych kontrolera można łatwo wstrzyknąć atrapę (*mock*, *stub* lub *fake*) implementującą `IBookService` zamiast prawdziwej bazy SQLite i `AppDbContext`. Testy działają wtedy w pełni w pamięci, są szybkie, powtarzalne i umożliwiają proste testowanie scenariuszy brzegowych (np. zwracanie `404 NotFound`, gdy serwis zwróci `null`).

### Część E – Weryfikacja (`AsNoTracking()`)
**Porównanie zapytania z `AsNoTracking()` i bez – co się zmienia?**  
Wygenerowane zapytanie SQL w konsoli w obu przypadkach jest identyczne (zawiera m.in. `LIMIT @p1 OFFSET @p0 dla SQLite). Różnica zachodzi po stronie pamięci aplikacji w `ChangeTracker` kontekstu `AppDbContext`:
* **z `AsNoTracking()`:** `db.ChangeTracker.Entries().Count()` zwraca **`0`** – EF Core nie rejestruje pobranych obiektów do śledzenia zmian i nie tworzy ich migawek (*snapshots*), co zmniejsza zużycie pamięci i przyspiesza operacje tylko do odczytu;
* **bez `AsNoTracking()`:** `db.ChangeTracker.Entries().Count()` zwraca liczbę pobranych wierszy (np. **`5`** przy `pageSize=5`) – każda encja trafia do śledzenia w stanie `Unchanged`.

**Stronicowanie i `/Book?page=99`:** Przy 12 książkach i `pageSize=5` widok generuje 3 strony. Wywołanie `/Book?page=99` nie powoduje wyjątku – zapytanie z `OFFSET` większym od liczby rekordów zwraca pustą listę książek.

### Zadanie do samodzielnego wykonania 2:
**Czy wyszukiwanie (`Contains` po tytule lub ISBN) wykonuje się po stronie bazy, czy w pamięci aplikacji?**  
Filtrowanie wykonuje się w całości po stronie bazy danych SQLite, ponieważ metoda `Where(...)` jest wywoływana na `IQueryable<Book>` przed materializacją (`ToListAsync()`). Potwierdzają to logi SQL w konsoli (`Microsoft.EntityFrameworkCore.Database.Command`), w których pojawia się klauzula `WHERE` z funkcją `instr(...) > 0` sprawdzającą jednocześnie kolumny `"Title"` oraz `"Isbn"` przed zastosowaniem `ORDER BY`, `LIMIT` i `OFFSET`.

## Pytania kontrolne

### 1. Czym różni się podejście Code First od Database First?
* **Code First:** punktem wyjścia i źródłem prawdy jest kod C# (klasy encji, `DbContext`, atrybuty `DataAnnotations` i konfiguracja Fluent API). Schemat bazy danych jest generowany i rozwijany na podstawie modelu w kodzie za pomocą migracji (`dotnet ef migrations add`, `dotnet ef database update`).
* **Database First:** źródłem prawdy jest istniejąca baza danych. Klasy encji oraz `DbContext` generuje się automatycznie ze schematu bazy (tzw. *scaffolding* poleceniem `dotnet ef dbcontext scaffold`), a zmiany w strukturze wprowadza się w bazie i ponownie synchronizuje z kodem.

### 2. Co przechowuje tabela `__EFMigrationsHistory`? Co się stanie po ręcznej edycji zastosowanej migracji?
Tabela `__EFMigrationsHistory` przechowuje listę wszystkich migracji wykonanych już na danej bazie danych w dwóch kolumnach: `MigrationId` (identyfikator migracji ze znacznikiem czasu, np. `..._InitialCreate`) oraz `ProductVersion` (wersja EF Core). Na jej podstawie EF Core określa, które migracje pozostają jeszcze do zaaplikowania.

Po ręcznej edycji już zastosowanej migracji EF Core **nie wykona jej ponownie**, ponieważ jej `MigrationId` widnieje już w `__EFMigrationsHistory`. Prowadzi to do rozbieżności między schematem istniejącej bazy, kodem migracji i plikiem `AppDbContextModelSnapshot.cs` – na nowej bazie powstanie inny schemat, a kolejne migracje mogą generować błędne polecenia SQL. Zamiast edytować wdrożoną migrację, należy dodać nową migrację z poprawkami (lub lokalnie najpierw cofnąć bazę do poprzedniej migracji).

### 3. Różnica między `AddTransient`, `AddScoped`, `AddSingleton` – przykłady serwisów

| Rejestracja | Cykl życia instancji | Przykład serwisu |
| :--- | :--- | :--- |
| `AddTransient` | Nowa instancja tworzona przy każdym wstrzyknięciu/żądaniu z kontenera DI. | Lekkie, bezstanowe serwisy pomocnicze (np. generator CSV/PDF, `IEmailSender`, walidator). |
| `AddScoped` | Jedna instancja na cały zakres (w ASP.NET Core – jedno żądanie HTTP). | `AppDbContext`, `EfBookService` (`IBookService`), `LogActionFilter`. |
| `AddSingleton` | Jedna wspólna instancja na cały czas działania aplikacji. | `RequestStats`, `IMemoryCache`, serwisy konfiguracji. |

### 4. Kiedy `AsNoTracking()` jest bezpieczne, a kiedy nie (edycja encji)?
* **Bezpieczne:** w zapytaniach wyłącznie do odczytu (*read-only*), takich jak wyświetlanie listy z paginacją (`Index`), wyszukiwanie, widok szczegółów (`Details`) czy raporty. Brak śledzenia zmniejsza narzut pamięciowy i czasowy.
* **Niebezpieczne (błędne przy edycji):** gdy encja jest pobierana w celu zmodyfikowania jej właściwości i zapisania przez `SaveChangesAsync()`. Ponieważ obiekt nie jest śledzony przez `ChangeTracker`, EF Core nie wykryje wprowadzonych zmian i nie wygeneruje zapytania `UPDATE` (chyba że encja zostanie jawnie ponownie podpięta przez `Update`/`Attach`).

### 5. Dlaczego `Skip/Take` wymaga wcześniejszego `OrderBy`?
W relacyjnych bazach danych zbiór wierszy w tabeli nie ma gwarantowanej kolejności bez jawnej klauzuli `ORDER BY`. Użycie `Skip`/`Take` (tłumaczonych na `OFFSET`/`LIMIT` lub `OFFSET ... FETCH`) bez wcześniejszego sortowania sprawia, że stronicowanie jest niedeterministyczne – rekordy mogą powtarzać się na sąsiednich stronach lub znikać między zapytaniami. Ponadto EF Core zgłasza w takim przypadku ostrzeżenie, a silniki takie jak SQL Server wymagają `ORDER BY` składniowo przy użyciu `OFFSET ... FETCH`.
