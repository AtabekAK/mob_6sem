# RectangleTrainer — Документация для защиты проекта

> **Как пользоваться этим документом на защите:**
> Каждый раздел соответствует одному критерию. Открой терминал в папке `RectangleTrainer/`,
> вставляй команды по очереди и комментируй что происходит на экране.

---

## КРИТЕРИЙ 1 — Среда разработки: Visual Studio 2026 / Visual Studio Code

### Что сказать:
Проект разработан в Visual Studio 2022/2026. Решение оформлено как стандартный `.sln`-файл,
который открывается двойным кликом в Visual Studio или командой `code .` в VS Code
(с расширением C# Dev Kit).

### Что показать:
- Файл `RectangleTrainer.sln` — стандартный формат Visual Studio
- В VS Code виден файл `.vscode/` (если есть) или просто открыть папку командой `code .`
- В Visual Studio — Solution Explorer показывает три проекта

### Команды для демонстрации:
Убедиться что .sln на месте
Get-Item RectangleTrainer.sln
Открыть в VS Code прямо из терминала
code .

---

## КРИТЕРИЙ 2 — Язык и платформа: C#, актуальная версия .NET

### Что сказать:
Используется C# 12 и .NET 8 — это актуальная LTS-версия платформы на момент разработки.
Все проекты явно указывают `<TargetFramework>net8.0</TargetFramework>` (Core, Tests, Console)
или `net8.0-windows` (WPF).

### Что показать в коде:
- `RectangleTrainer.Core.csproj` > `<TargetFramework>net8.0</TargetFramework>`
- Использование фич C# 12: `record`-типы, nullable reference types (`<Nullable>enable</Nullable>`),
  implicit usings, pattern matching в `switch`

### Команды для демонстрации:
Показать версию SDK
dotnet --version
Показать все TargetFramework в проектах
Select-String -Path "**/*.csproj" -Pattern "TargetFramework" -Recurse

---

## КРИТЕРИЙ 3 — Архитектура: логика в отдельных классах, библиотека классов

### Что сказать:
Вся бизнес-логика вынесена в отдельный проект `RectangleTrainer.Core` — это чистая
библиотека классов (тип проекта `classlib`). Она не содержит ни одной ссылки на WPF,
WinForms или любой другой UI-фреймворк. Это доказывает `<TargetFramework>net8.0</TargetFramework>`
без `<UseWPF>true</UseWPF>`.

Библиотека разбита на слои:

| Папка | Что содержит |
|---|---|
| `Enums/` | Перечисления GameMode, MeasureMode, TaskType |
| `Models/` | Доменные классы: BaseTask, GameTask, GameSession, RectangleModel |
| `Events/` | EventArgs-классы для событий GameEngine |
| `Settings/` | AppSettings — сохранение/загрузка настроек |
| `Services/` | TaskGenerator, TaskValidator (ITaskValidator), GameEngine |

### Что показать в коде:
Открыть `RectangleTrainer.Core.csproj` и показать что там нет `<UseWPF>`:
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>   <!-- кроссплатформенная! -->
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
</Project>
```

### Команды для демонстрации:
Показать структуру Core-библиотеки
Get-ChildItem RectangleTrainer.Core -Recurse -Filter "*.cs" | Select-Object FullName
Убедиться что в Core нет ни одного using System.Windows
Select-String -Path "RectangleTrainer.Core/**/*.cs" -Pattern "System.Windows" -Recurse
Результат: пусто — Core не зависит от WPF

---

## КРИТЕРИЙ 4 — Переиспользование Core в разных типах приложений

### Что сказать:
На один и тот же `RectangleTrainer.Core.dll` ссылаются три разных типа приложений:
- `RectangleTrainer.Wpf` — графическое WPF-приложение
- `RectangleTrainer.Console` — консольное приложение
- `RectangleTrainer.Tests` — тестовый проект xUnit

Ни в одном из этих проектов Core-код не копировался — только `<ProjectReference>`.
Это доказывает реальную переиспользуемость библиотеки.

### Что показать:
В каждом `.csproj` есть одна и та же строка:
```xml
<ProjectReference Include="..\RectangleTrainer.Core\RectangleTrainer.Core.csproj" />
```

### Команды для демонстрации:
Найти все ссылки на Core во всех проектах
Select-String -Path "**/*.csproj" -Pattern "RectangleTrainer.Core" -Recurse
Запустить WPF (GUI)
dotnet run --project RectangleTrainer.Wpf
Запустить Console (та же логика, другой UI)
dotnet run --project RectangleTrainer.Console -- --mode Learning --count 3

---

## КРИТЕРИЙ 5 — Объектная модель: классы, свойства, события, коллекции, наследование, интерфейсы

### Что сказать:
В проекте использованы все ключевые средства объектно-ориентированного программирования C#.

---

### 5.1 Классы и свойства

`RectangleModel` — неизменяемая модель прямоугольника с вычисляемыми свойствами:
```csharp
// Models/GameModels.cs
public class RectangleModel
{
    public int Width  { get; }
    public int Height { get; }
    public int Perimeter => 2 * (Width + Height);  // вычисляемое свойство
    public int Area      => Width * Height;          // вычисляемое свойство

    public RectangleModel(int width, int height)
    {
        if (width  <= 0) throw new ArgumentOutOfRangeException(nameof(width));
        if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));
        Width = width; Height = height;
    }
}
```

---

### 5.2 Наследование

`GameTask` наследует от абстрактного `BaseTask`. Все EventArgs-классы наследуют от `EventArgs`:
```csharp
// Models/GameModels.cs
public abstract class BaseTask
{
    public Guid   Id            { get; } = Guid.NewGuid();
    public string QuestionText  { get; set; } = "";
    public string HintText      { get; set; } = "";
    public int    CorrectAnswer { get; set; }
}

