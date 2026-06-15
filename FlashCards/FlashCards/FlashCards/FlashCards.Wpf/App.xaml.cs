using System;
using System.Windows;

namespace FlashCards.Wpf;

public partial class App : Application
{
    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    private static extern bool AllocConsole();

    protected override void OnStartup(StartupEventArgs e)
    {
        var args = e.Args;

        bool wantsConsole = args.Length > 0 &&
            (Array.IndexOf(args, "--help") >= 0 || Array.IndexOf(args, "--list") >= 0);

        if (wantsConsole)
        {
            AllocConsole();

            if (Array.IndexOf(args, "--help") >= 0)
            {
                PrintHelp();
                Shutdown();
                return;
            }

            if (Array.IndexOf(args, "--list") >= 0)
            {
                var repo = new FlashCards.Core.Services.JsonDeckRepository();
                Console.WriteLine("Доступные категории:");
                foreach (var cat in repo.GetAvailableCategories())
                    Console.WriteLine($"  - {cat}");
                Shutdown();
                return;
            }
        }

        base.OnStartup(e);
    }

    private static void PrintHelp()
    {
        Console.WriteLine(@"
FlashCards.Wpf — графический тренажёр карточек

Использование:
  FlashCards.Wpf.exe [опции]

Опции:
  --category <имя>   Категория карточек (english, capitals, math)
  --mode <режим>     Режим: Classic, Quiz, Repeat
  --count <число>    Ограничить количество карточек в сессии
  --list             Показать доступные категории и выйти
  --help             Показать эту справку и выйти

Горячие клавиши в окне:
  F1      — справка
  Space   — перевернуть карточку
  Enter   — следующая карточка / подтвердить
  R       — начать заново
");
    }
}
