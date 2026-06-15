using RectangleTrainer.Core.Enums;
using RectangleTrainer.Core.Models;

namespace RectangleTrainer.Core.Services;

public interface ITaskValidator
{
    bool ValidateAnswer(GameTask task, int answer);
    bool ValidateDrawing(GameTask task, int width, int height);
}

public class TaskValidator : ITaskValidator
{
    public bool ValidateAnswer(GameTask task, int answer)
    {
        if (task is null) throw new ArgumentNullException(nameof(task));
        return answer == task.CorrectAnswer;
    }

    public bool ValidateDrawing(GameTask task, int width, int height)
    {
        if (task is null) throw new ArgumentNullException(nameof(task));
        if (width <= 0 || height <= 0) return false;

        return task.Type switch
        {
            TaskType.DrawByTargetPerimeter => 2 * (width + height) == task.CorrectAnswer,
            TaskType.DrawByTargetArea      => width * height == task.CorrectAnswer,
            TaskType.DrawExactSides         =>
                (width == task.Rectangle.Width  && height == task.Rectangle.Height) ||
                (width == task.Rectangle.Height && height == task.Rectangle.Width),
            _ => false
        };
    }
}
