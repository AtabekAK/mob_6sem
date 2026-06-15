using System;
using System.Runtime.InteropServices;
using System.Windows;
using RectangleTrainer.Core.Enums;
using RectangleTrainer.Core.Services;

namespace RectangleTrainer.Wpf;

public partial class App : Application
{
    [DllImport("Kernel32.dll")]
    public static extern void AllocConsole();

    protected override void OnStartup(StartupEventArgs e)
    {
        if (e.Args.Length > 0 && IsCliArg(e.Args[0]))
        {
            AllocConsole();
            RunCli(e.Args);
            Environment.Exit(0);
        }
        base.OnStartup(e);
    }

    private static bool IsCliArg(string arg) =>
        arg is "--demo" or "-d" or "--help" or "-h" or "/?";

    private static void RunCli(string[] args)
    {
        if (args[0] is "--help" or "-h" or "/?")
        {
            PrintHelp();
            return;
        }

        var measure = MeasureMode.BySides;
        var mode    = GameMode.Quiz;
        int count   = 5;

        for (int i = 1; i < args.Length; i++)
        {
            switch (args[i].ToLowerInvariant())
            {
                case "--measure":
                    if (i + 1 < args.Length && Enum.TryParse<MeasureMode>(args[++i], true, out var m))
                        measure = m;
                    break;
                case "--mode":
                    if (i + 1 < args.Length && Enum.TryParse<GameMode>(args[++i], true, out var gm))
                        mode = gm;
                    break;
                case "--count":
                    if (i + 1 < args.Length && int.TryParse(args[++i], out var c) && c > 0)
                        count = c;
                    break;
            }
        }

        Console.WriteLine("==============================================");
        Console.WriteLine("  [РЕЖИМ КОМАНДНОЙ СТРОКИ] ЯДРО ПРОГРАММЫ");
        Console.WriteLine($"  Измерение: {measure}   Режим: {mode}   Заданий: {count}");
        Console.WriteLine("==============================================\n");

        var engine = new GameEngine();
        for (int i = 1; i <= count; i++)
        {
            var task = engine.StartNewTask(measure, mode, infinityLives: true);
            Console.WriteLine($"[ЗАДАЧА #{i}] {task.QuestionText}");
            Console.WriteLine($" >> Правильный ответ: {task.CorrectAnswer}");
            Console.WriteLine($" >> Подсказка: {task.HintText}\n");
        }

        Console.WriteLine("Нажмите любую клавишу...");
        Console.ReadKey();
    }

    private static void PrintHelp()
    {
        Console.WriteLine("RectangleTrainer — тренажёр по геометрии прямоугольника\n");
        Console.WriteLine("Использование:");
        Console.WriteLine("  RectangleTrainer.Wpf.exe                    запуск графического интерфейса");
        Console.WriteLine("  RectangleTrainer.Wpf.exe --demo | -d        демо-режим в консоли");
        Console.WriteLine("  RectangleTrainer.Wpf.exe --demo --measure ByPoints|BySides");
        Console.WriteLine("  RectangleTrainer.Wpf.exe --demo --mode Learning|Quiz");
        Console.WriteLine("  RectangleTrainer.Wpf.exe --demo --count N   количество заданий (по умолчанию 5)");
        Console.WriteLine("  RectangleTrainer.Wpf.exe --help | -h | /?   эта справка\n");
        Console.WriteLine("Горячие клавиши в графическом интерфейсе:");
        Console.WriteLine("  F1    — справка");
        Console.WriteLine("  R     — новая задача");
        Console.WriteLine("  Enter — проверить ответ\n");
        Console.WriteLine("Настройки (тема, режимы, жизни) сохраняются автоматически между запусками.");
        Console.ReadKey();
    }
}
