# FlashCards

Тренажёр карточек для запоминания на C# / .NET 8.

## Структура проекта
FlashCards/

├── FlashCards.Core/          # Библиотека классов (логика)

│   ├── Enums/                # CardStatus, GameMode, AppTheme, AppLanguage

│   ├── Events/               # CardFlippedEventArgs, ProgressChangedEventArgs, SessionCompletedEventArgs

│   ├── Models/               # BaseCard, FlashCard, Deck, StudySession

│   ├── Services/             # SessionEngine, JsonDeckRepository, QuizGenerator, стратегии

│   ├── Settings/             # AppSettings (тема, язык, режим)

│   └── Data/                 # JSON-колоды (english.json, capitals.json, math.json)

├── FlashCards.Wpf/           # WPF-приложение

│   ├── MainWindow            # Главное окно (Classic / Quiz / Repeat)

│   ├── CardEditorWindow      # Редактор карточек

│   └── StatisticsWindow      # Статистика по колоде

├── FlashCards.Console/       # Консольное приложение с CLI

└── FlashCards.Tests/         # xUnit-тесты (23 теста)

## Возможности

- **Три режима обучения:**
  - Classic — переворот карточки, самооценка
  - Quiz — выбор из 4 вариантов ответа
  - Repeat — повтор карточек, отмеченных «Не знал»
- **Редактор карточек** — добавление, изменение, удаление карточек и категорий прямо из WPF
- **Статистика** — таблица с TimesShown, TimesKnown, процентом успеха и сброс статистики
- **Темы** — светлая и тёмная
- **Языки UI** — русский и английский
- **Горячие клавиши** — F1 (справка), Space (перевернуть), Enter (знал), R (заново)
- **Настройки** сохраняются между запусками (`%AppData%\FlashCards\settings.json`)

## Быстрый старт

### WPF
dotnet run --project FlashCards.Wpf

### Консоль
dotnet run --project FlashCards.Console -- --list

dotnet run --project FlashCards.Console -- --category english --mode Classic

dotnet run --project FlashCards.Console -- --category math --mode Quiz --count 5

dotnet run --project FlashCards.Console -- --help

### Тесты
dotnet test FlashCards.sln

## Параметры командной строки

| Параметр | Описание |
|---|---|
| `--category <имя>` | Категория карточек (english, capitals, math) |
| `--mode <режим>` | Classic / Quiz / Repeat |
| `--count <число>` | Ограничить количество карточек в сессии |
| `--list` | Показать доступные категории |
| `--help` | Справка |

## Горячие клавиши (WPF)

| Клавиша | Действие |
|---|---|
| F1 | Справка |
| Space | Перевернуть карточку (Classic) |
| Enter | Отметить «Знал» (Classic, после переворота) |
| R | Начать новую сессию |

## Добавление своих карточек

Создайте файл `Data/mycategory.json` рядом с exe или через «Редактор карточек» в WPF:

```json
[
  { "question": "Вопрос", "answer": "Ответ", "hint": "Подсказка" }
]
```

## Технологии

- C# 12 / .NET 8
- WPF (net8.0-windows)
- xUnit (23 теста)
- System.Text.Json
- Паттерны: Strategy, Repository, Events
