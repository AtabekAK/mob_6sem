using RectangleTrainer.Core.Enums;
using RectangleTrainer.Core.Events;
using RectangleTrainer.Core.Models;

namespace RectangleTrainer.Core.Services;

/// <summary>
/// Игровой движок: генерация заданий, проверка ответов, подсчёт очков и жизней.
/// Не зависит от UI — может использоваться в Console, WPF, WinForms, MAUI и т.д.
/// </summary>
public class GameEngine
{
    private readonly TaskGenerator _generator;
    private readonly ITaskValidator _validator;

    public GameSession Session { get; } = new();
    public GameTask? CurrentTask { get; private set; }

    public event EventHandler<ScoreChangedEventArgs>? ScoreChanged;
    public event EventHandler<LivesChangedEventArgs>? LivesChanged;
    public event EventHandler<GameOverEventArgs>? GameOver;
    public event EventHandler<AnswerCheckedEventArgs>? AnswerChecked;

    public GameEngine(int? seed = null, ITaskValidator? validator = null)
    {
        _generator = new TaskGenerator(seed);
        _validator = validator ?? new TaskValidator();
    }

    public GameTask StartNewTask(MeasureMode measureMode, GameMode gameMode, bool infinityLives)
    {
        Session.MeasureMode   = measureMode;
        Session.GameMode      = gameMode;
        Session.InfinityLives = infinityLives;

        CurrentTask = _generator.GenerateTask(measureMode, gameMode);
        return CurrentTask;
    }

    public bool SubmitAnswer(int answer)
    {
        if (CurrentTask is null)
            throw new InvalidOperationException("Нет активного задания. Сначала вызовите StartNewTask.");

        bool correct = _validator.ValidateAnswer(CurrentTask, answer);
        ProcessResult(correct);
        return correct;
    }

    public bool SubmitDrawing(int width, int height)
    {
        if (CurrentTask is null)
            throw new InvalidOperationException("Нет активного задания. Сначала вызовите StartNewTask.");

        bool correct = _validator.ValidateDrawing(CurrentTask, width, height);
        ProcessResult(correct);
        return correct;
    }

    private void ProcessResult(bool correct)
    {
        if (CurrentTask is null) return;

        if (correct)
        {
            Session.Score += 10;
            Session.CurrentTaskCount = Math.Min(Session.TotalTasks, Session.CurrentTaskCount + 1);
            ScoreChanged?.Invoke(this, new ScoreChangedEventArgs(Session.Score, +10));
        }
        else if (Session.GameMode == GameMode.Quiz)
        {
            if (!Session.InfinityLives)
                Session.Lives = Math.Max(0, Session.Lives - 1);

            LivesChanged?.Invoke(this, new LivesChangedEventArgs(Session.Lives, Session.InfinityLives));
        }

        AnswerChecked?.Invoke(this, new AnswerCheckedEventArgs(correct, CurrentTask));

        if (Session.GameMode == GameMode.Quiz && !Session.InfinityLives && Session.Lives == 0)
        {
            GameOver?.Invoke(this, new GameOverEventArgs(Session.Score));
            ResetSession();
        }
    }

    public void ResetSession()
    {
        Session.Score = 0;
        Session.Lives = 3;
        Session.CurrentTaskCount = 0;
        CurrentTask = null;
    }
}
