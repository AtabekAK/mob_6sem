# FlashCards — Защита проекта

## 1. Среда разработки: Visual Studio 2026 / VS Code
Проект оформлен как стандартный .sln-файл формата MSBuild — открывается двойным кликом в Visual Studio или через `code .` в VS Code с расширением C# Dev Kit. Все настройки проектов описаны в .csproj-файлах: целевой фреймворк, зависимости, тип выходного файла.

```powershell
Get-Item FlashCards.sln
dotnet build FlashCards.sln
```

## 2. Язык и платформа: C# 12, .NET 8
Все проекты собираются на .NET 8 (LTS) с C# 12. Core и Console используют net8.0, WPF — net8.0-windows. Применяются современные возможности языка: nullable reference types, implicit usings, pattern matching в switch, вычисляемые свойства, record-типы.

```powershell
dotnet --version
Select-String -Path "**/*.csproj" -Pattern "TargetFramework" -Recurse
```

## 3. Архитектура: бизнес-логика в библиотеке классов
Вся бизнес-логика находится в отдельном проекте FlashCards.Core — чистая библиотека классов (net8.0) без зависимостей от любого UI-фреймворка. Внутри библиотека разбита на папки по слоям: Enums/, Models/, Events/, Settings/, Services/, Data/. Отсутствие System.Windows в Core подтверждается поиском по исходникам.

```powershell
Select-String -Path "FlashCards.Core/**/*.cs" -Pattern "System.Windows" -Recurse
Get-ChildItem FlashCards.Core -Recurse -Filter "*.cs" | Select-Object Name
```

## 4. Переиспользование Core в разных типах приложений
На FlashCards.Core.dll ссылаются три разных проекта через `<ProjectReference>`: WPF-приложение, Console-приложение и тестовый проект xUnit. Один и тот же SessionEngine, JsonDeckRepository и QuizGenerator работают и в графическом интерфейсе, и в консоли — без единого изменения в коде Core.

```powershell
Select-String -Path "**/*.csproj" -Pattern "FlashCards.Core" -Recurse
dotnet run --project FlashCards.Console -- --category english --mode Classic --count 3
dotnet run --project FlashCards.Console -- --category math --mode Quiz --count 3
```

## 5. Объектная модель
**Наследование:** `FlashCard` наследует абстрактный `BaseCard`. Классы `CardFlippedEventArgs`, `ProgressChangedEventArgs`, `SessionCompletedEventArgs` наследуют `EventArgs`.

**Интерфейсы:** `IDeckRepository` — контракт репозитория карточек. `ISessionStrategy` — стратегия построения очереди карточек. Реализации: `JsonDeckRepository`, `ClassicStrategy`, `QuizStrategy`, `RepeatStrategy`.

**События:** `SessionEngine` публикует `CardFlipped`, `ProgressChanged`, `SessionCompleted`. WPF и Console подписываются на них независимо.

**Паттерн Strategy:** три стратегии `ISessionStrategy` инкапсулируют разное поведение построения очереди — Classic (перемешать все), Quiz (перемешать все), Repeat (только карточки со статусом NeedRepeat).

**Коллекции:** `List<FlashCard>` в Deck и Queue сессии, `List<QuizOption>` в QuizGenerator.

```powershell
Select-String -Path "**/*.cs" -Pattern "public event|: BaseCard|: EventArgs|IDeckRepository|ISessionStrategy|List<" -Recurse
```

## 6. Графический интерфейс: WPF
WPF-интерфейс содержит три окна. **MainWindow** — выбор категории и режима, отображение карточки, переворот, кнопки «Знал/Не знал», варианты ответа в Quiz-режиме, прогресс-бар, переключение темы и языка. **CardEditorWindow** — добавление, редактирование и удаление карточек, создание новых категорий. **StatisticsWindow** — таблица с TimesShown, TimesKnown, процентом успеха по каждой карточке, сброс статистики. Тема (светлая/тёмная) и язык (RU/EN) меняются мгновенно без перезапуска.

```powershell
dotnet run --project FlashCards.Wpf
```

## 7. Командная строка (CLI)
WPF-проект при флагах `--help` или `--list` выделяет консольное окно через `AllocConsole` (P/Invoke из kernel32.dll) и выводит информацию без открытия GUI. Console-проект изначально консольный и принимает те же параметры. Поддерживаются флаги: `--category`, `--mode`, `--count`, `--list`, `--help`. Параметры разбираются вручную в цикле for по массиву args без сторонних библиотек.

```powershell
dotnet run --project FlashCards.Wpf -- --help
dotnet run --project FlashCards.Wpf -- --list
dotnet run --project FlashCards.Console -- --help
dotnet run --project FlashCards.Console -- --list
dotnet run --project FlashCards.Console -- --category english --mode Classic --count 5
dotnet run --project FlashCards.Console -- --category math --mode Quiz --count 5
```

