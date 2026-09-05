DEFENCE.md — Текст защиты проекта RectangleTrainer (Тема №16)

Порядок запуска перед показом

cd RectangleTrainer
dotnet build RectangleTrainer.sln
dotnet test RectangleTrainer.sln --logger "console;verbosity=detailed"
dotnet run --project RectangleTrainer.Wpf

Критерий 1. Среда разработки, язык и платформа

Как реализовано:

Проект написан на C# 12 и целевой платформе .NET 8 (LTS). Решение оформлено в
виде стандартного MSBuild .sln-файла и открывается как в Visual
Studio 2026/2022, так и в VS Code с C# Dev Kit. В коде используются современные
средства языка: вычисляемые свойства (=>), сопоставление с образцом (switch
pattern matching), init-only свойства и nullable reference types.

Где находится в коде (что открыть):

  - Файлы: RectangleTrainer.Core.csproj, RectangleTrainer.Wpf.csproj,
    RectangleTrainer.Console.csproj, RectangleTrainer.Tests.csproj.
  - Строки: <TargetFramework>net8.0</TargetFramework> и
    <TargetFramework>net8.0-windows</TargetFramework>,
    <Nullable>enable</Nullable>.

Что сказать преподавателю:

«Проект разработан на актуальной версии .NET 8 и C# 12. Решение полностью
кроссплатформенное на уровне ядра, собирается стандартным MSBuild без сторонних
зависимостей. Версию можно мгновенно проверить через dotnet --version.»

Критерий 2. Архитектура: разделение слоёв и библиотека классов

Как реализовано:

Вся бизнес-логика полностью изолирована от пользовательского интерфейса и
вынесена в отдельную библиотеку классов RectangleTrainer.Core. В ней нет ни
одной ссылки на System.Windows или UI-компоненты. Внутри библиотека логически
разделена на папки по слоям: перечисления, модели данных, события, настройки и
сервисы (генератор, валидатор, движок).

Где находится в коде (что открыть):

  - Папка: RectangleTrainer.Core/
      - Enums/AllEnums.cs — типы заданий и режимы работы.
      - Models/GameModels.cs — модели прямоугольника, сессии и задач.
      - Events/GameEvents.cs — классы аргументов событий.
      - Services/ — TaskGenerator.cs, TaskValidator.cs, GameEngine.cs.
      - Settings/AppSettings.cs — логика сериализации настроек.

Что сказать преподавателю:

«Бизнес-логика строго отделена от интерфейса и живёт в библиотеке
RectangleTrainer.Core. Здесь нет UI-зависимостей, код разбит по слоям Services,
Models, Events и Settings, что обеспечивает чистую архитектуру.»

Критерий 3. Переиспользование Core в разных типах приложений

Как реализовано:

Библиотека классов RectangleTrainer.Core является единым источником логики для
трёх независимых проектов. Один и тот же GameEngine генерирует задачи, проверяет
ответы и считает очки как в оконном приложении WPF, так и в терминальной
консоли, а также покрывается xUnit-тестами.

Где находится в коде (что открыть):

  - RectangleTrainer.Wpf/RectangleTrainer.Wpf.csproj \rightarrow
    <ProjectReference Include="..\RectangleTrainer.Core\..." />
  - RectangleTrainer.Console/RectangleTrainer.Console.csproj \rightarrow
    <ProjectReference Include="..\RectangleTrainer.Core\..." />
  - RectangleTrainer.Tests/RectangleTrainer.Tests.csproj \rightarrow
    <ProjectReference Include="..\RectangleTrainer.Core\..." />

Что сказать преподавателю:

«Ядро RectangleTrainer.Core переиспользуется трижды: его подключают WPF-клиент,
консольная версия и модульные тесты. Мы можем легко подключить это же ядро к
MAUI или Avalonia без изменения бизнес-логики.»

Критерий 4. Объектная модель C# (ООП, наследование, интерфейсы, события)

Как реализовано:

В проекте применены все ключевые средства ООП:

1.  Наследование: Базовый класс задачи BaseTask наследуется классом GameTask.
    Аргументы событий наследуют EventArgs.
2.  Интерфейсы и DI: Создан контракт ITaskValidator, реализованный в классе
    TaskValidator. Движок GameEngine принимает интерфейс через конструктор
    (внедрение зависимостей).
3.  События (event): Движок GameEngine публикует события ScoreChanged,
    LivesChanged, GameOver, AnswerChecked, на которые подписываются UI и
    консоль.
