using System;

namespace RectangleTrainer.Core.Models;

public abstract class BaseTask
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string QuestionText { get; init; } = string.Empty;
    public string HintText { get; init; } = string.Empty;
    public int TargetValue { get; init; }
    public int CorrectAnswer { get; init; }
}

public class GameTask : BaseTask
{
    public Enums.TaskType Type { get; init; }
    public Enums.MeasureMode MeasureMode { get; init; }
    public Enums.GameMode GameMode { get; init; }
    public RectangleModel Rectangle { get; set; } = null!;
}

public class GameSession
{
    public Enums.MeasureMode MeasureMode { get; set; }
    public Enums.GameMode GameMode { get; set; }
    public int Score { get; set; }
    public int Lives { get; set; } = 3;
    public bool InfinityLives { get; set; } = false;
    public int TotalTasks => 10;
    public int CurrentTaskCount { get; set; }
}

public class RectangleModel
{
    public int Width { get; }
    public int Height { get; }

    public RectangleModel(int width, int height)
    {
        if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException("Размеры должны быть > 0");
        Width = width;
        Height = height;
    }

    public int Perimeter => 2 * (Width + Height);
    public int Area => Width * Height;
}