## 8. Настройки приложения
Класс `AppSettings` хранит четыре настройки: тему (Light/Dark), язык (Ru/En), режим по умолчанию (Classic/Quiz/Repeat) и последнюю выбранную категорию. Сохранение — `System.Text.Json` в файл `%AppData%\FlashCards\settings.json` с отступами. Загрузка происходит при старте, сохранение — при закрытии окна через событие `Closing`. Если файл отсутствует или повреждён — приложение молча стартует с настройками по умолчанию.

```powershell
dotnet run --project FlashCards.Wpf
Get-Content "$env:APPDATA\FlashCards\settings.json"
Remove-Item "$env:APPDATA\FlashCards\settings.json"
dotnet run --project FlashCards.Wpf
```

## 9. Режимы работы
Реализованы три режима обучения. **Classic** — карточка показывается вопросом вверх, игрок переворачивает (Space) и сам оценивает знание (Знал / Не знал). **Quiz** — выбор правильного ответа из четырёх вариантов, неправильные варианты подсвечиваются красным, правильный — зелёным, автопереход через 0.9 с. **Repeat** — в очередь попадают только карточки со статусом NeedRepeat; если таких нет, выводится сообщение.

```powershell
dotnet run --project FlashCards.Console -- --category english --mode Classic --count 3
dotnet run --project FlashCards.Console -- --category capitals --mode Quiz --count 5
dotnet run --project FlashCards.Console -- --category math --mode Repeat
```

## 10. Горячие клавиши и F1-справка
В `MainWindow.xaml.cs` подписка на событие `Window.KeyDown` обрабатывает четыре клавиши. **F1** открывает MessageBox со справкой по всем горячим клавишам и параметрам командной строки. **Space** переворачивает карточку в режиме Classic. **Enter** отмечает карточку как «Знал» после переворота. **R** запускает новую сессию с текущими настройками.

```powershell
dotnet run --project FlashCards.Wpf
# Нажать F1 — справка
# Нажать R — новая сессия
# Нажать Space — перевернуть карточку
# Нажать Enter — отметить "Знал"
```

## 11. Тестирование: xUnit, 23 теста
Тесты находятся в `FlashCards.Tests` и подключают только `FlashCards.Core` — без WPF и Console. Покрыты сценарии: описание карточки с подсказкой и без, MarkKnown и MarkNeedRepeat (статус и счётчики), Count и GetByStatus у Deck, Shuffle сохраняет все карточки, IsFinished у StudySession, StartSession для Classic и Repeat, AnswerCard (Known и NotKnown), события ProgressChanged и SessionCompleted, GenerateOptions (один правильный, нужное количество, уникальность), LoadDeck / SaveDeck / GetAvailableCategories в JsonDeckRepository.

```powershell
dotnet test FlashCards.sln
dotnet test FlashCards.sln --logger "console;verbosity=detailed"
```

## 12. Jupyter Notebook для демонстрации
В папке `demo/` находится `FlashCards_demo.ipynb`. Ноутбук содержит ячейки: проверка версии SDK, список категорий, структура JSON-колоды, архитектура Core-библиотеки, результаты тестов, симуляция сессии на Python. Позволяет показать всю работу приложения в браузере без открытия Visual Studio.

```powershell
pip install notebook
jupyter notebook demo/FlashCards_demo.ipynb
```

## 13. Завершённость проекта
Все четыре проекта (Core, Wpf, Console, Tests) собираются без ошибок и предупреждений. Все 23 теста проходят. CLI работает в обоих приложениях. Настройки корректно сохраняются и загружаются. WPF содержит три окна: главное, редактор карточек, статистика. Написаны README.md и DEFENCE.md. Проект полностью готов к демонстрации.

```powershell
dotnet build FlashCards.sln && dotnet test FlashCards.sln
```

## 14. Репозиторий на GitHub
Репозиторий `mob_6sem` на GitHub содержит папку проекта FlashCards с понятной структурой. Корень содержит README.md, DEFENCE.md, .gitignore и весь исходный код. `.gitignore` исключает `bin/`, `obj/`, `.vs/`, `TestResults/`.

```powershell
git status
git log --oneline
```

## Порядок команд на защите

```powershell
cd C:\Users\atash\MyProjects\FlashCards\FlashCards\FlashCards
dotnet build FlashCards.sln
dotnet test FlashCards.sln --logger "console;verbosity=detailed"
dotnet run --project FlashCards.Console -- --help
dotnet run --project FlashCards.Console -- --list
dotnet run --project FlashCards.Console -- --category english --mode Classic --count 5
dotnet run --project FlashCards.Console -- --category math --mode Quiz --count 5
Get-Content "$env:APPDATA\FlashCards\settings.json"
dotnet run --project FlashCards.Wpf
```