4.  Инкапсуляция: Класс RectangleModel валидирует размеры в конструкторе
    (выбрасывает ArgumentOutOfRangeException при \le 0) и сам считает свойства
    Perimeter и Area.
5.  Коллекции: List<Point> и List<Ellipse> управляют вершинами фигуры на Canvas.

Где находится в коде (что открыть):

  - RectangleTrainer.Core/Models/GameModels.cs \rightarrow классы BaseTask,
    GameTask : BaseTask, RectangleModel.
  - RectangleTrainer.Core/Services/TaskValidator.cs \rightarrow интерфейс
    ITaskValidator и класс TaskValidator.
  - RectangleTrainer.Core/Services/GameEngine.cs \rightarrow конструктор
    GameEngine(..., ITaskValidator? validator) и объявления public event
    EventHandler<...>.
  - RectangleTrainer.Core/Events/GameEvents.cs \rightarrow ScoreChangedEventArgs
    : EventArgs и др.

Что сказать преподавателю:

«Объектная модель построена на наследовании классов задач от BaseTask,
интерфейсе ITaskValidator, слабой связности через C#-события GameEngine и
валидации данных внутри модели RectangleModel.»

Критерий 5. Режимы работы (Требования Темы №16)

Как реализовано:

Реализованы обе обязательные оси режимов, которые можно свободно комбинировать:

1.  Два режима обучения:
      - Learning (Обучение): подсказка с формулой видна сразу, жизни бесконечны,
        кнопка работает в режиме «ДАЛЕЕ».
      - Quiz (Проверка знаний): даются 3 жизни, начисляются очки (+10 за верный
        ответ), при 0 жизней — Game Over.
2.  Два режима измерения:
      - BySides (По сторонам): на экране показывается готовый прямоугольник с
        размерами сторон, игрок вводит числовой ответ.
      - ByPoints (По точкам): интерактивное построение фигуры на Canvas путём
        перетаскивания вершин, с живой проверкой прямого угла 90° и вычислением
        размеров.

Где находится в коде (что открыть):

  - RectangleTrainer.Core/Enums/AllEnums.cs \rightarrow перечисления GameMode {
    Learning, Quiz }, MeasureMode { ByPoints, BySides }.
  - RectangleTrainer.Wpf/MainWindow.xaml.cs \rightarrow методы BtnStart_Click
    (настройка режима), BtnVerify_Click (проверка в зависимости от режима),
    IsRectangle и VerifyDrawing (геометрическая валидация чертежа).

Что сказать преподавателю:

«В точном соответствии с темой №16 реализованы два режима работы — Обучение с
подсказками и Проверка знаний с жизнями, а также два режима измерения — ввод
числа по готовым сторонам и интерактивное построение фигуры за точки на холсте.»

Критерий 6. Графический интерфейс (WPF)

Как реализовано:

Интерфейс спроектирован в современном стиле Duolingo. Игровая область содержит
холст Canvas с координатной сеткой 25×25 пикселей, многоугольник с
вершинами-манипуляторами, цветные карточки обратной связи (зелёная при успехе,
красная при ошибке), шкалу прогресса на 10 заданий и индикатор жизней в виде
сердечек ♥. Темы оформления (светлая/тёмная) переключаются мгновенно.

Где находится в коде (что открыть):

  - RectangleTrainer.Wpf/MainWindow.xaml \rightarrow разметка интерфейса, стили
    кнопок, радиокнопок и Canvas.
  - RectangleTrainer.Wpf/MainWindow.xaml.cs \rightarrow методы
    GraphCanvas_MouseMove (перетаскивание вершин), AlignToGrid (привязка к
    сетке 25px), ApplyTheme (смена цветовой палитры).

Что сказать преподавателю:

«WPF-интерфейс интерактивен: вершины на Canvas перетаскиваются мышкой с
магнитной привязкой к сетке 25x25, геометрия фигуры пересчитывается на лету, а
интерфейс поддерживает плавную смену темы оформления.»

Критерий 7. Командная строка (CLI)

Как реализовано:

Приложение полностью поддерживает запуск и выполнение операций через командную
строку:

1.  В WPF-проекте при передаче флагов --demo или --help через WinAPI
    AllocConsole открывается консоль без запуска GUI.
2.  В отдельном проекте RectangleTrainer.Console реализована консольная игра с
    отрисовкой прямоугольников псевдографикой.
3.  Поддерживаются параметры: --mode Learning|Quiz, --measure BySides|ByPoints,
    --count N, --help.

