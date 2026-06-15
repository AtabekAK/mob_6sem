using FlashCards.Core.Services;
using FlashCards.Core.Settings;
using FlashCards.Core.Enums;
using FlashCards.Core.Models;

namespace FlashCards.Console;

class Program
{
    static void Main(string[] args)
    {
        var settings = AppSettings.Load();

        string? category = null;
        GameMode mode = settings.DefaultMode;
        int count = 0;
        bool showHelp = false;
        bool listCategories = false;

        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--category":
                    if (i + 1 < args.Length) category = args[++i];
                    break;
                case "--mode":
                    if (i + 1 < args.Length && Enum.TryParse<GameMode>(args[++i], true, out var m))
                        mode = m;
                    break;
                case "--count":
                    if (i + 1 < args.Length && int.TryParse(args[++i], out var c))
                        count = c;
                    break;
                case "--help":
                    showHelp = true;
                    break;
                case "--list":
                    listCategories = true;
                    break;
            }
        }

        if (showHelp)
        {
            PrintHelp();
            return;
        }

        var repo = new JsonDeckRepository();

        if (listCategories)
        {
            System.Console.WriteLine("Доступные категории:");
            foreach (var cat in repo.GetAvailableCategories())
                System.Console.WriteLine($"  - {cat}");
            return;
        }

        category ??= settings.LastCategory;

        Deck deck;
        try
        {
            deck = repo.LoadDeck(category);
        }
        catch (FileNotFoundException ex)
        {
            System.Console.WriteLine($"Ошибка: {ex.Message}");
            System.Console.WriteLine("Используйте --list для просмотра доступных категорий.");
            return;
        }

        if (deck.Count == 0)
        {
            System.Console.WriteLine($"Колода '{category}' пуста.");
            return;
        }

        if (mode == GameMode.Repeat)
        {
            var needRepeat = deck.GetByStatus(CardStatus.NeedRepeat).ToList();
            if (needRepeat.Count == 0)
            {
                System.Console.WriteLine("Нет карточек для повторения (все отмечены как 'знал').");
                return;
            }
        }

        var engine = new SessionEngine();
        engine.ProgressChanged += (s, e) =>
            System.Console.WriteLine($"  Прогресс: {e.CurrentIndex}/{e.TotalCards} ({e.PercentComplete:F0}%)");
        engine.SessionCompleted += (s, e) =>
        {
            System.Console.WriteLine();
            System.Console.WriteLine("=== Сессия завершена ===");
            System.Console.WriteLine($"Всего: {e.TotalCards} | Знал: {e.KnownCount} | Не знал: {e.NeedRepeatCount}");
            System.Console.WriteLine($"Результат: {e.SuccessPercent:F1}%");
        };

        var session = engine.StartSession(deck, mode);

        if (count > 0 && session.Queue.Count > count)
        {
            session.Queue.RemoveRange(count, session.Queue.Count - count);
        }

        System.Console.WriteLine($"Категория: {category} | Режим: {mode} | Карточек: {session.Total}");
        System.Console.WriteLine("Space - перевернуть, Enter/1 - знал, 0 - не знал, R - заново, Q - выход");
        System.Console.WriteLine();

        RunSession(engine, session, repo, deck, category);

        settings.LastCategory = category;
        settings.DefaultMode = mode;
        settings.Save();
    }

    static void RunSession(SessionEngine engine, StudySession session, IDeckRepository repo, Deck deck, string category)
    {
        var quizGen = new QuizGenerator();

        while (!session.IsFinished)
        {
            var card = session.CurrentCard!;

            if (session.Mode == GameMode.Quiz)
            {
                System.Console.WriteLine($"Вопрос: {card.Question}");
                var options = quizGen.GenerateOptions(card, deck);
                for (int i = 0; i < options.Count; i++)
                    System.Console.WriteLine($"  {i + 1}. {options[i].Text}");

                System.Console.Write("Ваш выбор (1-4): ");
                var input = System.Console.ReadLine();
                if (int.TryParse(input, out var choice) && choice >= 1 && choice <= options.Count)
                {
                    bool correct = options[choice - 1].IsCorrect;
                    System.Console.WriteLine(correct ? "Верно!" : $"Неверно. Правильный ответ: {card.Answer}");
                    engine.AnswerCard(correct);
                }
                else
                {
                    System.Console.WriteLine($"Пропуск. Правильный ответ: {card.Answer}");
                    engine.AnswerCard(false);
                }
            }
            else
            {
                System.Console.WriteLine($"Вопрос: {card.Question}");
                if (!string.IsNullOrWhiteSpace(card.Hint))
                    System.Console.WriteLine($"  (подсказка: {card.Hint})");

                System.Console.WriteLine("Нажмите Space чтобы перевернуть...");
                System.Console.ReadKey(true);

                engine.FlipCard();
                System.Console.WriteLine($"Ответ: {card.Answer}");

                System.Console.Write("Знали ответ? (1 - да, 0 - нет): ");
                var key = System.Console.ReadKey(true);
                bool known = key.KeyChar != '0';
                System.Console.WriteLine(known ? "Знал" : "Не знал");
                engine.AnswerCard(known);
            }

            System.Console.WriteLine();
        }

        repo.SaveDeck(deck);
    }

    static void PrintHelp()
    {
        System.Console.WriteLine(@"
FlashCards — тренажёр карточек для запоминания

Использование:
  dotnet run -- [опции]

Опции:
  --category <имя>   Категория карточек (english, capitals, math)
  --mode <режим>     Режим: Classic, Quiz, Repeat (по умолчанию из настроек)
  --count <число>    Ограничить количество карточек в сессии
  --list             Показать доступные категории
  --help             Показать эту справку

Горячие клавиши в сессии:
  Space   — перевернуть карточку (Classic)
  1 / Enter — ""Знал"" / правильный вариант
  0       — ""Не знал""
  R       — начать заново
  Q       — выход
");
    }
}
