Учебное приложение для тренировки расчёта периметра и площади прямоугольника,
а также построения прямоугольника по заданным параметрам (периметр / площадь / стороны).
Реализовано как библиотека классов (Core) + графический интерфейс WPF + модульные тесты + CLI.

---

## 1. Технологии

| Компонент          | Технология                                  |
|--------------------|----------------------------------------------|
| Язык               | C# 12 (`net8.0`)                              |
| Графический UI     | WPF (`net8.0-windows`)                        |
| Бизнес-логика      | .NET class library (`RectangleTrainer.Core`)  |
| Тесты              | xUnit + Microsoft.NET.Test.Sdk + coverlet     |
| Хранение настроек  | System.Text.Json, файл в `%AppData%`          |
| Среда разработки   | Visual Studio 2022/2026 или Visual Studio Code |

---

## 2. Структура решения
RectangleTrainer/

├── RectangleTrainer.sln

├── README.md

├── .gitignore

├── RectangleTrainer.Core/        # библиотека классов — вся бизнес-логика

│   ├── Enums/

│   │   └── AllEnums.cs

│   ├── Models/

│   │   └── GameModels.cs

│   ├── Events/

│   │   └── GameEvents.cs

│   ├── Settings/

│   │   └── AppSettings.cs

│   ├── Services/

│   │   ├── TaskGenerator.cs

│   │   ├── TaskValidator.cs

│   │   └── GameEngine.cs

│   └── RectangleTrainer.Core.csproj

├── RectangleTrainer.Wpf/          # графический интерфейс + CLI

│   ├── App.xaml / App.xaml.cs

│   ├── MainWindow.xaml / MainWindow.xaml.cs

│   ├── AssemblyInfo.cs

│   └── RectangleTrainer.Wpf.csproj

└── RectangleTrainer.Tests/        # модульные тесты xUnit

├── TaskValidatorTests.cs

└── RectangleTrainer.Tests.csproj

Архитектура построена по принципу разделения слоёв:
RectangleTrainer.Wpf  ──┐

├──>  RectangleTrainer.Core  (модели, генератор, валидатор, движок, настройки)

RectangleTrainer.Tests ─┘

`RectangleTrainer.Core` не зависит ни от WPF, ни от консоли — это чистая библиотека классов
(`net8.0`, без `UseWPF`), поэтому её можно подключить к Console-приложению, WinForms, MAUI
или Avalonia без изменений.

---

## 3. RectangleTrainer.Core — подробное описание файлов

### 3.1 `Enums/AllEnums.cs`

Перечисления, используемые во всём проекте.

`````csharp
public enum GameMode { Learning = 0, Quiz = 1 }
public enum MeasureMode { ByPoints = 0, BySides = 1 }

public enum TaskType
{
    CalculatePerimeter,    // посчитать периметр готового прямоугольника
    CalculateArea,         // посчитать площадь готового прямоугольника
    DrawByTargetPerimeter, // построить прямоугольник с заданным периметром
    DrawByTargetArea,      // построить прямоугольник с заданной площадью
    DrawExactSides         // построить прямоугольник с заданными сторонами
}
`````

- **GameMode** — режим работы: `Learning` (обучение, подсказки, нет жизней) /
  `Quiz` (проверка знаний, есть жизни и очки).
- **MeasureMode** — режим ввода: `BySides` (показывается готовый прямоугольник,
  игрок вводит число) / `ByPoints` (игрок строит прямоугольник, перетаскивая точки на canvas).
- **TaskType** — тип конкретного задания, определяет текст вопроса и способ проверки ответа.

### 3.2 `Models/GameModels.cs`

Модели данных (доменные классы), демонстрируют **наследование** и **свойства**.

#### `BaseTask` (abstract)
Базовый класс любого задания.

| Свойство       | Тип    | Описание                              |
|----------------|--------|----------------------------------------|
| `Id`           | `Guid` | Уникальный идентификатор задания (генерируется автоматически) |
| `QuestionText` | `string` | Текст вопроса для игрока |
| `HintText`     | `string` | Текст подсказки / объяснения формулы |
| `TargetValue`  | `int`  | Целевое значение (периметр/площадь/код сторон) |
| `CorrectAnswer`| `int`  | Правильный ответ для проверки |

#### `GameTask : BaseTask`
Конкретное игровое задание.

