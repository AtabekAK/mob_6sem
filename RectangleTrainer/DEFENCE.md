# RectangleTrainer — Защита проекта

---

## 1. Среда разработки: Visual Studio 2026 / VS Code

Проект оформлен как стандартный `.sln`-файл формата MSBuild — открывается двойным кликом в Visual Studio или через `code .` в VS Code с расширением C# Dev Kit. Разработка велась в Visual Studio 2022/2026. Все настройки проектов описаны в `.csproj`-файлах: целевой фреймворк, зависимости, тип выходного файла. Никаких дополнительных инструментов для открытия и сборки не требуется.

```powershell
Get-Item RectangleTrainer.sln
dotnet build RectangleTrainer.sln
```

---

## 2. Язык и платформа: C# 12, .NET 8

Все проекты собираются на .NET 8 (LTS) с C# 12. Core и Console используют `net8.0`, WPF — `net8.0-windows`. Применяются современные возможности языка: nullable reference types, implicit usings, pattern matching в `switch`, вычисляемые свойства. Версию SDK можно проверить командой ниже.

```powershell
dotnet --version
Select-String -Path "**/*.csproj" -Pattern "TargetFramework" -Recurse
```

---

## 3. Архитектура: бизнес-логика в библиотеке классов

Вся бизнес-логика находится в отдельном проекте `RectangleTrainer.Core` — чистая библиотека классов (`net8.0`) без зависимостей от любого UI-фреймворка. Внутри библиотека разбита на папки по слоям: `Enums/`, `Models/`, `Events/`, `Settings/`, `Services/`. Отсутствие `System.Windows` в Core подтверждается поиском по исходникам — результат пустой.

```powershell
Select-String -Path "RectangleTrainer.Core/**/*.cs" -Pattern "System.Windows" -Recurse
Get-ChildItem RectangleTrainer.Core -Recurse -Filter "*.cs" | Select-Object Name
```

---

## 4. Переиспользование Core в разных типах приложений

На `RectangleTrainer.Core.dll` ссылаются три разных проекта через `<ProjectReference>`: WPF-приложение, Console-приложение и тестовый проект xUnit. Один и тот же `GameEngine`, `TaskGenerator` и `TaskValidator` работают и в графическом интерфейсе, и в консоли — без единого изменения в коде Core.

```powershell
Select-String -Path "**/*.csproj" -Pattern "RectangleTrainer.Core" -Recurse
dotnet run --project RectangleTrainer.Console -- --mode Learning --count 3
dotnet run --project RectangleTrainer.Wpf -- --demo --mode Learning --count 3
```

---

## 5. Объектная модель

**Наследование:** `GameTask` наследует абстрактный `BaseTask`. Классы `ScoreChangedEventArgs`, `LivesChangedEventArgs`, `GameOverEventArgs`, `AnswerCheckedEventArgs` наследуют `EventArgs`.

**Интерфейс:** `ITaskValidator` с двумя методами — `ValidateAnswer` и `ValidateDrawing`. Класс `TaskValidator` реализует интерфейс. `GameEngine` принимает `ITaskValidator` через конструктор (Dependency Injection) — это позволяет подменять валидатор в тестах.

**События:** `GameEngine` публикует `ScoreChanged`, `LivesChanged`, `GameOver`, `AnswerChecked`. UI и Console подписываются на них и реагируют независимо от логики движка.

**Коллекции:** `List<Point>` и `List<Ellipse>` хранят вершины и визуальные ручки фигуры в WPF Canvas.

```powershell
Select-String -Path "**/*.cs" -Pattern "public event|: BaseTask|: EventArgs|ITaskValidator|List<" -Recurse
```

---

## 6. Графический интерфейс: WPF

WPF-интерфейс оформлен в стиле Duolingo: левая панель с RadioButton-переключателями режимов, игровая область с Canvas для рисования прямоугольника мышью, цветная панель обратной связи (зелёный — верно, красный — неверно), ProgressBar на 10 заданий и индикатор жизней в виде сердечек. Режим BySides показывает готовый прямоугольник — игрок вводит число. Режим ByPoints — игрок перетаскивает вершины мышью, приложение в реальном времени показывает текущий периметр или площадь. Тема меняется мгновенно без перезапуска.

```powershell
dotnet run --project RectangleTrainer.Wpf
```

---

## 7. Командная строка (CLI)

WPF-проект при флаге `--demo` или `--help` выделяет консольное окно через `AllocConsole` (P/Invoke из `kernel32.dll`) и запускает CLI-логику без открытия GUI. Console-проект изначально консольный и принимает те же параметры. Поддерживаются флаги: `--mode Learning|Quiz`, `--measure BySides|ByPoints`, `--count N`, `--help`. Параметры разбираются вручную в цикле `for` по массиву `args` без сторонних библиотек.

