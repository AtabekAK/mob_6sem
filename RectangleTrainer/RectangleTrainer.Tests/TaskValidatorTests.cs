using RectangleTrainer.Core.Enums;
using RectangleTrainer.Core.Models;
using RectangleTrainer.Core.Services;
using Xunit;

namespace RectangleTrainer.Tests;

public class TaskValidatorTests
{
    private readonly TaskValidator _validator = new();
    private readonly TaskGenerator _generator = new(seed: 42);

    [Theory]
    [InlineData(3, 4, 14)]  // P = 2*(3+4) = 14
    [InlineData(5, 5, 20)]  // P = 2*(5+5) = 20
    [InlineData(1, 8, 18)]  // P = 2*(1+8) = 18
    public void Perimeter_CorrectAnswer_ReturnsTrue(int w, int h, int expectedP)
    {
        var rect = new RectangleModel(w, h);
        var task = new GameTask
        {
            Type = TaskType.CalculatePerimeter,
            Rectangle = rect,
            CorrectAnswer = rect.Perimeter
        };
        Assert.True(_validator.ValidateAnswer(task, expectedP));
    }

    [Theory]
    [InlineData(3, 4, 12)]  // S = 3*4 = 12
    [InlineData(5, 5, 25)]  // S = 5*5 = 25
    [InlineData(2, 7, 14)]  // S = 2*7 = 14
    public void Area_CorrectAnswer_ReturnsTrue(int w, int h, int expectedA)
    {
        var rect = new RectangleModel(w, h);
        var task = new GameTask
        {
            Type = TaskType.CalculateArea,
            Rectangle = rect,
            CorrectAnswer = rect.Area
        };
        Assert.True(_validator.ValidateAnswer(task, expectedA));
    }

    [Fact]
    public void WrongAnswer_ReturnsFalse()
    {
        var rect = new RectangleModel(3, 4);
        var task = new GameTask { Type = TaskType.CalculatePerimeter, Rectangle = rect, CorrectAnswer = 14 };
        Assert.False(_validator.ValidateAnswer(task, 999));
    }

    [Fact]
    public void ValidateDrawing_ByTargetPerimeter_CorrectDimensions_ReturnsTrue()
    {
        var task = new GameTask
        {
            Type = TaskType.DrawByTargetPerimeter,
            Rectangle = new RectangleModel(2, 4),
            TargetValue = 12,
            CorrectAnswer = 12
        };
        // 3+3=6 -> P = 2*6 = 12
        Assert.True(_validator.ValidateDrawing(task, 3, 3));
    }

    [Fact]
    public void ValidateDrawing_ByTargetArea_CorrectDimensions_ReturnsTrue()
    {
        var task = new GameTask
        {
            Type = TaskType.DrawByTargetArea,
            Rectangle = new RectangleModel(3, 4),
            TargetValue = 12,
            CorrectAnswer = 12
        };
        Assert.True(_validator.ValidateDrawing(task, 2, 6));
    }

    [Fact]
    public void ValidateDrawing_ExactSides_AcceptsSwappedSides()
    {
        var rect = new RectangleModel(3, 5);
        var task = new GameTask
        {
            Type = TaskType.DrawExactSides,
            Rectangle = rect,
            CorrectAnswer = rect.Width * 1000 + rect.Height
        };
        Assert.True(_validator.ValidateDrawing(task, 5, 3));
    }

    [Fact]
    public void ValidateDrawing_ZeroSize_ReturnsFalse()
    {
        var task = new GameTask
        {
            Type = TaskType.DrawByTargetArea,
            Rectangle = new RectangleModel(2, 2),
            CorrectAnswer = 4
        };
        Assert.False(_validator.ValidateDrawing(task, 0, 4));
    }

    [Fact]
    public void RectangleModel_InvalidWidth_ThrowsException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RectangleModel(0, 5));
    }

    [Fact]
    public void TaskGenerator_GeneratesValidTask()
    {
        var task = _generator.GenerateTask(MeasureMode.BySides);
        Assert.NotNull(task);
        Assert.True(task.CorrectAnswer > 0);
    }

    [Fact]
    public void GameEngine_CorrectAnswer_IncreasesScore()
    {
        var engine = new GameEngine(seed: 1);
        var task = engine.StartNewTask(MeasureMode.BySides, GameMode.Quiz, infinityLives: false);

        bool result = engine.SubmitAnswer(task.CorrectAnswer);

        Assert.True(result);
        Assert.Equal(10, engine.Session.Score);
    }

    [Fact]
    public void GameEngine_WrongAnswer_DecreasesLives()
    {
        var engine = new GameEngine(seed: 1);
        var task = engine.StartNewTask(MeasureMode.BySides, GameMode.Quiz, infinityLives: false);

        engine.SubmitAnswer(task.CorrectAnswer + 999);

        Assert.Equal(2, engine.Session.Lives);
    }

    [Fact]
    public void GameEngine_GameOver_FiresWhenLivesReachZero()
    {
        var engine = new GameEngine(seed: 1);
        bool gameOverFired = false;
        engine.GameOver += (_, _) => gameOverFired = true;

        for (int i = 0; i < 3; i++)
        {
            var task = engine.StartNewTask(MeasureMode.BySides, GameMode.Quiz, infinityLives: false);
            engine.SubmitAnswer(task.CorrectAnswer + 999);
        }

        Assert.True(gameOverFired);
        Assert.Equal(3, engine.Session.Lives); // сессия сброшена после game over
    }
}