| Свойство       | Тип            | Описание |
|----------------|-----------------|----------|
| `Type`         | `TaskType`      | Тип задания |
| `MeasureMode`  | `MeasureMode`   | Режим измерения, в котором создано задание |
| `GameMode`     | `GameMode`      | Режим игры (Learning/Quiz) |
| `Rectangle`    | `RectangleModel`| Исходный прямоугольник, на основе которого построено задание |

#### `GameSession`
Состояние текущей игровой сессии (счёт, жизни, прогресс).

| Свойство            | Тип    | По умолчанию | Описание |
|---------------------|--------|--------------|----------|
| `MeasureMode`        | `MeasureMode` | — | выбранный режим измерения |
| `GameMode`           | `GameMode`    | — | выбранный режим игры |
| `Score`              | `int`  | 0  | текущий счёт (за правильный ответ +10) |
| `Lives`              | `int`  | 3  | количество жизней |
| `InfinityLives`      | `bool` | false | режим бесконечных жизней |
| `TotalTasks`         | `int` (computed) | 10 | сколько заданий составляет одну "игру" |
| `CurrentTaskCount`   | `int`  | 0  | сколько заданий пройдено в текущей игре |

#### `RectangleModel`
Простая геометрическая модель прямоугольника.

`````csharp
public RectangleModel(int width, int height)
`````
Бросает `ArgumentOutOfRangeException`, если `width <= 0` или `height <= 0`.

| Свойство    | Тип   | Описание |
|-------------|-------|----------|
| `Width`     | `int` (readonly) | ширина |
| `Height`    | `int` (readonly) | высота |
| `Perimeter` | `int` (computed) | `2 * (Width + Height)` |
| `Area`      | `int` (computed) | `Width * Height` |

### 3.3 `Events/GameEvents.cs`

Классы аргументов событий (`EventArgs`) для `GameEngine`. Демонстрируют использование
**событий C#** для слабой связи между бизнес-логикой и UI.

| Класс                     | Поля                              | Когда вызывается |
|----------------------------|------------------------------------|-------------------|
| `ScoreChangedEventArgs`     | `NewScore`, `Delta`                | при увеличении счёта |
| `LivesChangedEventArgs`     | `Lives`, `InfinityLives`            | при потере жизни |
| `GameOverEventArgs`         | `FinalScore`                       | когда жизни закончились |
| `AnswerCheckedEventArgs`    | `IsCorrect`, `Task`                 | после каждой проверки ответа |

### 3.4 `Settings/AppSettings.cs`

Класс пользовательских настроек с сохранением в файл.

| Свойство         | Тип           | По умолчанию    | Описание |
|------------------|----------------|------------------|----------|
| `DarkTheme`      | `bool`         | `false`          | тёмная/светлая тема |
| `MeasureMode`    | `MeasureMode`  | `BySides`        | последний выбранный режим измерения |
| `GameMode`       | `GameMode`     | `Quiz`           | последний выбранный режим игры |
| `InfinityLives`  | `bool`         | `false`          | режим бесконечных жизней |

Методы:

- `static AppSettings Load()` — читает JSON из
  `%AppData%\RectangleTrainer\settings.json`. Если файла нет или он повреждён —
  возвращает настройки по умолчанию (ошибки проглатываются, приложение не падает).
- `void Save()` — создаёт папку `%AppData%\RectangleTrainer`, если её нет,
  и записывает текущие настройки в `settings.json` в читаемом (`WriteIndented`) виде.

### 3.5 `Services/TaskGenerator.cs`

Генератор случайных заданий.

`````csharp
public TaskGenerator(int? seed = null)
public GameTask GenerateTask(MeasureMode mode, GameMode gameMode = GameMode.Quiz)
`````

- Конструктор принимает необязательный `seed` — если передан, генератор работает
  детерминированно (используется в тестах для воспроизводимости).
- `GenerateTask`:
  - генерирует случайный прямоугольник: ширина `2..7`, высота `2..5`;
  - если `mode == BySides` — случайно создаёт задание `CalculatePerimeter` или `CalculateArea`
    с готовым прямоугольником и правильным ответом;
  - если `mode == ByPoints` — случайно создаёт одно из трёх заданий на построение:
    `DrawByTargetPerimeter`, `DrawByTargetArea` или `DrawExactSides`, заполняя
    `QuestionText`, `HintText`, `TargetValue`, `CorrectAnswer`.