```powershell
dotnet run --project RectangleTrainer.Wpf -- --help
dotnet run --project RectangleTrainer.Wpf -- --demo --mode Learning --measure BySides --count 3
dotnet run --project RectangleTrainer.Console -- --help
dotnet run --project RectangleTrainer.Console -- --mode Quiz --measure BySides --count 5
```

---

## 8. Настройки приложения

Класс `AppSettings` хранит четыре настройки: тему, режим измерения, режим игры и режим жизней. Сохранение — `System.Text.Json` в файл `%AppData%\RectangleTrainer\settings.json` с отступами. Загрузка происходит при старте приложения, сохранение — при закрытии окна через событие `Closing`. Если файл отсутствует или повреждён — приложение молча стартует с настройками по умолчанию.

```powershell
dotnet run --project RectangleTrainer.Wpf
Get-Content "$env:APPDATA\RectangleTrainer\settings.json"
Remove-Item "$env:APPDATA\RectangleTrainer\settings.json"
dotnet run --project RectangleTrainer.Wpf
```

---

## 9. Режимы работы

Реализованы три независимых параметра, которые комбинируются между собой. `GameMode.Learning` — подсказки после каждого ответа, жизней нет. `GameMode.Quiz` — очки (+10 за верный ответ), жизни (по умолчанию 3), при 0 жизнях — Game Over и сброс сессии. `MeasureMode.BySides` — вычислить периметр или площадь готового прямоугольника. `MeasureMode.ByPoints` — самостоятельно построить прямоугольник с заданными параметрами. Режим жизней можно переключить на бесконечный.

```powershell
dotnet run --project RectangleTrainer.Console -- --mode Learning --measure BySides --count 3
dotnet run --project RectangleTrainer.Console -- --mode Quiz --measure ByPoints --count 5
```

---

## 10. Горячие клавиши и F1-справка

В `MainWindow.xaml.cs` подписка на событие `Window.KeyDown` обрабатывает три клавиши. `F1` открывает `MessageBox` со справкой по всем горячим клавишам и параметрам командной строки. `R` генерирует новое задание. `Enter` проверяет ответ или переходит к следующему заданию.

```powershell
dotnet run --project RectangleTrainer.Wpf
# Нажать F1 — справка
# Нажать R — новая задача
# Ввести ответ, нажать Enter — проверка
```

---

## 11. Тестирование: xUnit, 16 тестов

Тесты находятся в `RectangleTrainer.Tests` и подключают только `RectangleTrainer.Core` — без WPF и Console. Покрыты сценарии: верный и неверный ответ на периметр и площадь, построение прямоугольника по периметру, площади и сторонам (включая перестановку ширины и высоты), нулевые размеры, исключение в конструкторе `RectangleModel`, корректность генератора, поведение `GameEngine` — увеличение счёта, уменьшение жизней, срабатывание события `GameOver` с последующим сбросом сессии.

```powershell
dotnet test RectangleTrainer.sln
dotnet test RectangleTrainer.sln --logger "console;verbosity=detailed"
```

---

## 12. Jupyter Notebook для демонстрации

В папке `demo/` находится `RectangleTrainer_Demo.ipynb`. Ноутбук содержит ячейки: проверка версии SDK, сборка решения, запуск тестов с подробным выводом, CLI-справка WPF-проекта, CLI-демо с параметрами, справка и демо Console-проекта. Позволяет показать всю работу приложения в браузере без открытия Visual Studio.

```powershell
pip install notebook
jupyter notebook demo/RectangleTrainer_Demo.ipynb
```

---

## 13. Завершённость проекта

Все четыре проекта (Core, Wpf, Console, Tests) собираются без ошибок и предупреждений. Все 16 тестов проходят. CLI работает в обоих приложениях. Настройки корректно сохраняются и загружаются. Написаны `README.md` и `DEFENCE.md`. Проект полностью готов к демонстрации.

```powershell
dotnet build RectangleTrainer.sln && dotnet test RectangleTrainer.sln
```

---

## 14. Репозиторий на GitHub

Репозиторий `mob_6sem` на GitHub содержит две папки проектов. Корень содержит общий `README.md` со ссылками на оба проекта. Папка `RectangleTrainer/` содержит свой `README.md`, `DEFENCE.md`, `.gitignore` и весь исходный код. `.gitignore` исключает `bin/`, `obj/`, `.vs/`, `TestResults/`.

```powershell
git status
git log --oneline
```

---

## Порядок команд на защите

```powershell
cd C:\Users\atash\MyProjects\RectangleTrainer
dotnet build RectangleTrainer.sln
dotnet test RectangleTrainer.sln --logger "console;verbosity=detailed"
dotnet run --project RectangleTrainer.Wpf -- --help
dotnet run --project RectangleTrainer.Wpf -- --demo --mode Learning --count 3
dotnet run --project RectangleTrainer.Console -- --mode Learning --count 3
Get-Content "$env:APPDATA\RectangleTrainer\settings.json"
dotnet run --project RectangleTrainer.Wpf
```
