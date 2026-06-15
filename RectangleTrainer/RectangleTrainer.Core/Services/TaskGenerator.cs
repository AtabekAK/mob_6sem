using System;
using RectangleTrainer.Core.Enums;
using RectangleTrainer.Core.Models;

namespace RectangleTrainer.Core.Services;

public class TaskGenerator
{
    private readonly Random _rng;

    public TaskGenerator(int? seed = null)
    {
        _rng = seed.HasValue ? new Random(seed.Value) : new Random();
    }

    public GameTask GenerateTask(MeasureMode mode, GameMode gameMode = GameMode.Quiz)
    {
        int w = _rng.Next(2, 8);
        int h = _rng.Next(2, 6);
        var rect = new RectangleModel(w, h);

        if (mode == MeasureMode.BySides)
        {
            if (_rng.NextDouble() > 0.5)
            {
                return new GameTask
                {
                    Type = TaskType.CalculatePerimeter,
                    MeasureMode = mode,
                    GameMode = gameMode,
                    Rectangle = rect,
                    QuestionText = $"Вычислите периметр прямоугольника со сторонами {w} и {h}",
                    HintText = $"Формула: P = 2 x ({w} + {h}) = {rect.Perimeter}",
                    TargetValue = rect.Perimeter,
                    CorrectAnswer = rect.Perimeter
                };
            }
            else
            {
                return new GameTask
                {
                    Type = TaskType.CalculateArea,
                    MeasureMode = mode,
                    GameMode = gameMode,
                    Rectangle = rect,
                    QuestionText = $"Вычислите площадь прямоугольника со сторонами {w} и {h}",
                    HintText = $"Формула: S = {w} x {h} = {rect.Area}",
                    TargetValue = rect.Area,
                    CorrectAnswer = rect.Area
                };
            }
        }
        else
        {
            int rndType = _rng.Next(3);
            if (rndType == 0)
            {
                return new GameTask
                {
                    Type = TaskType.DrawByTargetPerimeter,
                    MeasureMode = mode,
                    GameMode = gameMode,
                    Rectangle = rect,
                    TargetValue = rect.Perimeter,
                    CorrectAnswer = rect.Perimeter,
                    QuestionText = $"Растяните прямоугольник так, чтобы его ПЕРИМЕТР = {rect.Perimeter}",
                    HintText = $"P = 2x(W+H). Например: {w}x{h} -> P = {rect.Perimeter}"
                };
            }
            else if (rndType == 1)
            {
                return new GameTask
                {
                    Type = TaskType.DrawByTargetArea,
                    MeasureMode = mode,
                    GameMode = gameMode,
                    Rectangle = rect,
                    TargetValue = rect.Area,
                    CorrectAnswer = rect.Area,
                    QuestionText = $"Измените прямоугольник так, чтобы его ПЛОЩАДЬ = {rect.Area}",
                    HintText = $"Площадь = WxH. Например: {w} x {h} = {rect.Area}"
                };
            }
            else
            {
                return new GameTask
                {
                    Type = TaskType.DrawExactSides,
                    MeasureMode = mode,
                    GameMode = gameMode,
                    Rectangle = rect,
                    TargetValue = w * 1000 + h,
                    CorrectAnswer = w * 1000 + h,
                    QuestionText = $"Постройте прямоугольник со сторонами {w} и {h}",
                    HintText = $"Одна сторона = {w}, смежная = {h}"
                };
            }
        }
    }
}