### 3.6 `Services/TaskValidator.cs`

Интерфейс + реализация проверки ответов. Демонстрирует использование **интерфейсов**.

`````csharp
public interface ITaskValidator
{
    bool ValidateAnswer(GameTask task, int answer);
    bool ValidateDrawing(GameTask task, int width, int height);
}

public class TaskValidator : ITaskValidator { ... }
`````

- `ValidateAnswer(task, answer)` — для заданий типа "посчитай" сравнивает введённое
  число с `task.CorrectAnswer`. Бросает `ArgumentNullException`, если `task == null`.
- `ValidateDrawing(task, width, height)` — для заданий на построение:
  - если `width <= 0` или `height <= 0` — `false`;
  - `DrawByTargetPerimeter` → `2*(width+height) == CorrectAnswer`;
  - `DrawByTargetArea` → `width*height == CorrectAnswer`;
  - `DrawExactSides` → совпадение сторон с исходным прямоугольником
    (с учётом возможной перестановки ширины/высоты);
  - для остальных типов — `false`.

### 3.7 `Services/GameEngine.cs`

Игровой движок — связывает генератор, валидатор и сессию, инкапсулирует всю
игровую логику и оповещает подписчиков через события. UI-независимый класс,
может использоваться в любом типе приложения (Console/WPF/WinForms/MAUI/Avalonia).

`````csharp
public class GameEngine
{
    public GameSession Session { get; }
    public GameTask? CurrentTask { get; private set; }

    public event EventHandler<ScoreChangedEventArgs>?  ScoreChanged;
    public event EventHandler<LivesChangedEventArgs>?  LivesChanged;
    public event EventHandler<GameOverEventArgs>?      GameOver;
    public event EventHandler<AnswerCheckedEventArgs>? AnswerChecked;

    public GameEngine(int? seed = null, ITaskValidator? validator = null);

    public GameTask StartNewTask(MeasureMode measureMode, GameMode gameMode, bool infinityLives);
    public bool SubmitAnswer(int answer);
    public bool SubmitDrawing(int width, int height);
    public void ResetSession();
}
`````

Методы:

- **`StartNewTask`** — настраивает сессию (режимы, жизни) и генерирует новое
  задание через `TaskGenerator`, сохраняет его в `CurrentTask`.
- **`SubmitAnswer(int answer)`** — проверяет числовой ответ через
  `ITaskValidator.ValidateAnswer`, передаёт результат в `ProcessResult`.
- **`SubmitDrawing(int width, int height)`** — проверяет построенный прямоугольник
  через `ITaskValidator.ValidateDrawing`, передаёт результат в `ProcessResult`.
- **`ProcessResult(bool correct)`** (private) — общая логика для обоих случаев:
  - если ответ верный — `Score += 10`, `CurrentTaskCount++`, событие `ScoreChanged`;
  - если неверный и режим `Quiz` — `Lives--` (если не бесконечные), событие `LivesChanged`;
  - всегда — событие `AnswerChecked`;
  - если жизни закончились (`Lives == 0` и не бесконечные, режим `Quiz`) —
    событие `GameOver`, затем `ResetSession()`.
- **`ResetSession()`** — сбрасывает счёт, жизни (на 3) и счётчик заданий, очищает
  `CurrentTask`.

### 3.8 `RectangleTrainer.Core.csproj`

`````xml
<TargetFramework>net8.0</TargetFramework>
<Nullable>enable</Nullable>
<ImplicitUsings>enable</ImplicitUsings>
<RootNamespace>RectangleTrainer.Core</RootNamespace>
<AssemblyName>RectangleTrainer.Core</AssemblyName>
`````

Кроссплатформенная библиотека классов без зависимостей от UI-фреймворков.

---

## 4. RectangleTrainer.Wpf — подробное описание файлов

### 4.1 `App.xaml`

Точка входа WPF-приложения. `StartupUri="MainWindow.xaml"` — при обычном запуске
сразу открывается главное окно.

### 4.2 `App.xaml.cs`

Класс `App : Application`. Реализует **запуск через командную строку** —
если приложению передан один из аргументов `--demo`/`-d`/`--help`/`-h`/`/?`,
графический интерфейс не открывается, вместо этого выделяется консоль
(`AllocConsole`, P/Invoke из `Kernel32.dll`) и выполняется CLI-логика.

Методы:

- `OnStartup(StartupEventArgs e)` — точка перехвата аргументов командной строки.
- `IsCliArg(string arg)` — проверяет, является ли первый аргумент CLI-командой.
- `RunCli(string[] args)` — разбирает параметры:
  - `--measure <ByPoints|BySides>` — режим измерения;
  - `--mode <Learning|Quiz>` — режим игры;
  - `--count <N>` — количество заданий (по умолчанию 5);
  затем создаёт `GameEngine`, генерирует `count` заданий и печатает в консоль
  вопрос, правильный ответ и подсказку по каждому.
- `PrintHelp()` — печатает справку по всем доступным параметрам командной строки
  и горячим клавишам.

### 4.3 `MainWindow.xaml`

XAML-разметка главного окна (Duolingo-стиль). Основные блоки:

- **Левая панель настроек** (`SideBarBg`):
  - `RbThemeLight` / `RbThemeDark` — переключатель темы;
  - `RbModeCalc` / `RbModeDraw` — переключатель режима измерения (по сторонам / по точкам);
  - `RbModeQuiz` / `RbModeLearning` — переключатель режима игры (проверка / обучение);
  - `RbLives3` / `RbLivesInf` — переключатель жизней (3 / бесконечно);
  - кнопка **"НОВАЯ ИГРА"**.
- **Правая игровая область**:
  - `ProgressBar`, `TxtLives` — прогресс и количество жизней;
  - `TxtQuestionPart1/2`, `TxtScore` — текст задания и целевое значение;
  - `GraphCanvas` — холст с сеткой 25×25, на котором рисуется прямоугольник
    и точки-вершины, которые можно перетаскивать;
  - `DotsControlsPanel` (+ТОЧКА / -ТОЧКА) — управление количеством вершин
    в режиме "по точкам";
  - `MathInputPanel` (`TxtMathAnswer`) — поле ввода числового ответа в режиме
    "по сторонам";
  - `FeedbackBg`/`TxtFeedback` + кнопка `BtnCheckGraphic` ("ПРОВЕРИТЬ"/"ДАЛЕЕ"/"ПОНЯТНО").

Кастомные стили: `DuolingoButtonStyle`, `DuolingoGreenButtonStyle`,
`DuolingoRadioStyle`, `DuolingoProgressStyle`.

### 4.4 `MainWindow.xaml.cs`