public class GameTask : BaseTask   // <-- наследование
{
    public TaskType      Type        { get; set; }
    public MeasureMode   MeasureMode { get; set; }
    public GameMode      GameMode    { get; set; }
    public RectangleModel Rectangle  { get; set; } = null!;
}

// Events/GameEvents.cs
public class ScoreChangedEventArgs  : EventArgs { public int NewScore; public int Delta; }
public class LivesChangedEventArgs  : EventArgs { public int Lives; public bool InfinityLives; }
public class GameOverEventArgs      : EventArgs { public int FinalScore; }
public class AnswerCheckedEventArgs : EventArgs { public bool IsCorrect; public GameTask Task = null!; }
```

---

### 5.3 Интерфейсы

`ITaskValidator` — интерфейс проверки ответов. `TaskValidator` реализует его.
`GameEngine` принимает `ITaskValidator` через конструктор (Dependency Injection):
```csharp
// Services/TaskValidator.cs
public interface ITaskValidator
{
    bool ValidateAnswer(GameTask task, int answer);
    bool ValidateDrawing(GameTask task, int width, int height);
}

public class TaskValidator : ITaskValidator   // <-- реализация интерфейса
{
    public bool ValidateAnswer(GameTask task, int answer) =>
        task?.CorrectAnswer == answer;

    public bool ValidateDrawing(GameTask task, int width, int height) { ... }
}

