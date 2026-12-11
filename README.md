# CrossApp

Наскрізний проєкт з крос-платформного програмування.

Предметна область: **Склад**.
Сутності: Product (товар), StockBatch (партія), Warehouse (склад), Movement (переміщення).
Призначення: облік залишків товарів по партіях на складах.
## Зміст

- [Лабораторна 1: запуск, RID, Docker](#запуск)
- [Лабораторна 2: Core + Cli, multi-targeting, публікація](#лабораторна-2-core--cli-projectreference-multi-targeting-публікація)
- [Лабораторна 3: типи домену, pattern matching, імпорт CSV/JSON](#лабораторна-3-базові-типи-домену-pattern-matching-імпорт-csvjson)
- [Лабораторна 4: доменна модель, інваріанти, інкапсуляція](#лабораторна-4-доменна-модель-product-інваріанти-інкапсуляція)
- [Лабораторна 5: сервісний шар, інтерфейси, ручний DI](#лабораторна-5-сервісний-шар-інтерфейси-ручний-di)
- [Лабораторна 6: доменні події, делегати, лямбди](#лабораторна-6-доменні-події-делегати-лямбди)
- [Лабораторна 7: звіти через LINQ](#лабораторна-7-звіти-через-linq)
- [Лабораторна 8: async/await, скасування, доменні винятки, unit-тести](#лабораторна-8-asyncawait-скасування-доменні-винятки-unit-тести)
- [Лабораторна 9: шляхи, конфігурація, secrets](#лабораторна-9-шляхи-конфігурація-secrets)
- [Лабораторна 10: Minimal API, CRUD, валідація, OpenAPI (Scalar)](#лабораторна-10-minimal-api-crud-валідація-openapi-scalar)
- [Лабораторна 11: EF Core, SQLite, міграції](#лабораторна-11-ef-core-sqlite-міграції)
- [Лабораторна 12: Blazor-клієнт до Api](#лабораторна-12-blazor-клієнт-до-api)
- [Архітектура](#архітектура)
- [Лабораторна 13: рефакторинг за шарами, контракти API, .editorconfig](#лабораторна-13-рефакторинг-за-шарами-контракти-api-editorconfig)

## Архітектура

Залежності спрямовані всередину, до `Core`. Внутрішні шари не знають про HTTP, SQL, EF Core чи Blazor.

```
Core            -> нічого з наших проєктів, без пакетів EF Core і ASP.NET Core
Contracts       -> нічого (лише DTO, які описують JSON між Api і Web)
Infrastructure  -> Core
Api             -> Core, Infrastructure, Contracts
Cli             -> Core
Web             -> Contracts (лише HTTP-контракт Api, без доступу до БД)
Core.Tests      -> Core
Api.Tests       -> Api
```

Інверсія залежностей: `Core` оголошує інтерфейс `ICatalogStore` (`src/Core/Abstractions/ICatalogStore.cs`), `Infrastructure` реалізує його класом `EfCatalogStore`, а `Api` поєднує їх у DI-контейнері рядком `builder.Services.AddScoped<ICatalogStore, EfCatalogStore>()` у `src/Api/Program.cs`. Щоб замінити SQLite на іншу БД, потрібно змінити лише `Infrastructure` і конфігурацію, а `Core` залишиться без змін.

Міграції:

```bash
dotnet ef migrations add <Name> --project src/Infrastructure --startup-project src/Api
dotnet ef database update --project src/Infrastructure --startup-project src/Api
```

## Запуск

```bash
dotnet build
dotnet run --project src/Cli
```

## Середовище

.NET SDK 10.0.400, Windows 11/10 x64, RID win-x64

## Додаткове завдання

### Порівняння self-contained публікацій під різні RID

```bash
dotnet publish src/Cli -c Release -r win-x64 --self-contained true
dotnet publish src/Cli -c Release -r linux-x64 --self-contained true
```

Розмір каталогів publish:
- win-x64: 78 MB
- linux-x64: 80 MB

Різниця мінімальна (~2 MB) — код застосунку та BCL однакові для обох платформ,
відрізняється лише упакований у публікацію platform-specific .NET runtime.

### Прапорець --json

```bash
dotnet run --project src/Cli -- --json
```

Виводить ту саму інформацію про середовище одним JSON-рядком (System.Text.Json)
замість форматованої таблиці.

Виявлена проблема: за замовчуванням `JsonSerializer` екранує кирилицю
в `\uXXXX`-послідовності (наприклад, `\u0421\u0435...` замість "Сеньків").

Рішення: використано `JsonSerializerOptions` з
`Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)`, що вимикає
екранування non-ASCII символів і виводить кирилицю як є.
## Запуск у Docker-контейнері

Спочатку запустити Docker Desktop. Потім з кореня проєкту (PowerShell):

```powershell
docker run --rm -v ${PWD}:/src -w /src mcr.microsoft.com/dotnet/sdk:10.0 dotnet run --project src/Cli
```

Команда підключає поточну папку проєкту як том `/src` всередині контейнера
`mcr.microsoft.com/dotnet/sdk:10.0` (Linux/Ubuntu-образ з встановленим .NET SDK)
і виконує `dotnet run` уже всередині цього ізольованого Linux-середовища —
без встановлення .NET на хост-машині.

### Приклад локального запуску (Windows)

```
CrossApp - практикум з крос-платформного програмування
Студент: Сеньків Роксолана, група ФЕІ-36
----------------------------------------------------------------------
| Параметр               | Значення                                  |
----------------------------------------------------------------------
| OC (OSDescription)     | Microsoft Windows 10.0.26200               |
| OC (Environment)       | Microsoft Windows NT 10.0.26200.0          |
| Архітектура процесу    | X64                                        |
| Версія .NET (CLR)      | 10.0.11                                    |
| Runtime                | .NET 10.0.11                               |
| Каталог застосунку     | C:\CrossApp\src\Cli\bin\Debug\net10.0\     |
| Поточний каталог       | C:\CrossApp                                |
----------------------------------------------------------------------
Предметна область: Склад (товари, партії, залишки, переміщення)
```

### Приклад запуску в контейнері (Ubuntu)

```
CrossApp - практикум з крос-платформного програмування
Студент: Сеньків Роксолана, група ФЕІ-36
----------------------------------------------------------------------
| Параметр               | Значення                                  |
----------------------------------------------------------------------
| OC (OSDescription)     | Ubuntu 24.04.4 LTS                         |
| OC (Environment)       | Unix 6.6.87.2                              |
| Архітектура процесу    | X64                                        |
| Версія .NET (CLR)      | 10.0.12                                    |
| Runtime                | .NET 10.0.12                               |
| Каталог застосунку     | /src/src/Cli/bin/Debug/net10.0/            |
| Поточний каталог       | /src                                       |
----------------------------------------------------------------------
Предметна область: Склад (товари, партії, залишки, переміщення)
```

Той самий код (`Cli.dll`) виконується без перекомпіляції в обох середовищах —
відрізняються лише значення, зчитані з реальної ОС під час виконання
(`RuntimeInformation.OSDescription`, шляхи файлової системи), що і демонструє
крос-платформність .NET на рівні керованого коду (IL + CLR).

## Лабораторна 2: Core + Cli, ProjectReference, multi-targeting, публікація

### Структура solution після роботи

```
CrossApp/
├── CrossApp.slnx
├── README.md
├── .gitignore
└── src/
    ├── Core/
    │   ├── Core.csproj          (TargetFrameworks: net8.0;net10.0)
    │   └── EnvironmentInfo.cs   (namespace Core)
    └── Cli/
        ├── Cli.csproj           (ProjectReference → Core)
        └── Program.cs
```

### Команди, якими додано Core і посилання

```bash
dotnet new classlib -n Core -o src/Core -f net10.0
dotnet sln add src/Core/Core.csproj
dotnet add src/Cli/Cli.csproj reference src/Core/Core.csproj
```

У `src/Cli/Cli.csproj` з'явився рядок:
```xml
<ProjectReference Include="..\Core\Core.csproj" />
```
Видалено шаблонний файл-заглушку `src/Core/Class1.cs`.

`EnvironmentReport` — `record` (дані: результат одного вимірювання середовища). `EnvironmentInfo` — `static class` (поведінка: алгоритм збору цих даних). Логіка винесена в `Core`, бо на тижнях 10 і 12 її використовуватимуть також `Api` і `Web`, а не лише `Cli` — дублювати код у кожному клієнті небажано.

`Program.cs` у `Cli` не містить жодного виклику `RuntimeInformation` — перевірено командою `grep -n "RuntimeInformation" src/Cli/Program.cs` (0 збігів). `Cli` лише викликає `EnvironmentInfo.Collect()` і форматує вивід.

### Запуск

```bash
dotnet build
dotnet run --project src/Cli
```

Вивід:
```
CrossApp - інформація про середовище
Студент: Сеньків Роксолана, група ФЕІ-36
----------------------------------------------------------------------
| Параметр               | Значення                                  |
----------------------------------------------------------------------
| OC (OSDescription)     | Microsoft Windows 10.0.26200              |
| Runtime                | .NET 10.0.11                              |
| Архітектура процесу    | X64                                        |
| RID (визначено)        | win-x64                                   |
| RID (від .NET)         | win-x64                                   |
| Каталог застосунку     | C:\CrossApp\src\Cli\bin\Debug\net10.0\    |
----------------------------------------------------------------------
Предметна область: Склад (товари, партії, залишки, переміщення)
```

RID, визначений вручну (`DetectRid()`), і RID від `RuntimeInformation.RuntimeIdentifier` збіглися — обидва `win-x64`.


### Multi-targeting

`Core.csproj`: `<TargetFrameworks>net8.0;net10.0</TargetFrameworks>` — зібрався успішно під обидва TFM без додаткових встановлень.


### Публікація — порівняння режимів

```bash
dotnet publish src/Cli -c Release -r win-x64 --self-contained true
dotnet publish src/Cli -c Release -r win-x64 --self-contained false
```

Розмір заміряно (PowerShell):
```powershell
(Get-ChildItem -Recurse "src\Cli\bin\Release\net10.0\win-x64\publish" | Measure-Object Length -Sum).Sum/1MB
```

| RID | Режим | Розмір publish | Потрібен runtime |
|---|---|---|---|
| win-x64 | self-contained | ~76,68 МБ | ні |
| win-x64 | framework-dependent | ~0,20 МБ | так (.NET 10) |

Різниця — понад 390 разів. Self-contained містить повну копію .NET runtime, framework-dependent — лише код застосунку (`Cli.dll`, `Core.dll`) і метадані залежностей.

### Запуск з каталогу publish (без dotnet run)

```bash
./src/Cli/bin/Release/net10.0/win-x64/publish/Cli.exe
```

Вивід ідентичний, окрім каталогу застосунку — тепер `C:\CrossApp\src\Cli\bin\Release\net10.0\win-x64\publish\` (Release-публікація), що підтверджує коректність `AppContext.BaseDirectory` як динамічного значення.

### Плановане розміщення коду в Core

- `Core/Dto/` — record-типи форматів даних (тиждень 3): `ProductDto`
- `Core/Domain/` — сутності з поведінкою(тиждень 4): `Product`, `StockBatch`, `Warehouse`, `Movement`
- `Core/Storage/` — реалізації сховищ (тиждень 5)

### Додаткове завдання (лабораторна 2)

**PublishSingleFile:**
```bash
dotnet publish src/Cli -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```
Каталог publish: 3 файли (`Cli.exe`, `Cli.pdb`, `Core.pdb`) замість десятків окремих `.dll`. Розмір ~70,16 МБ. Запускається коректно.

**PublishTrimmed:**
```bash
dotnet publish src/Cli -c Release -r win-x64 --self-contained true -p:PublishTrimmed=true
```
Розмір ~19,37 МБ (майже в 4 рази менше за звичайний self-contained). Build видав попередження `IL2026` про рефлексійну серіалізацію в `JsonSerializer.Serialize`. Попередження підтвердилось на практиці: звичайний режим працює, але `--json` падає з винятком `Reflection-based serialization has been disabled for this application` — trimmer видалив метадані, потрібні для рефлексії, бо не зміг статично довести їх використання.

**Умовна компіляція для multi-targeting:**
```csharp
#if NET10_0_OR_GREATER
    private const string BuildNote = "збірка під net10.0";
#else
    private const string BuildNote = "збірка під net8.0";
#endif
```
Виведено у полі "Примітка збірки": `"збірка під net10.0"` (Cli таргетує net10.0).

**Порівняльна таблиця всіх варіантів публікації:**

| Варіант | Розмір | Файлів | `--json` працює |
|---|---|---|---|
| self-contained | ~76,68 МБ | багато | так |
| framework-dependent | ~0,20 МБ | кілька | так |
| self-contained + SingleFile | ~70,16 МБ | 3 | так |
| self-contained + Trimmed | ~19,37 МБ | менше | ні (падає) |

## Лабораторна 3: Базові типи домену, pattern matching, імпорт CSV/JSON

### Структура, додана цією роботою

```text
CrossApp/
├── data/
│   ├── sample.csv (10+ рядків, з них 3 навмисно пошкоджені)
│   ├── sample_clean.csv (10 коректних рядків)
│   ├── sample_no_header.csv (тест імпорту без рядка заголовків)
│   ├── mixed.csv (дані з різними сутностями: товари та склади)
│   ├── sample.json (альтернативний формат)
│   └── sample.txt (демонстрація непідтримуваного розширення)
└── src/
    └── Core/
        ├── Dto/
        │   ├── ProductDto.cs
        │   └── WarehouseDto.cs (нове)
        ├── ImportResult.cs
        └── Import/
            ├── ProductCsvImporter.cs
            ├── ProductJsonImporter.cs
            └── MixedImporter.cs
```

### Record-типи

```csharp
public record ProductDto(
    string Id, string Sku, string Name, string Unit, int Quantity,
    string? Note = null);

public sealed record ImportResult<T>(IReadOnlyList<T> Items, IReadOnlyList<string> Errors);
```

`Note` — єдине nullable-поле: примітка до товару справді може бути відсутньою, решта полів обов'язкові для повноцінного запису складського обліку.

### Розбір рядка: pattern matching

Метод `ProductCsvImporter.ParseLine` валідує та деструктурує вхідний масив колонок через єдиний `switch expression`:

```csharp
return parts switch
{
    // Патерн властивості + реляційний: відсіює рядки з недостатньою кількістю колонок
    { Length: < 5 } => 
        new ParseFailed("очікую 5 колонок"),

    // List pattern з константами + 'or': виявляє порожній SKU або назву
    [_, "", _, _, _] or [_, _, "", _, _] => 
        new ParseFailed("SKU або назва порожні"),

    // Охоронна умова 'when' + 'out': перевіряє коректність числа
    [.., var qty] when !int.TryParse(qty, out int q) || q < 0 => 
        new ParseFailed($"кількість '{qty}' не є невід'ємним числом"),

    // Іменований list pattern: успішний розбір і деструктуризація одразу в змінні
    [var id, var sku, var name, var unit, var qty] => 
        new ParseOk(new ProductDto(id, sku, name, unit, int.Parse(qty))),

    _ => new ParseFailed("некоректний формат рядка")
};
```

Пошкоджений рядок не перериває імпорт решти файлу — кожен результат повертається через `ParseOk` або `ParseFailed` (закрита ієрархія `sealed record`), а помилки збираються окремо від успішних записів у `ImportResult<T>.Errors`.

### Запуск

```bash
# коректний файл
dotnet run --project src/Cli -- data/sample.csv

# інший формат (JSON)
dotnet run --project src/Cli -- data/sample.json

# неіснуючий файл — не падає, виводить зрозуміле повідомлення
dotnet run --project src/Cli -- data/no_such_file.csv

# змішаний імпорт різних сутностей (додаткове завдання 2)
dotnet run --project src/Cli -- --mixed

# неіснуючий файл — не падає, виводить зрозуміле повідомлення
dotnet run --project src/Cli -- data/no_such_file.csv
```

### Приклад виводу (data/sample.csv)

```text
Завантажено записів: 10
P-001 SKU-001 Цемент М400 25кг 120 шт
P-002 SKU-002 Пісок будівельний 18 т
P-003 SKU-003 Цегла червона 4200 шт
P-004 SKU-004 Фарба водоемульсійна 10л 36 шт
P-005 SKU-005 Шпаклівка фінішна 250 кг
Пропущено рядків: 3
! рядок 12: очікую 5 колонок, отримав 4
! рядок 13: кількість 'багато' не є невід'ємним числом
! рядок 14: SKU або назва порожні
Статистика: усього 13 / прийнято 10 / пропущено 3 / помилок 23.1%
```

### Приклад виводу (файл не знайдено)

```text
Файл не знайдено: C:\CrossApp\data\no_such_file.csv
```

Код завершення процесу — `1` (перевірено командою `echo $?`); програма не кидає необроблений виняток.

### Формат вхідного файлу

- Роздільник — `;` (крапка з комою), не конфліктує з комами в назвах товарів.
- Перший рядок може бути заголовком (`id;sku;name;unit;quantity`) — розпізнається й пропускається автоматично, файл без заголовка також обробляється коректно.
- Кодування — UTF-8, читання явно виконується через `File.ReadAllLines(path, Encoding.UTF8)`.

### Виявлена проблема: локалізоване форматування чисел

За замовчуванням `{value:F1}` форматує дробові числа за **поточною культурою ОС**: на українській локалі десятковий розділювач — кома (`23,1`), а не крапка (`23.1`). Це та сама проблема, про яку методичка попереджає для парсингу (`CultureInfo.InvariantCulture`), лише в дзеркальному напрямку — при виведенні результату.

**Рішення:**

```csharp
errorRate.ToString("F1", CultureInfo.InvariantCulture)
```

Тепер вивід не залежить від локалі системи, на якій запускається програма.

### Додаткове завдання: другий імпортер (JSON)

```csharp
var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
var items = JsonSerializer.Deserialize<List<ProductDto>>(json, options) ?? [];
```

Вибір імпортера за розширенням файлу реалізовано через `switch expression`:

```csharp
ImportResult<ProductDto> result = Path.GetExtension(path).ToLowerInvariant() switch
{
    ".csv" => ProductCsvImporter.Load(path),
    ".json" => ProductJsonImporter.Load(path),
    var ext => throw new NotSupportedException($"Непідтримуване розширення: {ext}")
};
```

На відміну від CSV, пошкоджений JSON не можна розібрати частково — `JsonSerializer.Deserialize` або повертає весь масив, або кидає виняток на весь файл одразу. Це принципова відмінність формату: CSV дозволяє ізолювати пошкоджені рядки один від одного, JSON (як єдина деревоподібна структура) — ні.

### Додаткове завдання: статистика імпорту

```text
Статистика: усього 13 / прийнято 10 / пропущено 3 / помилок 23.1%
```

Обчислюється одним виразом як заготовка під звіти сьомого тижня (LINQ-агрегації).

###  Додаткове завдання: розпізнавання різнорідних рядків 
Для одночасного імпорту кількох сутностей з одного файлу створено WarehouseDto та MixedImporter. Файл mixed.csv містить рядки товарів (префікс P) та складів (префікс W).

Логіку парсингу повністю ізольовано від читання файлу в методі ParseLine (повертає закриту ієрархію ParseOutcome). Це архітектурний бест-практіс, який у майбутньому дозволить писати Unit-тести для парсера, передаючи рядки в пам'яті без створення фізичних файлів на диску.

Розпізнавання реалізовано через єдиний switch expression:
```csharp
return parts switch
{
    ["P", var id, var sku, var name, var unit, var qty] when int.TryParse(qty, CultureInfo.InvariantCulture, out int q) && q >= 0 
        => new ParseProductOk(new ProductDto(id, sku, name, unit, q)),
        
    ["W", var id, var name, var city] 
        => new ParseWarehouseOk(new WarehouseDto(id, name, city)),
        
    ["P", ..] or ["W", ..] 
        => new ParseFailed("невірна кількість колонок для цього типу"),
        
    _ => new ParseFailed($"невідомий префікс типу '{parts.FirstOrDefault()}'")
};
```
Константні патерни ("P", "W") на першій позиції працюють як маркери типу сутності.

Патерн зрізу (..) у комбінації з логічним or безпечно відловлює пошкоджену структуру колонок (брак або надлишок полів) для відомих префіксів, не перериваючи парсинг інших валідних рядків.

## Лабораторна 4: Доменна модель Product, інваріанти, інкапсуляція

### Обрана сутність

Головна сутність домену «Склад» — `Product` (товар із залишком).
Операції зміни стану: прихід (`RegisterArrival`) і видача (`Issue`).

### Структура

```text
src/Core/Domain/Product.cs
```

### Інкапсуляція

- Залишок у приватному полі `_quantity`, назовні — лише `Quantity => _quantity` (без `set`).
- `Id`, `Sku`, `Name`, `Unit`, `Note` — властивості лише для читання.
- Конструктор `private`, єдиний вхід — фабричний метод `Create`.

### Інваріанти

| Правило | Тип винятку | Метод |
|---|---|---|
| Id / Sku / Name не порожні | `ArgumentException` | `Create` |
| Початковий залишок не від'ємний | `ArgumentOutOfRangeException` | `Create` |
| Кількість приходу/видачі > 0 | `ArgumentOutOfRangeException` | `RegisterArrival`, `Issue` |
| Не можна видати більше, ніж є в наявності | `DomainException` (до лаб. 8 — `InvalidOperationException`) | `Issue` |

### Мапінг DTO ↔ сутність

`FromDto` відновлює сутність через `Create`, а не напряму через конструктор —
тому дані навіть з пошкодженого файлу проходять ті самі перевірки.

### Запуск

```bash
dotnet run --project src/Cli -- --domain
```

### Приклад виводу

```text
=== Сценарій 1: успіх ===
P-001 [SKU-001] Цемент М400 25кг — 100 шт
P-001 [SKU-001] Цемент М400 25кг — 120 шт

=== Сценарій 2: порушення інваріантів ===
    видача більша за залишок: DomainException — Не можна видати 1000: залишок SKU-001 = 120
  порожній SKU: ArgumentException — SKU не може бути порожнім (Parameter 'sku')
  від'ємний залишок: ArgumentOutOfRangeException — Початковий залишок не може бути від'ємним (Parameter 'quantity') Actual value was -5.
```

Після всіх відмов залишок `P-001` так само дорівнює 120 — стан не змінився.

### DTO vs сутність

`ProductDto` — формат передачі й зберігання даних, без перевірок. `Product` —
доменна модель, гарантує коректність стану через методи з перевірками.
Обидва типи лишаються окремими: DTO й надалі буде форматом зберігання
(тиждень 5).
### Додаткові завдання

**1. Зв'язок з ImportResult (тиждень 3).**

`ProductDomainMapper.FromImportResult` перетворює вже готовий
`ImportResult<ProductDto>` (результат парсингу CSV) на `ImportResult<Product>`,
проганяючи кожен DTO через `Product.FromDto`. Якщо DTO синтаксично коректний,
але порушує доменне правило — помилка додається в спільний список `Errors`
поруч із помилками парсингу, а не ламає весь процес.

Запуск:
```bash
dotnet run --project src/Cli -- --validate data/sample.csv
```

**2. Інваріант, що охоплює дві сутності.**

Правило «прихід товару не повинен перевищити місткість складу» залежить
одночасно від стану `Product` і `Warehouse`, тому винесене в окремий сервіс
`WarehouseService`, а не в жодну з сутностей окремо. Метод
`Warehouse.IncreaseOccupied` навмисно має модифікатор `internal` — доступний
лише коду всередині проєкту `Core`, тому зовнішній клієнт (`Cli`, а в
майбутньому `Api`) не може змінити зайнятість складу в обхід перевірки
місткості.

Такі правила, що охоплюють кілька агрегатів одразу, зазвичай виносять у
сервіс, а не в сутність: інакше довелося б передавати одну сутність
усередину методів іншої, що порушило б їхню незалежність одна від одної.

Запуск:
```bash
dotnet run --project src/Cli -- --warehouse
```

**3. Явний стан через enum і перевірка переходів.**

`MovementStatus` (`Draft`, `Confirmed`, `Cancelled`) описує можливі стани
переміщення товару. Сутність `Movement` змінює стан лише через
`TransitionTo`, який звіряє пару (поточний стан, цільовий стан) з таблицею
дозволених переходів через `switch`-вираз із кортеж-патерном. Перехід
`Confirmed → Cancelled` заборонений — підтверджене переміщення скасувати
не можна.

Запуск:
```bash
dotnet run --project src/Cli -- --movement
```
## Лабораторна 5: сервісний шар, інтерфейси, ручний DI

### Архітектура

- Інтерфейс сховища: `ICatalogStore` (`List`, `GetById`, `Add`, `Update`, `Remove`)
- Реалізації інтерфейсу:
  - `InMemoryCatalogStore` — словник у пам'яті, дані зникають після завершення програми
  - `FileCatalogStore` — кеш у пам'яті + JSON-файл, запис на диск після кожної зміни
- Сервіс: `CatalogService` (операції `Add`, `Receive`, `Issue`, `All`, `Find`);
  залежить лише від `ICatalogStore`, залежність передається через конструктор
- Composition root: `src/Cli/Program.cs` — єдине місце, де створюються конкретні класи сховищ
- Дані для демонстрації: `src/Core/SampleData.cs` (15 записів)

Схема залежностей:

    Cli → CatalogService → ICatalogStore → InMemoryCatalogStore | FileCatalogStore

Файловий формат: JSON-масив `ProductDto` (на диск записуються DTO, а не сутності;
мапінг через `Product.ToDto` / `Product.FromDto`, тому інваріанти перевіряються і при читанні файлу).

### Запуск

| Команда | Результат |
|---|---|
| `dotnet run --project src/Cli` | сховище в пам'яті (`InMemoryCatalogStore`), дані не зберігаються між запусками |
| `dotnet run --project src/Cli -- --file` | файлове сховище (`FileCatalogStore`), дані накопичуються між запусками |
| `dotnet run --project src/Cli -- --import` | імпорт CSV/JSON (лаб. 3) |
| `dotnet run --project src/Cli -- --import data/sample.csv` | імпорт із вказаного файлу (лаб. 3) |

Файл даних створюється за шляхом `<каталог виводу>/data/catalog.json`
(наприклад, `src/Cli/bin/Debug/net10.0/data/catalog.json`); повний шлях виводиться в консоль.
Якщо файл має старий формат (`JsonException`), його потрібно видалити.

### Зміна команд для лаб. 3

Починаючи з лаб. 5, запуск без прапорців виконує сценарій сервісного шару, а не імпорт.
Тому старі команди лаб. 3 змінилися:

| Було (лаб. 3) | Стало (лаб. 5) |
|---|---|
| `dotnet run --project src/Cli` | `dotnet run --project src/Cli -- --import` |
| `dotnet run --project src/Cli -- data/sample.csv` | `dotnet run --project src/Cli -- --import data/sample.csv` |

Прапорці лаб. 4 (`--domain`, `--validate`, `--warehouse`, `--movement`, `--mixed`) не змінилися.

### Обмеження

- Контейнер DI (`Microsoft.Extensions.DependencyInjection`) не використовується:
  залежності з'єднуються вручну через `new` у `Program.cs`.
- Кирилиця у `catalog.json` записується як `\uXXXX` — штатне екранування `System.Text.Json`.
### Додаткові завдання (лаб. 5)

#### 1. Декоратор `CachingCatalogStore`

Клас `src/Core/Storage/CachingCatalogStore.cs` реалізує `ICatalogStore` і приймає інший `ICatalogStore`
у конструкторі. Сам нічого не зберігає: кешує результати `List()` та `GetById()` і делегує роботу
внутрішньому сховищу. Після `Add`, `Update`, `Remove` кеш скидається. Працює над будь-якою реалізацією
(`InMemoryCatalogStore` або `FileCatalogStore`), `CatalogService` для цього не змінювався.

Схема: `Cli → CatalogService → ICatalogStore → CachingCatalogStore → InMemory | File`

#### 2. Пошук з `Func<Product, bool>`

Метод `CatalogService.Search(Func<Product, bool> predicate)` повертає товари, для яких умова істинна.
Метод не входить до інтерфейсу `ICatalogStore` (контракт лишається мінімальним): пошук будується
на `List()` і працює з будь-яким сховищем.

Приклад: `service.Search(x => x.Quantity < 50)`.

#### 3. Фабрика `StoreFactory.Create(args)`

Клас `src/Cli/StoreFactory.cs` за аргументами командного рядка створює потрібну реалізацію сховища
(`--file`, `--cache`). `Program.cs` отримує лише `ICatalogStore` і не містить `new ...Store(...)`.

Порівняння з варіантом «усе в Program.cs»:

| | Усе в `Program.cs` | `StoreFactory.Create(args)` |
|---|---|---|
| Простота | найпростіше, все в одному місці | додатковий файл |
| Зростання кількості опцій | `Program.cs` роздувається | зміни лише у фабриці |
| Читабельність `Program.cs` | гірша при багатьох опціях | один рядок створення сховища |
| Composition root | один файл | розділений між `Program.cs` і фабрикою (обидва в Cli) |

Висновок: для двох реалізацій достатньо тернарного оператора в `Program.cs`; фабрика виправдана,
коли з'являються додаткові опції (кеш, база даних).

#### Запуск

| Команда | Результат |
|---|---|
| `dotnet run --project src/Cli -- --cache` | кеш над сховищем у пам'яті |
| `dotnet run --project src/Cli -- --file --cache` | кеш над файловим сховищем |

У виводі з `--cache` є сценарій 4: три виклики `All()` дають 1 звернення до внутрішнього сховища
і 2 з кешу; після зміни кеш скидається.

## Лабораторна 6: доменні події, делегати, лямбди

### Подія

- Тип даних події: `CatalogChangedEventArgs` (`Id`, `Kind`, `Delta`, `QuantityAfter`, `At`)
  і перелічення `CatalogChangeKind` (`Added`, `Received`, `Issued`, `Removed`)
  у `src/Core/Events`
- Подія: `CatalogService.Changed` (`EventHandler<CatalogChangedEventArgs>`)
- Піднімається методом `OnChanged` лише після успішної зміни стану:
  якщо інваріант кинув виняток, події немає
- Core не пише в консоль і не пише в лог-файл

### Підписники (Cli)

1. `OnCatalogChanged` (локальна функція): виводить рядок у консоль і дописує його в `logs/app.log`
2. Лямбда-лічильник із замиканням над змінною `changes`

Відписка: `service.Changed -= OnCatalogChanged`.

### Func

`CatalogService.FindAll(Func<Product, bool> predicate)` повертає товари за довільною умовою
(замінює `Search` з лаб. 5).

### Запуск

| Команда | Результат |
|---|---|
| `dotnet run --project src/Cli -- --events` | сценарій подій, сховище в пам'яті |
| `dotnet run --project src/Cli -- --events --file` | те саме над файловим сховищем |

Лог: `<каталог виводу>/logs/app.log` (наприклад, `src/Cli/bin/Debug/net10.0/logs/app.log`);
повний шлях виводиться в консоль.
### Додаткові завдання (лаб. 6)

#### 1. Інтерфейс `INotificationSink`

Інтерфейс `INotificationSink` (`src/Core/Abstractions/INotificationSink.cs`) має один метод
`Notify(CatalogChangedEventArgs e)`. Його реалізації лежать у `Cli` (`src/Cli/Sinks.cs`):

- `ConsoleSink` виводить рядок у консоль з префіксом `[console]`;
- `FileSink` дописує той самий рядок у файл логу.

Sink-и передаються `CatalogService` через необов'язковий параметр конструктора
(ручний DI, як у лаб. 5). Сервіс у `OnChanged` піднімає подію `Changed` і викликає `Notify`
для кожного sink-а. `Core` не містить ні `Console`, ні роботи з файлами логів:
в ньому лише інтерфейс, а реалізації живуть у `Cli`.

Схема: `Cli → CatalogService → INotificationSink → ConsoleSink | FileSink`

Запуск: `dotnet run --project src/Cli -- --sinks`
(журнал: `<каталог виводу>/logs/sinks.log`; для файлового сховища додати `--file`).

#### Порівняння події та `INotificationSink`

| | Подія `event` | Інтерфейс `INotificationSink` |
|---|---|---|
| Хто вирішує, хто слухає | підписник, ззовні, у будь-який момент (`+=`) | той, хто створює сервіс, один раз, у конструкторі |
| Чи видно залежність | ні, сервіс не знає про підписників | так, вона явна в конструкторі |
| Відписка | `-=` у будь-який момент | немає, склад sink-ів фіксується при створенні |
| Кількість одержувачів | довільна, може не бути жодного | список, який передали |
| Ризик витоку пам'яті | є: забутий підписник тримає посилання | менший, бо склад фіксований |
| Виняток в одержувачі | зупиняє наступних і ламає операцію | так само |

Подія підходить, коли видавцю байдуже, чи є слухачі, а склад слухачів змінюється під час роботи.
Sink підходить, коли сповіщення є обов'язковою частиною сервісу і склад одержувачів відомий
при створенні. В обох випадках `Core` не залежить від консолі та файлів.

#### 2. `Action<string>` як параметр методу імпорту

Метод `ImportWithReport.Load(string path, Action<string> onSkipped)` (`src/Core/Import/ImportWithReport.cs`)
викликає наявні імпортери CSV/JSON і для кожного пропущеного рядка передає повідомлення в `onSkipped`.
Що робити з повідомленням (друкувати, рахувати, збирати), вирішує викликач, тому `Core` не знає про консоль.

У `Cli` той самий метод викликається з двома різними `Action<string>`:
лямбдою із замиканням над лічильником `skipped` і готовим методом `collected.Add`.

Запуск: `dotnet run --project src/Cli -- --import-report`

`Action<string>` не повертає результату (звіт це побічна дія), на відміну від
`Func<Product, bool>` у `FindAll`, який відповідає «підходить чи ні».

#### 3. Чому async-обробник події це `async void`

`EventHandler<T>` має сигнатуру `void (object? sender, T e)`, тому асинхронний обробник події
не може повертати `Task` і оголошується як `async void`. Наслідки:

- виняток після першого `await` не повертається до того, хто підняв подію, `try/catch` навколо
  `Changed?.Invoke(...)` його не перехопить, і необроблений виняток може аварійно завершити процес;
- неможливо дочекатися завершення обробника: `Invoke` повертає керування, щойно обробник
  дійшов до першого `await`;
- порушується порядок виконання підписників, бо наступні обробники запускаються,
  не чекаючи завершення асинхронного;
- обробник складно тестувати, бо тест не може зробити `await` на нього.

Як зменшити ризик: обгортати тіло `async void` обробника в `try/catch`; якщо потрібне очікування
або результат, замість події використовувати делегат, що повертає `Task`
(наприклад, `Func<CatalogChangedEventArgs, Task>`), і викликати його з `await`;
`async void` залишати лише для обробників подій. Детально це розглядається на тижні 8.

## Лабораторна 7: звіти через LINQ

### Запити (`src/Core/Reports/ReportService.cs`)

| Метод | Питання | Оператори |
|---|---|---|
| `LowStock(source, threshold)` | які позиції в дефіциті | `Where`, `OrderBy`, `ThenBy`, `Select`, `ToList` |
| `TopByQuantity(source, n)` | де найбільші залишки | `OrderByDescending`, `ThenBy`, `Take`, `Select`, `ToList` |
| `ByUnit(source)` | як залишки розподілені за одиницями виміру | `GroupBy`, `Select`, `OrderByDescending`, `ToList` |
| `Totals(source)` | кількість, сума, середнє, максимум | `Count`, `Sum`, `Average`, `Max` |

Звіти приймають `IEnumerable<Product>`, а не сховище, тому це чисті функції: їх легко
перевірити тестом і викликати з будь-якого джерела. Результат повертається як
`IReadOnlyList<DTO>` (`StockLine`, `GroupSummary`), а не як `Product`, тому контракт звіту не залежить
від внутрішньої моделі. `Totals` повертає іменований кортеж із чотирьох чисел. Звіти не залежать від
`Console`: Cli лише викликає їх і друкує результат.

Топ-N має другий ключ сортування `ThenBy` за SKU, тому порядок стабільний: у даних є два товари із
залишком 300 (SKU-007 і SKU-018), і в топ-5 завжди потрапляє SKU-007. `Where` стоїть перед сортуванням,
щоб сортувалися лише потрібні елементи. Порожнє джерело не викликає винятків: `Totals` повертає нулі
до виклику `Average` і `Max`, які на порожній послідовності кидають `InvalidOperationException`.

### Запуск

| Команда | Результат |
|---|---|
| `dotnet run --project src/Cli -- report-top` | топ-5 за залишком |
| `dotnet run --project src/Cli -- report-low` | позиції із залишком менше 10 |
| `dotnet run --project src/Cli -- report-groups` | групування за одиницею виміру |
| `dotnet run --project src/Cli -- report-sum` | кількість, сума, середнє, максимум |
| `dotnet run --project src/Cli -- report-lazy` | демонстрація відкладеного виконання |
| `dotnet run --project src/Cli -- report-empty` | усі звіти на порожньому джерелі |

Без `--file` джерелом є `SampleData` (20 записів, 7 одиниць виміру, 3 позиції із залишком менше 10).
Назва звіту береться як перший аргумент без `--`, тому прапорець `--file` не сприймається як команда.
Запуск без аргументів, як і раніше, виконує сценарій лаб. 5.

### Відкладене виконання

`source.Where(...)` лише описує запит: він виконується під час перебирання результату, і кожен виклик `query.Count()` проходить джерело заново. Тому до додавання елемента `Count()` дав 3, а після `source.Add` той самий запит дав 4: джерело змінили до початку другого проходу. `ToList()` виконує запит один раз і фіксує результат, тому `snapshot.Count` лишається 4 навіть після `source.Clear()`, а сам запит після очищення дає 0. `query.Count()` це метод, що проходить послідовність, а `snapshot.Count` це властивість готового списку.

### Додаткові завдання (лаб. 7)

#### 1. Join і GroupJoin (`report-moves`)

`MovementLines` з'єднує товари й переміщення через `Join` за `Product.Id == Movement.ProductId` і
повертає DTO `MovementLine`. Лишаються лише товари, що мають переміщення, а переміщення для
неіснуючого товару (M-008 → P-999) випадає, тому Join дає 7 рядків. `MovementTotals` і `TopMoved`
використовують `GroupJoin`: кожен із 20 товарів лишається в результаті, а його переміщення приходять
групою (для товарів без переміщень `Count()` дорівнює 0). Результат: DTO `MovementSummary`.

#### 2. Власний метод-розширення `TopBy`

`TopBy<T>(this IEnumerable<T>, Func<T, int> key, int n, Func<T, string>? tieBreaker)` об'єднує
`OrderByDescending`, `ThenBy` і `Take`. Його використовують два звіти: `TopByQuantity` і `TopMoved`,
тому правило «топ-N з другим ключем» записано в одному місці.

#### 3. Синтаксис запитів (`report-query`)

```csharp
from product in source
group product by product.Unit into g
orderby g.Sum(p => p.Quantity) descending
select new GroupSummary(g.Key, g.Count(), g.Sum(p => p.Quantity))
```

Той самий звіт `ByUnit` записано двома способами, і `SequenceEqual` підтверджує однаковий результат
(`Результати однакові: True`). Для групування з підсумками синтаксис запитів читається ближче до SQL:
окремо видно, що групуємо, за чим сортуємо і що вибираємо. Для звітів з `Where`, `ThenBy` і `Take`
зручніший ланцюжок методів, який читається зліва направо. Обмеження: у `group ... by` не можна передати
`StringComparer`, тому версія в синтаксисі запитів розрізняє «шт» і «ШТ», а методна версія з
`OrdinalIgnoreCase` об'єднує їх.

#### 4. Stopwatch на 100 000 записів (`report-bench`)

Дані генеруються з фіксованим seed, кожен варіант виконується один раз для прогріву й 5 разів для
вимірювання (береться середнє).

| Варіант | Середній час, мс |
|---|---|
| 1. Один ланцюжок, без `ToList` усередині | 35,78 |
| 2. `ToList` усередині ланцюжка | 34,76 |
| 3. Запит двічі, без матеріалізації | 3,01 |
| 4. Запит один раз + `ToList` | 1,45 |

Висновок: у варіантах 1 і 2 час практично однаковий (різниця в межах похибки вимірювання), бо `OrderBy`
сам буферизує всю послідовність, і проміжний `ToList` перед ним майже нічого не додає. У варіантах 3 і 4
матеріалізація виправдана: без неї кожен виклик (`Count()`, `Sum()`) проходить усе джерело заново, тому
варіант 3 повільніший приблизно вдвічі (3,01 проти 1,45 мс). Контрольні суми збігаються в парах 1 і 2,
3 і 4, тож різниця лише в часі. Точні значення залежать від комп'ютера й змінюються між запусками.

#### Запуск додаткових

| Команда | Результат |
|---|---|
| `dotnet run --project src/Cli -- report-moves` | Join і GroupJoin: рядки переміщень і топ-3 товари |
| `dotnet run --project src/Cli -- report-query` | `ByUnit` у двох синтаксисах і порівняння |
| `dotnet run --project src/Cli -- report-bench` | Stopwatch: 4 варіанти на 100 000 записів |

## Лабораторна 8: async/await, скасування, доменні винятки, unit-тести

### Класифікація помилок

- `ArgumentException` / `ArgumentOutOfRangeException`: некоректне значення аргументу
  (порожній SKU, від'ємна кількість). Це перевірки в `Product.Create`, `RegisterArrival`, `Issue`.
- `DomainException` (`src/Core/DomainException.cs`): порушення бізнес-правила за коректних
  аргументів: видача більша за залишок, недозволений перехід стану переміщення, переповнення
  складу, відсутній запис, дубль id.
- `IOException`, `FileNotFoundException`, `JsonException`: технічні помилки. Вони не маскуються
  під доменні й обробляються в Cli окремо.
- `OperationCanceledException`: очікуване скасування, а не помилка. Усі `catch` ставлять її першою.

### Асинхронний імпорт

- `ICatalogImporter.LoadAsync(path, ct)` (`src/Core/Abstractions`) і реалізація
  `JsonCatalogImporter` (`src/Core/Storage`) читають файл через `FileStream` з `useAsync: true`
  і `JsonSerializer.DeserializeAsync`, передають токен усюди та перевіряють його в циклі.
- Некоректний запис дає `DomainException` з номером запису; оригінальний виняток зберігається
  в `InnerException`.
- `CatalogService.ImportAsync(importer, path, ct)` додає лише нові записи (повторний імпорт
  не дублює їх), для кожного піднімає подію `Added` і повертає кількість доданих.
- У рішенні немає `.Result`, `.Wait()` і `async void`.

### Скасування

Режим `--import-async [файл] [--cancel-after мс]`. Скасувати можна через Ctrl+C
(`Console.CancelKeyPress`) або автоматично через таймер (`CancelAfter`). Порядок обробки:
`OperationCanceledException` → `DomainException` → `FileNotFoundException` → `JsonException` → `IOException`.

| Команда | Результат |
|---|---|
| `dotnet run --project src/Cli -- --import-async data/sample.json` | `Імпортовано записів: 3`, повторний імпорт: 0 |
| `dotnet run --project src/Cli -- --import-async data/bad.json` | `Дані відхилено: Запис 3: SKU не може бути порожнім ...` |
| `dotnet run --project src/Cli -- --import-async data/nope.json` | `Файл не знайдено: ...` |
| `dotnet run --project src/Cli -- --import-async data/broken.json` | `Некоректний JSON (технічна помилка): ...` |
| `dotnet run --project src/Cli -- --import-async data/big.json --cancel-after 30` | `Імпорт скасовано.` |

Великий файл для перевірки скасування генерується локально і не комітиться (`data/big.json` в `.gitignore`):

```bash
awk 'BEGIN{printf "["; for(i=1;i<=200000;i++){ if(i>1) printf ","; printf "{\"Id\":\"B-%d\",\"Sku\":\"SKU-B%d\",\"Name\":\"Товар %d\",\"Unit\":\"шт\",\"Quantity\":%d}\n", i,i,i,i%500 } printf "]"}' > data/big.json
```

### Тести

Проєкт `tests/Core.Tests` (xUnit) посилається лише на `Core`, не на `Cli`. Сховище в тестах це
`InMemoryCatalogStore`, дані: `TestData.Items()` з чотирьох записів. Диск потрібен лише одному
тесту (тимчасовий файл видаляється у `finally`).

```bash
dotnet test
```

Результат: `total: 7; failed: 0` (шість тестових методів, `[Theory]` запускається двічі).

- `Receive_WithNegativeQuantity_Throws_AndKeepsState`: відмова і незмінний стан
- `Add_RaisesChangedExactlyOnce`: подія піднімається один раз
- `LowStock_CountsOnlyBelowThreshold` (`[Theory]`, пороги 10 і 1): звіт на кількох наборах
- `TopByQuantity_IsDeterministic`: топ-N з однаковим результатом
- `ImportAsync_WhenAlreadyCancelled_Throws`: скасований токен
- `ImportAsync_WithBadRecord_ThrowsDomainException_AndAddsNothing`: поганий запис у тимчасовому файлі
### Додаткові завдання (лаб. 8)

#### 1. Потоковий імпорт (`IAsyncEnumerable`)

`ICatalogImporter.LoadStreamAsync` повертає `IAsyncEnumerable<Product>`: записи віддаються по одному
(`DeserializeAsyncEnumerable` + `yield return`), весь файл не тримається в пам'яті. Токен приходить
через `[EnumeratorCancellation]` на параметрі, а в `CatalogService.ImportStreamAsync` споживається
через `await foreach ... .WithCancellation(ct)`.

Компроміс: потоковий імпорт не атомарний. При поганому записі №3 записи 1 і 2 уже додані
(звичайний `ImportAsync` у цьому випадку не додає нічого). Скасування на великому файлі лишає
частину записів у каталозі.

| Команда | Результат |
|---|---|
| `dotnet run --project src/Cli -- --import-async data/bad.json --stream` | `Дані відхилено: Запис 3...`, у каталозі лишилось 2 |
| `dotnet run --project src/Cli -- --import-async data/bad.json` | те саме повідомлення, у каталозі 0 |
| `dotnet run --project src/Cli -- --import-async data/big.json --stream --cancel-after 300` | скасовано, у каталозі встигло з'явитись частину записів (наприклад, 65274) |

#### 2. Зв'язані токени і таймаут

`CatalogService.ImportWithTimeoutAsync` створює `CancellationTokenSource(timeout)` і зв'язує його з
токеном користувача через `CancellationTokenSource.CreateLinkedTokenSource`. Фільтр
`catch ... when (timeoutCts.IsCancellationRequested && !userToken.IsCancellationRequested)`
перетворює скасування від таймера на `TimeoutException`, а скасування користувачем лишається
`OperationCanceledException`. Тести (`TimeoutTests`) з імпортером, що чекає безкінечно, доводять обидва
випадки без диска.

| Команда | Результат |
|---|---|
| `dotnet run --project src/Cli -- --import-async data/big.json --timeout 30` | `Час вичерпано: Імпорт перевищив ліміт часу 30 мс.` |
| `dotnet run --project src/Cli -- --import-async data/big.json --timeout 60000` | імпортовано 200000 |
| `dotnet run --project src/Cli -- --import-async data/big.json --cancel-after 30` | `Імпорт скасовано.` |

#### 3. `IProgress<int>`

`ImportAsync` і `ImportWithTimeoutAsync` приймають необов'язковий `IProgress<int>` і звітують про відсоток
лише коли він змінився (не 200000 разів, а не більше 100). `Core` нічого не знає про консоль.
У Cli використано власний синхронний `SyncProgress<T>` замість `Progress<T>`: у консольному застосунку
немає `SynchronizationContext`, і `Progress<T>` викликав би обробник з пулу потоків, тому відсотки
могли б з'явитись пізніше за наступний вивід. У потоковому режимі відсотків немає, бо загальна
кількість записів наперед невідома. Тести: 4 записи дають послідовність 25, 50, 75, 100.

`dotnet run --project src/Cli -- --import-async data/sample.json` виводить `Прогрес: 100%` (проміжні
значення перемальовуються на одному рядку), потім `Імпортовано записів: 3`.

#### 4. Покриття тестами

```bash
dotnet test --collect:"XPlat Code Coverage"
```

Загальне покриття `Core`: 26,9% рядків (185 з 688) і 21,8% гілок (43 з 197). Повністю покрито
`JsonCatalogImporter`; `InMemoryCatalogStore` 77%, `Product` 60%, `CatalogService` 43%, `ReportService` 16%.
Не покрито код попередніх лабораторних (CSV-імпортери, файлове й кешуюче сховища, `Movement`,
`Warehouse`, `WarehouseService`) і демонстраційний код (`DeferredExecutionDemo`, `LinqBenchmark`,
`EnvironmentInfo`, `SampleData`). Це прийнятно: тести цієї лабораторної цілять у нову логіку (імпорт,
скасування, події, винятки, звіти), а решта перевіряється сценаріями Cli, працює з диском або консоллю.
Покриття не є самоціллю: 100% не гарантує коректності.

Після додаткових завдань `dotnet test` дає `total: 13; failed: 0`.

## Лабораторна 9: шляхи, конфігурація, secrets

### Профілі

Профіль обирається змінною `CROSSAPP_ENVIRONMENT` (за замовчуванням `Development`).

| Профіль | Logging:MinimumLevel | Де лежать дані |
|---|---|---|
| Development | Debug (видно рядки `[debug]`) | `<каталог програми>/data/items.json` |
| Production | Warning | `LocalApplicationData/CrossApp/items.json` (на Windows `%LOCALAPPDATA%\CrossApp`) |

### Ключі конфігурації

| Ключ | Значення за замовчуванням | Змінна середовища |
|---|---|---|
| `EnvironmentName` | `Development` | `CROSSAPP_EnvironmentName` |
| `Logging:MinimumLevel` | `Information` | `CROSSAPP_Logging__MinimumLevel` |
| `Storage:DataPath` | `data` | `CROSSAPP_Storage__DataPath` або `CROSSAPP_DATA_PATH` |
| `Storage:FileName` | `items.json` | `CROSSAPP_Storage__FileName` |
| `Warehouse:DefaultUnit` | `шт` | `CROSSAPP_Warehouse__DefaultUnit` |
| `Integration:ApiKey` | немає (лише user-secrets або env) | `CROSSAPP_Integration__ApiKey` |

Порядок джерел (пізніше перекриває раніше): `appsettings.json`, `appsettings.{Environment}.json`, user-secrets, змінні `CROSSAPP_*`, аргументи командного рядка (`--Storage:FileName=x.json`). Відносний `DataPath` будується від `AppContext.BaseDirectory`, тому запуск з будь-якого каталогу дає той самий файл.

### Команди

```bash
dotnet run --project src/Cli -- config                     # усі налаштування
dotnet run --project src/Cli -- export                     # експорт SampleData у файл даних
dotnet run --project src/Cli -- export data/sample.json    # експорт з JSON-файлу
dotnet run --project src/Cli -- import                     # імпорт колекції з файлу даних
```

### Змінні середовища

PowerShell:

```powershell
$env:CROSSAPP_DATA_PATH = "custom-data"
$env:CROSSAPP_ENVIRONMENT = "Production"
$env:CROSSAPP_Integration__ApiKey = "from-env"
dotnet run --project src/Cli -- config
```

bash:

```bash
CROSSAPP_DATA_PATH=custom-data dotnet run --project src/Cli -- export
CROSSAPP_ENVIRONMENT=Production dotnet run --project src/Cli -- config
```

### Secret

```bash
dotnet user-secrets init --project src/Cli
dotnet user-secrets set "Integration:ApiKey" "<ваш-ключ>" --project src/Cli
dotnet user-secrets list --project src/Cli
```

Значення зберігається поза репозиторієм: Windows `%APPDATA%\Microsoft\UserSecrets\<UserSecretsId>\secrets.json`, Linux/macOS `~/.microsoft/usersecrets/<UserSecretsId>/secrets.json`. У репозиторії лише `UserSecretsId` у `Cli.csproj`. Програма друкує тільки «ApiKey: присутній, довжина N».

### Файл даних

JSON-масив `ProductDto` у camelCase (`id`, `sku`, `name`, `unit`, `quantity`), з відступами і кирилицею без `\uXXXX`. Запис атомарний: спочатку `items.json.tmp`, потім `File.Move` з заміною.

## Лабораторна 10: Minimal API, CRUD, валідація, OpenAPI (Scalar)

### Структура

`src/Api` — друга точка входу поряд із `src/Cli`. Обидва проєкти використовують один `Core`; `Core` не залежить від ASP.NET Core.

```
src/Api/
  Program.cs                          DI, OpenAPI/Scalar, ProblemDetails, обробники винятків
  Contracts/ProductDto.cs             вихідний DTO (і LowStockDto)
  Contracts/SaveProductRequest.cs     вхідний DTO
  Contracts/PagedResult.cs            відповідь списку { items, total }
  Endpoints/ProductEndpoints.cs       маршрути /api/products
  Validators/SaveProductRequestValidator.cs   правила валідації (FluentValidation)
  Filters/ValidationFilter.cs         endpoint filter для POST і PUT
  Errors/DomainExceptionHandler.cs    DomainException -> 409
  Properties/launchSettings.json      порт 5080
  Api.http                            запити для VS Code (REST Client)
tests/Api.Tests/                      інтеграційні тести (WebApplicationFactory)
```

### Запуск

```bash
dotnet run --project src/Api --urls http://localhost:5080
```

Порт: **5080** (також заданий у `src/Api/Properties/launchSettings.json`). У режимі Development доступні документ OpenAPI `http://localhost:5080/openapi/v1.json` та інтерфейс Scalar `http://localhost:5080/scalar/v1`. У Production вони вимкнені (відповідь 404).

### Маршрути

| Метод | Шлях | Тіло | Коди |
|---|---|---|---|
| GET | /health | немає | 200 |
| GET | /api/products?page=1&pageSize=20&search=... | немає | 200 (`{ items, total }`), 400 |
| GET | /api/products/{id} | немає | 200, 404 |
| GET | /api/products/low-stock?threshold=5 | немає | 200, 400 |
| POST | /api/products | SaveProductRequest | 201 (+ `Location`), 400, 409 |
| PUT | /api/products/{id} | SaveProductRequest | 200, 400, 404, 409 |
| DELETE | /api/products/{id} | немає | 204, 404 |

`SaveProductRequest`: `sku` (обов'язковий, до 50 символів), `name` (обов'язкова, до 200), `unit` (обов'язкова, до 20), `quantity` (ціле, не менше 0). Ідентифікатор генерує сервер.

### Приклади curl

```bash
curl -i -X POST http://localhost:5080/api/products \
  -H "Content-Type: application/json" \
  -d '{"sku":"A-100","name":"Cement M400","unit":"bag","quantity":40}'
# 201 Created, Location: /api/products/<id>
# {"id":"<id>","sku":"A-100","name":"Cement M400","unit":"bag","quantity":40}

curl -i http://localhost:5080/api/products/<id>                 # 200
curl -i -X PUT http://localhost:5080/api/products/<id> \
  -H "Content-Type: application/json" \
  -d '{"sku":"A-100","name":"Cement M500","unit":"bag","quantity":35}'   # 200
curl -i -X DELETE http://localhost:5080/api/products/<id>       # 204
curl -i http://localhost:5080/api/products/<id>                 # 404

curl -i -X POST http://localhost:5080/api/products \
  -H "Content-Type: application/json" \
  -d '{"sku":"","name":"X","unit":"","quantity":-1}'
# 400, "errors": { "Sku": [...], "Unit": [...], "Quantity": [...] }

curl -i "http://localhost:5080/api/products/low-stock?threshold=50"   # 200
```

У Git Bash на Windows кирилицю в `-d` curl може передати не в UTF-8 і отримати 400. Тоді передавайте тіло файлом: `--data-binary @data/body.json` (файл у UTF-8). Запити з файлу `src/Api/Api.http` (розширення REST Client для VS Code) такої проблеми не мають.

### Помилки

- Порушення правил валідації: `400` і `ValidationProblem` (`errors`: поле → список повідомлень).
- Порожнє тіло, зіпсований JSON, неправильний тип поля (`"quantity":"abc"`): `400` у форматі ProblemDetails.
- Немає ресурсу: `404`.
- `DomainException` з Core (наприклад, дубль id): `409 Conflict`; `ArgumentException` з `Product.Create`: `400`.
- Непередбачений виняток: `500` у форматі ProblemDetails (RFC 9457) без тексту винятку, шляхів і stack trace; деталі лишаються в логах сервера (`traceId` зв'язує відповідь і лог).

### Рішення

- **DTO окремо від доменної сутності.** `Product` має інваріанти й фабрику `Create`; клієнт бачить лише `ProductDto`. Зміни всередині `Product` не ламають формат JSON. Окремий `Api.Contracts.ProductDto` не залежить від `Core.Dto.ProductDto` (формат файлу з лаби 9).
- **Час життя сховища.** `ICatalogStore` зареєстровано як Singleton: дані мають жити між запитами (Scoped/Transient створювали б порожнє сховище на кожен запит). Запити обробляються паралельно, тому `InMemoryCatalogStore` захищено `lock`, а `List()` повертає копію.
- **Сховище синхронне.** `ICatalogStore` лишається синхронним (рішення з лаб. 9); заміна на EF Core + SQLite не змінює маршрути та формат відповідей, бо маршрути залежать лише від інтерфейсу.
- **Тільки Development.** OpenAPI і Scalar вмикаються лише в Development, щоб не розкривати опис API у Production.

### Додаткові завдання (лаб. 10)

#### 1. Пагінація і пошук

`GET /api/products?page=1&pageSize=20&search=cement` повертає `{ "items": [...], "total": N }`. `page` починається з 1, `pageSize` від 1 до 100, `search` шукає підрядок у `sku` і `name` без урахування регістру; записи відсортовані за `sku`. Некоректні `page`/`pageSize` дають 400.

#### 2. FluentValidation через endpoint filter

Правила валідації винесені з `SaveProductRequest` у `SaveProductRequestValidator` (FluentValidation 11). `ValidationFilter<T>` підключений до POST і PUT через `AddEndpointFilter` і повертає 400 `ValidationProblem` ще до виклику обробника. Тексти й формат помилок не змінилися.

#### 3. `DomainException` → 409

`DomainExceptionHandler` (`IExceptionHandler`) перетворює `DomainException` на `409 Conflict` у форматі ProblemDetails; інші винятки по-старому дають 500 без деталей.

#### 4. Інтеграційні тести

`tests/Api.Tests` (xUnit, `WebApplicationFactory<Program>`): POST дає 201, а `Location` веде до створеного запису; 400 з переліком полів; 404 для невідомого id; DELETE → GET дає 404; пошук і пагінація. Запуск: `dotnet test`.

## Лабораторна 11: EF Core, SQLite, міграції

### Структура

- `src/Core`: доменна модель та інтерфейси, без EF Core.
- `src/Infrastructure`: `Persistence/` (`ProductRow`, `BatchRow`, `AppDbContext`), `EfCatalogStore.cs`, `Migrations/`.
- `src/Api`: `Program.cs` реєструє `AddDbContext` і `AddScoped<ICatalogStore, EfCatalogStore>`.
- Залежності: Api → Core, Infrastructure; Infrastructure → Core.

### Рядок підключення

Ключ `ConnectionStrings:AppDb` у `appsettings.json`, за замовчуванням `Data Source=data/app.db`. Відносний шлях рахується від каталогу застосунку, файл: `src/Api/data/app.db`. Змінити можна змінною середовища `ConnectionStrings__AppDb`.

### Міграції

```bash
dotnet tool install --global dotnet-ef --version "10.*"
dotnet ef migrations add <Назва> --project src/Infrastructure --startup-project src/Api
dotnet ef database update --project src/Infrastructure --startup-project src/Api
```

У Development схема застосовується автоматично при старті. Файли `*.db` у git не додаються, `Migrations/` додаються.

### Як скинути БД

Зупинити Api, видалити `src/Api/data/app.db*` і виконати `dotnet ef database update ...`.

### Рішення

- Persistence-моделі `ProductRow` і `BatchRow` (1:N, каскадне видалення), `Product` не змінено.
- Дублікат артикула або id дає `409` через `DomainException` і `DomainExceptionHandler`.
- Тести працюють із тимчасовою БД (`ApiFactory`).
- Відмінність від лаб. 10: сховище в пам'яті було Singleton, а `EfCatalogStore` зареєстровано як Scoped, бо `DbContext` не потокобезпечний і має жити один запит. `lock` більше не потрібен: за паралельний доступ відповідає база.

## Лабораторна 12: Blazor-клієнт до Api

### Режим Blazor і де виконується код

`src/Web` це Blazor Web App (.NET 10) у режимі **Interactive Server**: кожна сторінка має директиву `@rendermode InteractiveServer`. C#-код компонентів виконується на сервері Web, а браузер отримує оновлення інтерфейсу через з'єднання SignalR. Запити до Api виконує `HttpClient` на сервері Web (між серверами), тому браузерний механізм CORS до них не застосовується. Web не посилається на Infrastructure, не містить рядка підключення до бази і працює лише з HTTP-контрактом Api.

### Запуск (два процеси)

```bash
# термінал 1
dotnet run --project src/Api --urls http://localhost:5080
# термінал 2
dotnet run --project src/Web --urls http://localhost:5090
```

Api: `http://localhost:5080` (Scalar: `/scalar/v1`), Web: `http://localhost:5090/products`.

### Конфігурація

| Проєкт | Ключ | Значення за замовчуванням |
|---|---|---|
| Web | `Api:BaseUrl` | `http://localhost:5080` |
| Web | `Ui:LowStockThreshold` | `5` |
| Api | `Cors:WebOrigin` | `http://localhost:5090` |

Змінити значення можна змінною середовища, наприклад `Api__BaseUrl`.

### CORS

Api має політику CORS `web` з дозволеним origin із `Cors:WebOrigin`. Для Interactive Server вона не потрібна, бо запит до Api робить сервер Web. Вона потрібна, щоб той самий Api можна було викликати з браузера (наприклад, Blazor WebAssembly) з іншого origin.

### Структура

- `src/Contracts`: спільні DTO (`ProductDto`, `LowStockDto`, `SaveProductRequest`, `PagedResult<T>`) у просторі імен `Api.Contracts`. Проєкт не залежить від Core та Infrastructure. Перетворення `Product → ProductDto` (`ProductMappings`) лишилось у `src/Api/Contracts`, бо потребує Core.
- `src/Web/Contracts/ProductModel.cs`: модель форми з DataAnnotations, `ApiResult`, відповіді 400 і 409;
- `src/Web/Services/ProductsApiClient.cs`: типізований клієнт Api;
- `src/Web/Components/Pages/Products.razor`: список з пошуком, сортуванням і видаленням;
- `src/Web/Components/Pages/ProductEdit.razor`: створення (`/products/new`) і редагування (`/products/{id}`).

Залежності: Web → Contracts; Api → Core, Infrastructure, Contracts.

### Сторінки, маршрути UI і виклики Api

| Сторінка | Маршрут UI | Виклик Api | Коди відповіді |
|---|---|---|---|
| Список | `/products` | `GET /api/v1/products?pageSize=100&sort=...&desc=...&search=...` | 200 |
| Список (видалення) | `/products` | `DELETE /api/v1/products/{id}` | 204, 404 |
| Створення | `/products/new` | `POST /api/v1/products` | 201, 400, 409 |
| Редагування | `/products/{id}` | `GET /api/v1/products/{id}`, потім `PUT /api/v1/products/{id}` | GET: 200, 404; PUT: 200, 400, 404, 409 |

### Обробка помилок

- **Api недоступний:** повідомлення «Api недоступний. Перевірте, чи запущено src/Api.» на сторінці списку, форми та після видалення.
- **404:** «Запис не знайдено — можливо, його вже видалили.»
- **400:** загальне повідомлення і текст помилок біля відповідних полів форми. Клієнтська валідація (`Required`, `Range`) лише для зручності, довжину і формат перевіряє сервер.
- **409:** текст доменної помилки з відповіді Api (наприклад, дублікат артикула).
- Клієнтська валідація не замінює серверну, і Web не звертається до бази напряму.

### Додаткові завдання

- **Видалення з підтвердженням.** Кнопка «Видалити» в рядку показує питання «Видалити «…»?» з кнопками «Так» і «Ні». Після «Так» клієнт викликає `DELETE`, а потім заново завантажує список без переходу на іншу сторінку. Якщо запис уже видалено (404), показується повідомлення.
- **Пошук і сортування на боці Api.** `GET /api/v1/products?search=...&sort=sku|name|quantity&desc=true|false`. За замовчуванням сортування за артикулом за зростанням. За однакових значень порядок визначає артикул. Некоректне значення `sort` повертає 400 з полем `sort`. UI лише передає параметри, самого сортування в UI немає.
- **Спільний проєкт `src/Contracts`.** На нього посилаються Api і Web, форма JSON описана в одному місці. Плюс: зміна поля ламає збірку обох проєктів одразу, а не під час роботи. Мінус: клієнт і сервер зв'язані спільним кодом, тож клієнт на іншій платформі чи в іншої команди такий проєкт не використає, а будь-яка зміна контракту змушує перезбирати обидва.
- **Скасування запиту.** Список і завантаження запису у формі працюють із `CancellationTokenSource`. Новий запит скасовує попередній (старі відповіді не затирають нові), а вихід зі сторінки (`Dispose`) скасовує поточний. Збереження (`POST`, `PUT`) свідомо не скасовується, щоб запис не обривався посередині.

### Тести

`dotnet test` виконує 24 тести (21 раніше + 3 на сортування). У `tests/Api.Tests/AssemblyInfo.cs` вимкнено паралельний запуск тестових класів: `ApiFactory` передає шлях до тимчасової БД через змінну середовища, яка одна на весь процес, і два класи одночасно вказували б на одну базу.

## Лабораторна 13: рефакторинг за шарами, контракти API, .editorconfig

### Шари
Схема залежностей наведена в розділі [Архітектура](#архітектура). `dotnet list src/Core/Core.csproj package` показує, що в Core немає пакетів EF Core і ASP.NET Core.

### Формат помилок
Усі помилки Api повертаються у форматі ProblemDetails (RFC 9457), `Content-Type: application/problem+json`:
- 400: помилки валідації, словник `errors` за полями;
- 404: неіснуючий id, `title` і `detail`;
- 409: порушення доменного правила (`DomainException` → `DomainExceptionHandler`).

Назви полів JSON задано явно в camelCase (`JsonNamingPolicy.CamelCase`).

### Стиль коду
`.editorconfig` задає форматування для всього репозиторію, `.gitattributes` фіксує кінці рядків LF, `Directory.Build.props` вмикає аналізатори (`latest-recommended`) для всіх проєктів.

```bash
dotnet format --verify-no-changes
dotnet build -warnaserror
```

### Видалено
- `src/Core/EnvironmentInfo.cs`: демонстрація з лаб. 2, яку ніхто не викликав.
- `Counter.razor`, `Weather.razor`: сторінки шаблону Blazor, відсутні в меню.
### Додаткові завдання

**Directory.Build.props.** Спільні для всіх проєктів `LangVersion`, `Nullable`, `ImplicitUsings`, аналізатори та `TreatWarningsAsErrors`. У `.csproj` залишилось лише те, що відрізняється між проєктами.

**Тест-вартовий архітектури.** `tests/Core.Tests/ArchitectureTests.cs` через рефлексію перевіряє, що збірка Core не посилається на EF Core, SQLite, ASP.NET Core, Infrastructure, Api чи Web. `tests/Api.Tests/ArchitectureTests.cs` перевіряє, що Infrastructure залежить від Core, але не від Api чи ASP.NET Core.

**Версіонування маршрутів.** Усі маршрути мають префікс `/api/v1/products`. Контракт v1 не змінюється несумісно: нові поля можна лише додавати. Якщо знадобиться несумісна зміна (перейменування чи видалення поля, інший формат), з'явиться група `/api/v2/...` з новими DTO, а v1 працюватиме паралельно, доки клієнти не перейдуть, після чого її буде видалено.

```bash
curl -s http://localhost:5080/api/v1/products
```