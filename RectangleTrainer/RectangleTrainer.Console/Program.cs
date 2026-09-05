using RectangleTrainer.Core.Enums;
using RectangleTrainer.Core.Services;

Console.OutputEncoding = System.Text.Encoding.UTF8;

static void PrintHelp()
{
    Console.WriteLine();
    Console.WriteLine("RectangleTrainer Console — Тренажёр по геометрии");
    Console.WriteLine("==================================================");
    Console.WriteLine("Использование:");
    Console.WriteLine("  dotnet run                          пользовательский режим");
    Console.WriteLine("  dotnet run -- --mode Learning       режим обучения (с подсказками)");
    Console.WriteLine("  dotnet run -- --mode Quiz           режим проверки знаний (с жизнями)");
    Console.WriteLine("  dotnet run -- --measure BySides     режим по сторонам (по умолчанию)");
    Console.WriteLine("  dotnet run -- --measure ByPoints    режим по точкам (построение)");
    Console.WriteLine("  dotnet run -- --count N             количество заданий (по умолчанию 5)");
    Console.WriteLine("  dotnet run -- --help                справка");
    Console.WriteLine();
}

if (args.Contains("--help") || args.Contains("-h") || args.Contains("/?"))
{
    PrintHelp();
    return;
}

MeasureMode measure = MeasureMode.BySides;
GameMode    mode    = GameMode.Quiz;
int         count   = 5;

for (int i = 0; i < args.Length; i++)
{
    switch (args[i].ToLower())
    {
        case "--measure" when i + 1 < args.Length:
            Enum.TryParse(args[++i], ignoreCase: true, out measure);
            break;
        case "--mode" when i + 1 < args.Length:
            Enum.TryParse(args[++i], ignoreCase: true, out mode);
            break;
        case "--count" when i + 1 < args.Length:
            int.TryParse(args[++i], out count);
            break;
    }
}

Console.WriteLine("======================================");
Console.WriteLine("      RectangleTrainer  Console       ");
Console.WriteLine("======================================");
Console.WriteLine($"Режим: {(mode == GameMode.Quiz ? "Проверка знаний" : "Обучение")} | " +
                  $"Тип: {(measure == MeasureMode.BySides ? "По сторонам" : "По точкам (сборка)")} | " +
                  $"Заданий: {count}");
Console.WriteLine("(Введите --help для справки)\n");

bool infinityLives = mode == GameMode.Learning;
var engine = new GameEngine();

engine.ScoreChanged += (_, e) =>
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine($"  ★ Счёт: {e.NewScore} (+{e.Delta})");
    Console.ResetColor();
};
engine.LivesChanged += (_, e) =>
{
    string hearts = e.InfinityLives ? "♥ ∞" : string.Concat(Enumerable.Repeat("♥ ", e.Lives));
    Console.WriteLine($"  Жизни: {hearts}");
};
engine.GameOver += (_, e) =>
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"\n  ✖ Игра окончена! Итоговый счёт: {e.FinalScore}");
    Console.ResetColor();
};
engine.AnswerChecked += (_, e) =>
{
    if (e.IsCorrect)
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("  ✔ Верно!");
    }
    else
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"  ✖ Неверно. Правильный ответ: {e.Task.CorrectAnswer}");
    }
    Console.ResetColor();
};

for (int i = 1; i <= count; i++)
{
    var task = engine.StartNewTask(measure, mode, infinityLives);

    Console.WriteLine($"--- Задание {i}/{count} -----------------------");
    Console.WriteLine($"  {task.QuestionText}");

    if (measure == MeasureMode.BySides)
    {
        int w = task.Rectangle.Width;
        int h = task.Rectangle.Height;
        Console.WriteLine();
        Console.WriteLine("  " + new string('-', w * 2 + 1));
        for (int r = 0; r < h; r++)
            Console.WriteLine("  |" + new string(' ', w * 2 - 1) + "|");
        Console.WriteLine("  " + new string('-', w * 2 + 1));
        Console.WriteLine($"  (ширина={w}, высота={h})\n");
        Console.Write("  Ваш ответ: ");

        if (int.TryParse(Console.ReadLine(), out int userAnswer))
        {
            engine.SubmitAnswer(userAnswer);
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("  Некорректный ввод, пропускаем.");
            Console.ResetColor();
        }
    }
    else
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"  Подсказка: {task.HintText}");
        Console.ResetColor();
        Console.WriteLine();
        Console.Write("  Введите ширину прямоугольника: ");
        int.TryParse(Console.ReadLine(), out int uw);
        Console.Write("  Введите высоту прямоугольника: ");
        int.TryParse(Console.ReadLine(), out int uh);
        engine.SubmitDrawing(uw, uh);
    }

    if (mode == GameMode.Learning)
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"  Формула: {task.HintText}");
        Console.ResetColor();
    }

    Console.WriteLine();
}

Console.WriteLine("======================================");
Console.WriteLine($"  Итог: {engine.Session.Score} очков из {count * 10} возможных");
Console.WriteLine("======================================");