// Services/GameEngine.cs
public GameEngine(int? seed = null, ITaskValidator? validator = null)
{
    _validator = validator ?? new TaskValidator();  // DI через конструктор
}
```

---

### 5.4 События

`GameEngine` публикует четыре события — UI подписывается на них:
```csharp
// Services/GameEngine.cs
public event EventHandler<ScoreChangedEventArgs>?  ScoreChanged;
public event EventHandler<LivesChangedEventArgs>?  LivesChanged;
public event EventHandler<GameOverEventArgs>?      GameOver;
public event EventHandler<AnswerCheckedEventArgs>? AnswerChecked;
```

Подписка в Console-приложении:
```csharp
// Console/Program.cs
engine.ScoreChanged  += (_, e) => Console.WriteLine($"Счёт: {e.NewScore}");
engine.AnswerChecked += (_, e) => Console.WriteLine(e.IsCorrect ? "Верно!" : "Неверно");
engine.GameOver      += (_, e) => Console.WriteLine($"Игра окончена! {e.FinalScore}");
```

---

### 5.5 Коллекции

В MainWindow.xaml.cs для построения прямоугольника мышью:
```csharp
private readonly List<Point>   _points = new();   // вершины фигуры
private readonly List<Ellipse> _knobs  = new();   // визуальные ручки
```

В тестах — `IEnumerable` через LINQ:
```csharp
string hearts = string.Concat(Enumerable.Repeat("¦", session.Lives));
```

---

### Команды для демонстрации:
Найти все реализации интерфейса ITaskValidator
Select-String -Path "**/*.cs" -Pattern "ITaskValidator" -Recurse
Найти все объявления событий в проекте
Select-String -Path "**/*.cs" -Pattern "public event" -Recurse
Найти наследование
Select-String -Path "**/*.cs" -Pattern ": BaseTask|: EventArgs|: ITaskValidator" -Recurse

---

## КРИТЕРИЙ 6 — Графический интерфейс: WPF

### Что сказать:
Реализован полноценный WPF-интерфейс в стиле Duolingo. Главное окно содержит:
- Левую панель настроек с RadioButton-переключателями
- Игровую область с Canvas для рисования прямоугольника мышью
- Панель обратной связи с цветовой индикацией (зелёный/красный)
- ProgressBar прогресса и индикатор жизней

### Что показать:
- Запустить приложение и переключать темы (светлая/тёмная) — интерфейс меняется мгновенно
- Показать режим BySides: появляется прямоугольник, вводится число
- Показать режим ByPoints: перетаскивание вершин мышью, живая обратная связь
- Показать Game Over при потере трёх жизней

### Команды для демонстрации:
Запустить WPF-приложение
dotnet run --project RectangleTrainer.Wpf
Собрать Release и запустить .exe напрямую
dotnet build RectangleTrainer.Wpf -c Release

.\RectangleTrainer.Wpf\bin\Release\net8.0-windows\RectangleTrainer.Wpf.exe

---

## КРИТЕРИЙ 7 — Командная строка (CLI)

### Что сказать:
Оба приложения поддерживают запуск через параметры командной строки.
WPF-проект при наличии флага `--demo` или `--help` выделяет консоль через `AllocConsole`
(P/Invoke) и работает как CLI без открытия GUI.
Console-проект изначально консольный и принимает те же параметры.

### Параметры:
| Параметр | Значение | Описание |
|---|---|---|
| `--help` / `-h` / `/?` | — | Справка по всем параметрам |
| `--demo` / `-d` | — | Запуск CLI-режима (только WPF) |
| `--measure` | `BySides` / `ByPoints` | Режим задания |
| `--mode` | `Learning` / `Quiz` | Режим игры |
| `--count` | число | Количество заданий |

### Как реализовано в WPF:
```csharp
// App.xaml.cs
protected override void OnStartup(StartupEventArgs e)
{
    if (e.Args.Length > 0 && IsCliArg(e.Args[0]))
    {
        AllocConsole();                    // P/Invoke — выделяем консоль
        RunCli(e.Args);                    // CLI-логика
        Shutdown();                        // GUI не открывается
        return;
    }
    base.OnStartup(e);                     // обычный запуск GUI
}
```

### Команды для демонстрации:
Справка WPF-проекта
dotnet run --project RectangleTrainer.Wpf -- --help
CLI-демо WPF: 3 задания, режим обучения
dotnet run --project RectangleTrainer.Wpf -- --demo --mode Learning --count 3
CLI-демо WPF: режим Quiz, ByPoints
dotnet run --project RectangleTrainer.Wpf -- --demo --measure ByPoints --mode Quiz --count 5
Console-приложение: справка
dotnet run --project RectangleTrainer.Console -- --help
Console-приложение: 3 задания, обучение
dotnet run --project RectangleTrainer.Console -- --mode Learning --count 3
Console-приложение: 5 заданий по умолчанию (интерактивно)
dotnet run --project RectangleTrainer.Console

---

## КРИТЕРИЙ 8 — Настройки приложения

### Что сказать:
Реализован механизм пользовательских настроек через класс `AppSettings`.
Настройки автоматически загружаются при старте и сохраняются при закрытии окна.
Хранятся в стандартном для Windows месте — `%AppData%`.

### Что сохраняется:
| Настройка | Тип | По умолчанию |
|---|---|---|
| Тема оформления | `bool DarkTheme` | `false` (светлая) |
| Режим измерения | `MeasureMode` | `BySides` |
| Режим игры | `GameMode` | `Quiz` |
| Режим жизней | `bool InfinityLives` | `false` |

### Как реализовано:
```csharp
// Settings/AppSettings.cs
public static AppSettings Load()
{
    var path = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "RectangleTrainer", "settings.json");
    // если файл не существует или повреждён — возвращает defaults, не падает
    if (!File.Exists(path)) return new AppSettings();
    try { return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path))
          ?? new AppSettings(); }
    catch { return new AppSettings(); }
}

