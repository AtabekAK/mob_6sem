using RectangleTrainer.Core.Models;

namespace RectangleTrainer.Core.Events;

public class ScoreChangedEventArgs : EventArgs
{
    public int NewScore { get; }
    public int Delta { get; }

    public ScoreChangedEventArgs(int newScore, int delta)
    {
        NewScore = newScore;
        Delta = delta;
    }
}

public class LivesChangedEventArgs : EventArgs
{
    public int Lives { get; }
    public bool InfinityLives { get; }

    public LivesChangedEventArgs(int lives, bool infinityLives)
    {
        Lives = lives;
        InfinityLives = infinityLives;
    }
}

public class GameOverEventArgs : EventArgs
{
    public int FinalScore { get; }

    public GameOverEventArgs(int finalScore)
    {
        FinalScore = finalScore;
    }
}

public class AnswerCheckedEventArgs : EventArgs
{
    public bool IsCorrect { get; }
    public GameTask Task { get; }

    public AnswerCheckedEventArgs(bool isCorrect, GameTask task)
    {
        IsCorrect = isCorrect;
        Task = task;
    }
}