Код-behind главного окна. Использует классы из `RectangleTrainer.Core`
(`TaskGenerator`, `ITaskValidator`/`TaskValidator`, `AppSettings`, модели и enum'ы).

**Поля:**

| Поле              | Тип                 | Назначение |
|-------------------|----------------------|------------|
| `_generator`      | `TaskGenerator`      | генерация заданий |
| `_validator`      | `ITaskValidator`     | проверка ответов (интерфейс из Core) |
| `_appSettings`    | `AppSettings`        | загруженные/сохраняемые настройки |
| `_currentTask`    | `GameTask?`          | текущее задание |
| `_session`        | `GameSession`        | текущая сессия (счёт, жизни) |
| `_polygon`        | `Polygon`            | визуальная фигура на canvas |
| `_points`         | `List<Point>`        | координаты вершин фигуры |
| `_knobs`          | `List<Ellipse>`      | визуальные "ручки" вершин |
| `_draggedNode`    | `int`                | индекс перетаскиваемой вершины (-1 если нет) |
| `_feedbackState`  | `enum FeedbackState` | состояние фидбека: Idle/Correct/Wrong |
| `_isInitialized`  | `bool`               | защита от обращения к UI до `InitializeComponent` |

**Методы:**

| Метод | Назначение |
|-------|------------|
| `MainWindow()` | конструктор: инициализация canvas, загрузка настроек, применение темы |
| `LoadSettingsToUi()` | применяет `_appSettings` к радио-кнопкам при запуске |
| `MainWindow_Closing(...)` | при закрытии окна сохраняет текущие настройки в `_appSettings.Save()` |
| `InitializeCanvas()` | добавляет полигон на canvas, подписывается на `MouseLeftButtonUp` |
| `ApplyTheme()` | применяет светлую/тёмную тему ко всем ключевым элементам |
| `ThemeChanged(...)` | обработчик переключения темы |
| `SettingsChanged(...)` | обработчик изменения остальных настроек (сбрасывает текущую игру) |
| `BtnStart_Click(...)` | запускает новое задание: читает выбранные режимы, вызывает `_generator.GenerateTask`, настраивает видимость панелей |
| `UpdateQuestionHeader()` | обновляет текст вопроса в зависимости от `TaskType` |
| `DrawTaskRectangle(rect)` | рисует на canvas готовый прямоугольник (режим "по сторонам") с подписями сторон |
| `BtnVerify_Click(...)` | обрабатывает нажатие "ПРОВЕРИТЬ"/"ДАЛЕЕ"/"ПОНЯТНО": вызывает `CheckAnswer()`, обновляет счёт/жизни, проверяет game over |
| `CheckAnswer()` | возвращает `bool`: для режима "по сторонам" — `_validator.ValidateAnswer(...)`, для режима "по точкам" — проверка `IsRectangle()` + `_validator.ValidateDrawing(...)` |
| `ResetShape(count)` | создаёт `count` вершин многоугольника по кругу и "ручки" для них |
| `BtnAddDot_Click` / `BtnRemoveDot_Click` | изменяют количество вершин (от 3 до 8) |
| `GraphCanvas_MouseMove(...)` | перетаскивание вершины мышью |
| `AlignToGrid()` | привязка координат вершин к сетке 25×25 |
| `DrawUpdate()` | пересчитывает полигон и позиции "ручек" |
| `GetSortedPoints()` | сортирует 4 точки по углам прямоугольника (для вычисления сторон) |
| `IsRectangle()` | проверяет, образуют ли точки прямоугольник (углы 90°) |
| `VerifyDrawing()` | живая подсказка во время перетаскивания (использует `_validator.ValidateDrawing`) |
| `SetFeedback(isCorrect, text)` | обновляет панель обратной связи (цвет/текст) |
| `UpdateStatsUI()` | обновляет прогресс-бар и индикатор жизней |
| `Window_KeyDown(...)` | горячие клавиши: `Enter` — проверить, `R` — новая игра, `F1` — справка |

### 4.5 `AssemblyInfo.cs`

Стандартные WPF-атрибуты (`ThemeInfo`) для размещения тем/ресурсов сборки —
генерируется шаблоном проекта, не требует ручного изменения.

### 4.6 `RectangleTrainer.Wpf.csproj`

`````xml
<OutputType>Exe</OutputType>
<TargetFramework>net8.0-windows</TargetFramework>
<Nullable>enable</Nullable>
<UseWPF>true</UseWPF>
<ProjectReference Include="..\RectangleTrainer.Core\RectangleTrainer.Core.csproj" />
`````

---

## 5. RectangleTrainer.Tests — подробное описание

### 5.1 `TaskValidatorTests.cs`

xUnit-тесты для `TaskValidator`, `TaskGenerator`, `RectangleModel` и `GameEngine`.

| Тест | Что проверяет |
|------|----------------|
| `Perimeter_CorrectAnswer_ReturnsTrue` (3 варианта) | `ValidateAnswer` верно сравнивает периметр |
| `Area_CorrectAnswer_ReturnsTrue` (3 варианта) | `ValidateAnswer` верно сравнивает площадь |
| `WrongAnswer_ReturnsFalse` | неверный ответ отклоняется |
| `ValidateDrawing_ByTargetPerimeter_CorrectDimensions_ReturnsTrue` | проверка построения по периметру |
| `ValidateDrawing_ByTargetArea_CorrectDimensions_ReturnsTrue` | проверка построения по площади |
| `ValidateDrawing_ExactSides_AcceptsSwappedSides` | проверка построения по сторонам (с перестановкой) |
| `ValidateDrawing_ZeroSize_ReturnsFalse` | нулевые размеры отклоняются |
| `RectangleModel_InvalidWidth_ThrowsException` | конструктор `RectangleModel` бросает исключение при `width <= 0` |
| `TaskGenerator_GeneratesValidTask` | генератор создаёт корректное задание |
| `GameEngine_CorrectAnswer_IncreasesScore` | правильный ответ через `GameEngine` увеличивает `Score` на 10 |
| `GameEngine_WrongAnswer_DecreasesLives` | неправильный ответ уменьшает `Lives` |
| `GameEngine_GameOver_FiresWhenLivesReachZero` | событие `GameOver` срабатывает при потере всех жизней, сессия сбрасывается |

### 5.2 `RectangleTrainer.Tests.csproj`

`````xml
<TargetFramework>net8.0</TargetFramework>
<IsPackable>false</IsPackable>
<IsTestProject>true</IsTestProject>
<PackageReference Include="coverlet.collector" Version="6.0.0" />
<PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.8.0" />
<PackageReference Include="xunit" Version="2.5.3" />
<PackageReference Include="xunit.runner.visualstudio" Version="2.5.3" />
<ProjectReference Include="..\RectangleTrainer.Core\RectangleTrainer.Core.csproj" />
`````

---

## 6. Установка и проверка проекта

### 6.1 Требования

- **.NET 8 SDK** (или новее). Скачать: https://dotnet.microsoft.com/download
- **Windows** — для запуска WPF-приложения (Core и Tests кроссплатформенны).
- Visual Studio 2022/2026 (с компонентом ".NET desktop development")
  или Visual Studio Code + расширение C# Dev Kit.

Проверить, что .NET SDK установлен:

`````powershell
dotnet --version
````//должна вывестись версия 8.x или выше

### 6.2 Восстановление и сборка

```powershell
cd RectangleTrainer
dotnet restore
dotnet build
```

Ожидаемый результат — все три проекта (`Core`, `Tests`, `Wpf`) собираются без ошибок.

### 6.3 Запуск тестов

```powershell
dotnet test
```

Ожидаемый результат: **12+ тестов пройдено**, 0 ошибок.

Запуск тестов с подробным выводом по каждому тесту:

```powershell
dotnet test --logger "console;verbosity=detailed"
```

### 6.4 Запуск графического интерфейса

```powershell
dotnet run --project RectangleTrainer.Wpf
```

или соберите Release-версию и запустите `.exe`:

```powershell
dotnet build -c Release
.\RectangleTrainer.Wpf\bin\Release\net8.0-windows\RectangleTrainer.Wpf.exe
```

### 6.5 Запуск через командную строку (CLI)

```powershell
# Справка по всем параметрам
dotnet run --project RectangleTrainer.Wpf -- --help

# Демо-режим: 5 заданий по умолчанию (BySides, Quiz)
dotnet run --project RectangleTrainer.Wpf -- --demo

# Демо-режим с параметрами
dotnet run --project RectangleTrainer.Wpf -- --demo --measure ByPoints --mode Learning --count 3
```

---

## 7. Горячие клавиши (графический интерфейс)

| Клавиша | Действие |
|---------|----------|
| `F1`    | Справка по управлению и параметрам командной строки |
| `R`     | Начать новую игру / задание |
| `Enter` | Проверить ответ / перейти к следующему заданию |

---

## 8. Пользовательские настройки

Настройки автоматически загружаются при запуске и сохраняются при закрытии окна
в файл:

````
%AppData%\RectangleTrainer\settings.json
`````

Сохраняемые параметры:

- тема оформления (светлая/тёмная);
- режим измерения (по сторонам / по точкам);
- режим игры (обучение / проверка знаний);
- режим жизней (3 жизни / бесконечно).

---

## 9. Режимы работы

| Параметр              | Значения                  | Описание |
|------------------------|----------------------------|----------|
| Режим измерения (`MeasureMode`) | По сторонам (`BySides`) / По точкам (`ByPoints`) | "По сторонам" — игрок видит готовый прямоугольник и вводит число; "По точкам" — игрок строит прямоугольник перетаскиванием вершин |
| Режим игры (`GameMode`) | Обучение (`Learning`) / Проверка знаний (`Quiz`) | "Обучение" — без жизней, всегда показывается подсказка; "Проверка знаний" — есть очки и жизни |
| Жизни | 3 / Бесконечно (`InfinityLives`) | при `Quiz` неверный ответ уменьшает жизни; при 0 жизней — игра окончена, счёт сбрасывается |

---

## 10. Возможные направления развития

- Интеграция `GameEngine` непосредственно в `MainWindow` (сейчас используется
  только `ITaskValidator`/`TaskValidator`, а подсчёт очков/жизней — напрямую в UI)
  с подпиской на события `ScoreChanged`, `LivesChanged`, `GameOver`.
- Добавление Console-приложения, использующего `RectangleTrainer.Core` напрямую
  (без WPF) — демонстрация переиспользуемости библиотеки.
- .NET Interactive (Jupyter) ноутбук с примерами вызова `TaskGenerator`,
  `TaskValidator`, `GameEngine` из Core.
- Локализация интерфейса (en/ru).