public void Save()
{
    var dir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "RectangleTrainer");
    Directory.CreateDirectory(dir);
    File.WriteAllText(Path.Combine(dir, "settings.json"),
        JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
}
```

### Команды для демонстрации:
Посмотреть файл настроек после запуска приложения
Get-Content "$env:APPDATA\RectangleTrainer\settings.json"
Пример содержимого:
{
"DarkTheme": true,
"MeasureMode": 1,
"GameMode": 1,
"InfinityLives": false
}
Удалить настройки (проверить что приложение стартует с defaults)
Remove-Item "$env:APPDATA\RectangleTrainer\settings.json" -ErrorAction SilentlyContinue

dotnet run --project RectangleTrainer.Wpf

---

## КРИТЕРИЙ 9 — Режимы работы

### Что сказать:
В приложении реализованы три независимых параметра режима, которые можно комбинировать:

| Параметр | Значения | Поведение |
|---|---|---|
| `GameMode` | `Learning` (Обучение) | Нет жизней, после ответа всегда показывается подсказка с формулой |
| `GameMode` | `Quiz` (Проверка знаний) | 3 жизни, за каждый неверный ответ -1 жизнь, при 0 — Game Over |
| `MeasureMode` | `BySides` (По сторонам) | Показывается готовый прямоугольник, игрок вводит число |
| `MeasureMode` | `ByPoints` (По точкам) | Игрок сам строит прямоугольник перетаскиванием вершин |
| Lives | `3` / `?` | При Quiz можно включить бесконечные жизни |

### Как реализовано:
```csharp
// Enums/AllEnums.cs
public enum GameMode    { Learning = 0, Quiz = 1 }
public enum MeasureMode { ByPoints = 0, BySides = 1 }
public enum TaskType
{
    CalculatePerimeter,     // вычислить периметр
    CalculateArea,          // вычислить площадь
    DrawByTargetPerimeter,  // построить с заданным периметром
    DrawByTargetArea,       // построить с заданной площадью
    DrawExactSides          // построить точные стороны
}
```

### Команды для демонстрации:
Режим Learning + BySides
dotnet run --project RectangleTrainer.Console -- --mode Learning --measure BySides --count 3
Режим Quiz + ByPoints
dotnet run --project RectangleTrainer.Console -- --mode Quiz --measure ByPoints --count 3

---

## КРИТЕРИЙ 10 — Горячие клавиши, F1-справка

### Что сказать:
В WPF-интерфейсе реализованы три горячих клавиши. Клавиша F1 открывает окно справки,
в котором описаны все горячие клавиши и все параметры командной строки.

| Клавиша | Действие |
|---|---|
| `F1` | Справка по управлению и параметрам командной строки |
| `R` | Новая задача / начать игру |
| `Enter` | Проверить ответ / перейти к следующему заданию |

### Как реализовано:
```csharp
// MainWindow.xaml.cs
private void Window_KeyDown(object sender, KeyEventArgs e)
{
    switch (e.Key)
    {
        case Key.Enter: BtnVerify_Click(this, new RoutedEventArgs()); break;
        case Key.R:     BtnStart_Click(this, new RoutedEventArgs());  break;
        case Key.F1:
            MessageBox.Show(
                "ГОРЯЧИЕ КЛАВИШИ:\n\n" +
                "F1    — Эта справка\n" +
                "R     — Новая задача\n" +
                "Enter — Проверить ответ\n\n" +
                "КОМАНДНАЯ СТРОКА:\n" +
                "  --demo / -d                Запуск в режиме CLI\n" +
                "  --demo --measure ByPoints|BySides\n" +
                "  --demo --mode Learning|Quiz\n" +
                "  --demo --count N           Кол-во заданий\n" +
                "  --help / -h / /?           Справка по CLI",
                "Справка", MessageBoxButton.OK, MessageBoxImage.Information);
            break;
    }
}
```

### Что показать:
- Запустить WPF > нажать F1 > появляется диалог со справкой
- Нажать R > генерируется новое задание
- Ввести ответ > нажать Enter > ответ проверяется

### Команды для демонстрации:
dotnet run --project RectangleTrainer.Wpf
Внутри приложения: нажать F1

---

## КРИТЕРИЙ 11 — Тестирование (xUnit, 16 тестов)

### Что сказать:
Написаны 16 автоматизированных unit-тестов с использованием фреймворка xUnit.
Тесты покрывают: валидацию ответов, построение прямоугольников, генерацию заданий,
работу GameEngine с событиями, граничные случаи (нулевые размеры, исключения).

### Покрытые сценарии:
| Тест | Что проверяет |
|---|---|
| `Perimeter_CorrectAnswer_ReturnsTrue` (?3) | Валидация верного ответа на периметр |
| `Area_CorrectAnswer_ReturnsTrue` (?3) | Валидация верного ответа на площадь |
| `WrongAnswer_ReturnsFalse` | Неверный ответ отклоняется |
| `ValidateDrawing_ByTargetPerimeter_*` | Построение по периметру |
| `ValidateDrawing_ByTargetArea_*` | Построение по площади |
| `ValidateDrawing_ExactSides_AcceptsSwappedSides` | Перестановка сторон считается верной |
| `ValidateDrawing_ZeroSize_ReturnsFalse` | Нулевые размеры отклоняются |
| `RectangleModel_InvalidWidth_ThrowsException` | Конструктор бросает исключение |
| `TaskGenerator_GeneratesValidTask` | Генератор создаёт корректное задание |
| `GameEngine_CorrectAnswer_IncreasesScore` | Верный ответ > +10 очков |
| `GameEngine_WrongAnswer_DecreasesLives` | Неверный ответ > -1 жизнь |
| `GameEngine_GameOver_FiresWhenLivesReachZero` | Событие GameOver при 0 жизнях |

### Команды для демонстрации:
Запустить все тесты
dotnet test RectangleTrainer.sln
С подробным выводом по каждому тесту
dotnet test RectangleTrainer.sln --logger "console;verbosity=detailed"
Только тесты из одного класса
dotnet test RectangleTrainer.sln --filter "ClassName=RectangleTrainer.Tests.TaskValidatorTests"
С отчётом о покрытии кода
dotnet test RectangleTrainer.sln --collect:"XPlat Code Coverage"

---

## КРИТЕРИЙ 12 — Демонстрация через Jupyter Notebook

### Что сказать:
В папке `demo/` находится Jupyter Notebook `RectangleTrainer_Demo.ipynb`.
Он содержит ячейки с командами для пошаговой демонстрации без GUI:
сборка решения, запуск тестов, CLI-справка, CLI-демо.

### Как запустить Notebook:
Установить Jupyter (один раз)
pip install notebook
Запустить Jupyter из папки проекта
jupyter notebook demo/RectangleTrainer_Demo.ipynb

### Или через VS Code:
Установить расширение "Jupyter" в VS Code
Открыть файл demo/RectangleTrainer_Demo.ipynb
code demo/RectangleTrainer_Demo.ipynb

---

## КРИТЕРИЙ 13 — Завершённость проекта

### Что сказать:
Проект является целостным и завершённым:
- Все три компонента (Core, WPF, Console) собираются без ошибок
- Все 16 тестов проходят
- Настройки сохраняются и загружаются корректно
- CLI работает в обоих приложениях
- Документация написана (README.md, DEFENCE.md)

### Финальная проверка одной командой:
Полная сборка + все тесты за один запуск
dotnet build RectangleTrainer.sln && dotnet test RectangleTrainer.sln
Ожидаемый результат:
Build succeeded.
Test summary: total: 16, failed: 0, succeeded: 16

---

## КРИТЕРИЙ 14 — Репозиторий

### Что сказать:
Проект хранится в личном репозитории на GitHub с понятной структурой.
В корне есть `.gitignore` для .NET-проектов, `README.md` с описанием и
инструкцией по запуску, `DEFENCE.md` с документацией для защиты.

### Структура репозитория:
RectangleTrainer/              <- корень репозитория

+-- .gitignore                 <- исключает bin/, obj/, .vs/, TestResults/

+-- README.md                  <- краткое описание + быстрый старт

+-- DEFENCE.md                 <- этот файл

+-- RectangleTrainer.sln       <- файл решения Visual Studio

+-- demo/

¦   L-- RectangleTrainer_Demo.ipynb

+-- RectangleTrainer.Core/

+-- RectangleTrainer.Wpf/

+-- RectangleTrainer.Console/

L-- RectangleTrainer.Tests/

### Команды для демонстрации:
Инициализация Git (если ещё не сделано)
git init

git add .

git commit -m "Initial commit: RectangleTrainer complete"
Привязать GitHub-репозиторий и запушить
git remote add origin https://github.com/ВАШ_ЛОГИН/RectangleTrainer.git

git push -u origin main
Проверить статус
git status

git log --oneline

---

## БЫСТРАЯ ШПАРГАЛКА — последовательность команд на защите

```powershell
# 1. Перейти в папку проекта
cd C:\Users\atash\RectangleTrainer

# 2. Показать структуру
Get-ChildItem -Recurse -Filter "*.csproj" | Select-Object FullName

# 3. Сборка всего решения
dotnet build RectangleTrainer.sln

# 4. Запуск всех тестов
dotnet test RectangleTrainer.sln --logger "console;verbosity=detailed"

# 5. CLI-справка (WPF без GUI)
dotnet run --project RectangleTrainer.Wpf -- --help

# 6. CLI-демо WPF (3 задания, обучение)
dotnet run --project RectangleTrainer.Wpf -- --demo --mode Learning --count 3

# 7. Console-приложение (переиспользование Core)
dotnet run --project RectangleTrainer.Console -- --mode Learning --count 3

# 8. Посмотреть сохранённые настройки
Get-Content "$env:APPDATA\RectangleTrainer\settings.json"

# 9. Запустить GUI
dotnet run --project RectangleTrainer.Wpf
# Внутри: нажать F1 (справка), R (новая задача), Enter (проверить)
```