Где находится в коде (что открыть):

  - RectangleTrainer.Wpf/App.xaml.cs \rightarrow метод OnStartup, вызов
    AllocConsole(), метод RunCli(string[] args).
  - RectangleTrainer.Console/Program.cs \rightarrow цикл парсинга аргументов
    switch (args[i]), генерация ASCII-прямоугольников в консоли.

Что сказать преподавателю:

«Поддержан полноценный CLI: WPF умеет выделять консоль через AllocConsole при
передаче аргументов, а проект RectangleTrainer.Console реализует текстовый режим
с псевдографикой.»

Критерий 8. Пользовательские настройки (Persistence / JSON)

Как реализовано:

Состояние приложения сохраняется между запусками в файл
%AppData%\RectangleTrainer\settings.json с помощью библиотеки System.Text.Json.
Сохраняются 4 параметра: тема оформления, режим измерения, режим игры и
настройка жизней. Если файла нет или он повреждён, приложение автоматически
применяет безопасные значения по умолчанию.

Где находится в коде (что открыть):

  - RectangleTrainer.Core/Settings/AppSettings.cs \rightarrow свойства
    DarkTheme, MeasureMode, GameMode, InfinityLives, статический метод Load() и
    метод Save().
  - RectangleTrainer.Wpf/MainWindow.xaml.cs \rightarrow загрузка
    AppSettings.Load() в конструкторе и сохранение в обработчике
    MainWindow_Closing.

Что сказать преподавателю:

«Настройки сохраняются в JSON-файл в системной папке AppData. Загрузка
происходит при старте приложения, а сохранение — при закрытии окна через событие
Closing.»

Критерий 9. Горячие клавиши и F1-справка

Как реализовано:

В графическом интерфейсе реализована обработка клавиатурных событий
Window.KeyDown:

  - F1 — открывает всплывающее модальное окно с полной справкой по управлению и
    аргументам командной строки.
  - R — мгновенно начинает новую задачу / перезапускает игру.
  - Enter — проверяет введённый ответ или переходит к следующему вопросу.

Где находится в коде (что открыть):

  - RectangleTrainer.Wpf/MainWindow.xaml.cs \rightarrow метод
    Window_KeyDown(object sender, KeyEventArgs e).

Что сказать преподавателю:

«Для удобства реализованы горячие клавиши: F1 вызывает справку по управлению и
CLI-флагам, Enter подтверждает ввод и переходит дальше, R перезапускает задачу.»

Критерий 10. Модульное тестирование (xUnit, 16 тестов)

Как реализовано:

Тестовый проект RectangleTrainer.Tests содержит 16 модульных тестов, проверяющих
исключительно библиотеку RectangleTrainer.Core. Покрыты ключевые тест-кейсы:

  - Параметризованные тесты расчёта периметра и площади ([Theory],
    [InlineData]);
  - Отклонение неверных числовых ответов;
  - Построение по периметру, площади и сторонам (включая проверку перестановки
    сторон W \times H и H \times W);
  - Защита от нулевых и отрицательных размеров (ArgumentOutOfRangeException);
  - Начисление очков, списание жизней и наступление события GameOver в движке
    GameEngine.

Где находится в коде (что открыть):

  - RectangleTrainer.Tests/TaskValidatorTests.cs \rightarrow класс
    TaskValidatorTests.

Что сказать преподавателю:

«Бизнес-логика покрыта 16 модульными тестами на xUnit. Протестированы
математические формулы, валидация чертежей, инварианты моделей и жизненный цикл
сессии в GameEngine. Все тесты проходят за 0.5 секунды.»

Критерий 11. Демонстрация (Jupyter Notebook)

Как реализовано:

В папке demo/ подготовлен файл RectangleTrainer_Demo.ipynb, который позволяет
продемонстрировать всю работу решения прямо в браузере: проверку версии .NET
SDK, чистую сборку решения, прогон 16 тестов, вызов CLI-ядра и проверку
сохранённого JSON-файла настроек.

Где находится в коде (что открыть):

  - Файл: demo/RectangleTrainer_Demo.ipynb.
  - Команда запуска: python -m notebook demo/RectangleTrainer_Demo.ipynb.

Что сказать преподавателю:

«Для наглядной демонстрации подготовлен интерактивный Jupyter Notebook,
позволяющий пошагово выполнить сборку, тесты и CLI-сценарии ядра прямо в
браузере.»
