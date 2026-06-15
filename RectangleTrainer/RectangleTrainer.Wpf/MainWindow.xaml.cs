using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Controls;
using RectangleTrainer.Core.Models;
using RectangleTrainer.Core.Services;
using RectangleTrainer.Core.Enums;
using RectangleTrainer.Core.Settings;

namespace RectangleTrainer.Wpf;

public partial class MainWindow : Window
{
    private readonly TaskGenerator _generator = new();
    private readonly ITaskValidator _validator = new TaskValidator();
    private AppSettings _appSettings = AppSettings.Load();
    private GameTask? _currentTask;
    private GameSession _session = new();

    private const double GridSize = 25;
    private readonly Polygon _polygon = new()
    {
        Stroke = new SolidColorBrush(Color.FromRgb(28, 176, 246)),
        StrokeThickness = 4,
        Fill = new SolidColorBrush(Color.FromArgb(50, 28, 176, 246))
    };
    private readonly List<Point> _points = new();
    private readonly List<Ellipse> _knobs = new();
    private int _draggedNode = -1;

    private enum FeedbackState { Idle, Correct, Wrong }
    private FeedbackState _feedbackState = FeedbackState.Idle;

    private bool _isInitialized = false;

    public MainWindow()
    {
        InitializeComponent();
        _isInitialized = true;
        InitializeCanvas();
        LoadSettingsToUi();
        UpdateStatsUI();
        ApplyTheme();
        SetFeedback(null, "Готовы начать? Нажмите НОВАЯ ИГРА");
        Closing += MainWindow_Closing;
    }

    private void LoadSettingsToUi()
    {
        RbThemeDark.IsChecked  = _appSettings.DarkTheme;
        RbThemeLight.IsChecked = !_appSettings.DarkTheme;

        RbModeDraw.IsChecked = _appSettings.MeasureMode == MeasureMode.ByPoints;
        RbModeCalc.IsChecked = _appSettings.MeasureMode == MeasureMode.BySides;

        RbModeLearning.IsChecked = _appSettings.GameMode == GameMode.Learning;
        RbModeQuiz.IsChecked     = _appSettings.GameMode == GameMode.Quiz;

        RbLivesInf.IsChecked = _appSettings.InfinityLives;
        RbLives3.IsChecked   = !_appSettings.InfinityLives;
    }

    private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        _appSettings.DarkTheme     = RbThemeDark?.IsChecked == true;
        _appSettings.MeasureMode   = RbModeDraw?.IsChecked == true ? MeasureMode.ByPoints : MeasureMode.BySides;
        _appSettings.GameMode      = RbModeLearning?.IsChecked == true ? GameMode.Learning : GameMode.Quiz;
        _appSettings.InfinityLives = RbLivesInf?.IsChecked == true;
        _appSettings.Save();
    }

    // ══════════════════════════════════════════════════════════════════
    //  ИНИЦИАЛИЗАЦИЯ CANVAS
    // ══════════════════════════════════════════════════════════════════
    private void InitializeCanvas()
    {
        GraphCanvas.Children.Add(_polygon);
        GraphCanvas.MouseLeftButtonUp += (s, e) =>
        {
            if (_draggedNode != -1)
            {
                _draggedNode = -1;
                Mouse.Capture(null);
                AlignToGrid();
                VerifyDrawing();
            }
        };
    }

    // ══════════════════════════════════════════════════════════════════
    //  ТЕМА
    // ══════════════════════════════════════════════════════════════════
    private void ApplyTheme()
    {
        if (!_isInitialized) return;
        if (MainRoot == null || SideBarBg == null || QuestionBg == null) return;
        if (TxtQuestionPart1 == null || TxtScore == null) return;
        if (FeedbackBg == null || TxtFeedback == null) return;

        bool dark = RbThemeDark?.IsChecked == true;

        MainRoot.Background = dark
            ? new SolidColorBrush(Color.FromRgb(25, 25, 35))
            : Brushes.White;
        SideBarBg.Background = dark
            ? new SolidColorBrush(Color.FromRgb(35, 35, 48))
            : new SolidColorBrush(Color.FromRgb(247, 249, 252));
        QuestionBg.Background = dark
            ? new SolidColorBrush(Color.FromRgb(40, 50, 70))
            : Brushes.Transparent;
        TxtQuestionPart1.Foreground = dark
            ? Brushes.White
            : new SolidColorBrush(Color.FromRgb(75, 75, 75));
        TxtScore.Foreground = dark
            ? Brushes.White
            : new SolidColorBrush(Color.FromRgb(60, 60, 60));
    }

    private void ThemeChanged(object sender, RoutedEventArgs e)
    {
        if (!_isInitialized) return;
        ApplyTheme();
        SetFeedback(null, TxtFeedback?.Text ?? "");
    }

    // ══════════════════════════════════════════════════════════════════
    //  СМЕНА НАСТРОЕК
    // ══════════════════════════════════════════════════════════════════
    private void SettingsChanged(object sender, RoutedEventArgs e)
    {
        if (!_isInitialized) return;
        if (_currentTask == null) return;
        TxtScore.Text = "Нажмите НОВАЯ ИГРА";
        SetFeedback(null, "Настройки изменены — начните новую игру.");
    }

    // ══════════════════════════════════════════════════════════════════
    //  НОВАЯ ЗАДАЧА
    // ══════════════════════════════════════════════════════════════════
    private void BtnStart_Click(object? sender, RoutedEventArgs? e)
    {
        var measure  = RbModeDraw?.IsChecked == true ? MeasureMode.ByPoints : MeasureMode.BySides;
        var gameMode = RbModeLearning?.IsChecked == true ? GameMode.Learning : GameMode.Quiz;
        bool infLives = RbLivesInf?.IsChecked == true;

        _session.MeasureMode   = measure;
        _session.GameMode      = gameMode;
        _session.InfinityLives = infLives;

        _currentTask   = _generator.GenerateTask(measure, gameMode);
        _feedbackState = FeedbackState.Idle;

        UpdateQuestionHeader();

        // Canvas показываем ВСЕГДА — и по точкам, и по сторонам
        CanvasGridBg.Visibility           = Visibility.Visible;
        EmptyCanvasPlaceholder.Visibility = Visibility.Collapsed;

        if (measure == MeasureMode.ByPoints)
        {
            // Режим по точкам: игрок сам строит фигуру
            DotsControlsPanel.Visibility = Visibility.Visible;
            MathInputPanel.Visibility    = Visibility.Collapsed;
            ResetShape(4);
        }
        else
        {
            // Режим по сторонам: рисуем готовый прямоугольник, игрок вводит ответ
            DotsControlsPanel.Visibility = Visibility.Collapsed;
            MathInputPanel.Visibility    = Visibility.Visible;
            TxtMathAnswer.Text           = string.Empty;
            DrawTaskRectangle(_currentTask.Rectangle);
            TxtMathAnswer.Focus();
        }

        if (gameMode == GameMode.Learning)
        {
            SetFeedback(null, "Обучение: " + _currentTask.HintText);
            BtnCheckGraphic.Content = "ДАЛЕЕ";
        }
        else
        {
            SetFeedback(null, measure == MeasureMode.ByPoints
                ? "Тяните вершины, чтобы изменить форму!"
                : "Посмотрите на прямоугольник и введите ответ");
            BtnCheckGraphic.Content = "ПРОВЕРИТЬ";
        }

        UpdateStatsUI();
    }

    // ══════════════════════════════════════════════════════════════════
    //  ЗАГОЛОВОК ВОПРОСА
    // ══════════════════════════════════════════════════════════════════
    private void UpdateQuestionHeader()
    {
        if (_currentTask == null) return;

        switch (_currentTask.Type)
        {
            case TaskType.CalculatePerimeter:
                TxtQuestionPart1.Text = "Чему равен ";
                TxtQuestionPart2.Text = "периметр";
                TxtScore.Text = "этого прямоугольника?";
                break;
            case TaskType.CalculateArea:
                TxtQuestionPart1.Text = "Чему равна ";
                TxtQuestionPart2.Text = "площадь";
                TxtScore.Text = "этого прямоугольника?";
                break;
            case TaskType.DrawByTargetPerimeter:
                TxtQuestionPart1.Text = "Постройте прямоугольник ";
                TxtQuestionPart2.Text = "периметром...";
                TxtScore.Text = $"{_currentTask.TargetValue} единиц";
                break;
            case TaskType.DrawByTargetArea:
                TxtQuestionPart1.Text = "Постройте прямоугольник ";
                TxtQuestionPart2.Text = "площадью...";
                TxtScore.Text = $"{_currentTask.TargetValue} единиц";
                break;
            case TaskType.DrawExactSides:
                TxtQuestionPart1.Text = "Постройте прямоугольник ";
                TxtQuestionPart2.Text = "со сторонами:";
                TxtScore.Text = $"{_currentTask.Rectangle.Width} на {_currentTask.Rectangle.Height}";
                break;
        }
    }

    // ══════════════════════════════════════════════════════════════════
    //  РИСУЕМ ГОТОВЫЙ ПРЯМОУГОЛЬНИК (режим По сторонам)
    // ══════════════════════════════════════════════════════════════════
    private void DrawTaskRectangle(RectangleModel rect)
    {
        // Очищаем старые knobs и метки
        foreach (var k in _knobs) GraphCanvas.Children.Remove(k);
        _knobs.Clear();
        _points.Clear();

        var oldLabels = GraphCanvas.Children.OfType<TextBlock>().ToList();
        foreach (var l in oldLabels) GraphCanvas.Children.Remove(l);

        // Центрируем прямоугольник на сетке
        double totalW = rect.Width  * GridSize;
        double totalH = rect.Height * GridSize;
        double startX = Math.Round((250 - totalW) / 2.0 / GridSize) * GridSize;
        double startY = Math.Round((200 - totalH) / 2.0 / GridSize) * GridSize;

        startX = Math.Max(GridSize, startX);
        startY = Math.Max(GridSize, startY);

        // 4 угла по часовой стрелке
        var corners = new[]
        {
            new Point(startX,           startY),
            new Point(startX + totalW,  startY),
            new Point(startX + totalW,  startY + totalH),
            new Point(startX,           startY + totalH)
        };

        foreach (var pt in corners) _points.Add(pt);

        // Метка ширины — сверху по центру
        var lblW = new TextBlock
        {
            Text       = rect.Width.ToString(),
            FontSize   = 14,
            FontWeight = FontWeights.Black,
            Foreground = new SolidColorBrush(Color.FromRgb(28, 176, 246)),
            Background = Brushes.White
        };
        Canvas.SetLeft(lblW, startX + totalW / 2 - 8);
        Canvas.SetTop(lblW,  startY - 22);
        GraphCanvas.Children.Add(lblW);

        // Метка высоты — справа по центру
        var lblH = new TextBlock
        {
            Text       = rect.Height.ToString(),
            FontSize   = 14,
            FontWeight = FontWeights.Black,
            Foreground = new SolidColorBrush(Color.FromRgb(28, 176, 246)),
            Background = Brushes.White
        };
        Canvas.SetLeft(lblH, startX + totalW + 6);
        Canvas.SetTop(lblH,  startY + totalH / 2 - 10);
        GraphCanvas.Children.Add(lblH);

        // Декоративные точки в углах (не draggable)
        foreach (var pt in corners)
        {
            var dot = new Ellipse
            {
                Width  = 16, Height = 16,
                Fill   = new SolidColorBrush(Color.FromRgb(28, 176, 246)),
                Stroke = Brushes.White, StrokeThickness = 3
            };
            Canvas.SetLeft(dot, pt.X - 8);
            Canvas.SetTop(dot,  pt.Y - 8);
            GraphCanvas.Children.Add(dot);
            _knobs.Add(dot);
        }

        DrawUpdate();
    }

    // ══════════════════════════════════════════════════════════════════
    //  ПРОВЕРКА ОТВЕТА
    // ══════════════════════════════════════════════════════════════════
    private void BtnVerify_Click(object sender, RoutedEventArgs e)
    {
        if (_currentTask == null) return;

        // ДАЛЕЕ / ПОНЯТНО → следующая задача
        if (_feedbackState != FeedbackState.Idle ||
            BtnCheckGraphic.Content.ToString() == "ДАЛЕЕ")
        {
            BtnStart_Click(null, null);
            return;
        }

        // Режим обучения → просто следующая
        if (_currentTask.GameMode == GameMode.Learning)
        {
            BtnStart_Click(null, null);
            return;
        }

        bool isCorrect = CheckAnswer();

        if (isCorrect)
        {
            _session.Score += 10;
            _session.CurrentTaskCount = Math.Min(10, _session.CurrentTaskCount + 1);
            _feedbackState = FeedbackState.Correct;
            SetFeedback(true, "Здорово! Всё правильно!");
            BtnCheckGraphic.Content = "ДАЛЕЕ";
        }
        else
        {
            if (!_session.InfinityLives)
                _session.Lives = Math.Max(0, _session.Lives - 1);
            _feedbackState = FeedbackState.Wrong;
            SetFeedback(false, $"Неверно. {_currentTask.HintText}");
            BtnCheckGraphic.Content = "ПОНЯТНО";
        }

        UpdateStatsUI();

        if (!_session.InfinityLives && _session.Lives == 0)
        {
            MessageBox.Show(
                $"Игра окончена!\n\nВаш итоговый счёт: {_session.Score}",
                "Тренажёр", MessageBoxButton.OK, MessageBoxImage.Information);
            _session.Lives = 3;
            _session.Score = 0;
            _session.CurrentTaskCount = 0;
            _currentTask = null;
            _feedbackState = FeedbackState.Idle;
            TxtQuestionPart1.Text = "Постройте прямоугольник ";
            TxtQuestionPart2.Text = "площадью...";
            TxtScore.Text = "Нажмите НОВАЯ ИГРА";
            SetFeedback(null, "Готовы к новой тренировке?");
            BtnCheckGraphic.Content = "ПРОВЕРИТЬ";
            UpdateStatsUI();
        }
    }

    private bool CheckAnswer()
    {
        if (_currentTask == null) return false;

        if (_currentTask.MeasureMode == MeasureMode.BySides)
        {
            return int.TryParse(TxtMathAnswer.Text.Trim(), out int ans)
                   && _validator.ValidateAnswer(_currentTask, ans);
        }

        // По точкам
        if (!IsRectangle())
        {
            SetFeedback(false, "Сначала постройте прямоугольник (все углы 90°)!");
            return false;
        }

        var pts = GetSortedPoints();
        int gw = (int)Math.Round((pts[1].X - pts[0].X) / GridSize);
        int gh = (int)Math.Round((pts[3].Y - pts[0].Y) / GridSize);

        return _validator.ValidateDrawing(_currentTask, gw, gh);
    }

    // ══════════════════════════════════════════════════════════════════
    //  РАБОТА С CANVAS (режим По точкам)
    // ══════════════════════════════════════════════════════════════════
    private void ResetShape(int count)
    {
        _points.Clear();
        foreach (var k in _knobs) GraphCanvas.Children.Remove(k);
        _knobs.Clear();

        // Убираем старые текстовые метки если были
        var oldLabels = GraphCanvas.Children.OfType<TextBlock>().ToList();
        foreach (var l in oldLabels) GraphCanvas.Children.Remove(l);

        double cx = 125, cy = 100, r = 60;
        for (int i = 0; i < count; i++)
        {
            double angle = 2 * Math.PI * i / count - Math.PI / 4;
            double x = Math.Round((cx + r * Math.Cos(angle)) / GridSize) * GridSize;
            double y = Math.Round((cy + r * Math.Sin(angle)) / GridSize) * GridSize;
            _points.Add(new Point(
                Math.Max(0, Math.Min(x, 250)),
                Math.Max(0, Math.Min(y, 200))));

            var knob = new Ellipse
            {
                Width  = 26, Height = 26,
                Fill   = new SolidColorBrush(Color.FromRgb(28, 176, 246)),
                Stroke = Brushes.White, StrokeThickness = 4,
                Cursor = Cursors.Hand
            };
            knob.Effect = new DropShadowEffect
            {
                Color = Colors.Black, BlurRadius = 8, Opacity = 0.18, ShadowDepth = 1
            };

            int idx = i;
            knob.MouseLeftButtonDown += (s, ev) =>
            {
                _draggedNode = idx;
                ((UIElement)s).CaptureMouse();
                ev.Handled = true;
            };
            knob.MouseLeftButtonUp += (s, ev) =>
            {
                _draggedNode = -1;
                ((UIElement)s).ReleaseMouseCapture();
                AlignToGrid();
                VerifyDrawing();
                ev.Handled = true;
            };

            _knobs.Add(knob);
            GraphCanvas.Children.Add(knob);
        }
        DrawUpdate();
    }

    private void BtnAddDot_Click(object sender, RoutedEventArgs e)
    {
        if (_points.Count >= 8) return;
        ResetShape(_points.Count + 1);
        VerifyDrawing();
    }

    private void BtnRemoveDot_Click(object sender, RoutedEventArgs e)
    {
        if (_points.Count <= 3) return;
        ResetShape(_points.Count - 1);
        VerifyDrawing();
    }

    private void GraphCanvas_MouseMove(object sender, MouseEventArgs e)
    {
        if (_draggedNode == -1) return;
        var pos = e.GetPosition(GraphCanvas);
        _points[_draggedNode] = new Point(
            Math.Max(0, Math.Min(pos.X, 250)),
            Math.Max(0, Math.Min(pos.Y, 200)));
        DrawUpdate();
        VerifyDrawing();
    }

    private void AlignToGrid()
    {
        for (int i = 0; i < _points.Count; i++)
        {
            double gx = Math.Round(_points[i].X / GridSize) * GridSize;
            double gy = Math.Round(_points[i].Y / GridSize) * GridSize;
            _points[i] = new Point(
                Math.Max(0, Math.Min(gx, 250)),
                Math.Max(0, Math.Min(gy, 200)));
        }
        DrawUpdate();
    }

    private void DrawUpdate()
    {
        var col = new PointCollection();
        for (int i = 0; i < _points.Count; i++)
        {
            col.Add(_points[i]);
            Canvas.SetLeft(_knobs[i], _points[i].X - 13);
            Canvas.SetTop(_knobs[i],  _points[i].Y - 13);
        }
        _polygon.Points = col;
    }

    private List<Point> GetSortedPoints()
    {
        if (_points.Count != 4) return _points.ToList();
        var byY    = _points.OrderBy(p => p.Y).ToList();
        var top    = byY.Take(2).OrderBy(p => p.X).ToList();
        var bottom = byY.Skip(2).OrderBy(p => p.X).ToList();
        return new List<Point> { top[0], top[1], bottom[1], bottom[0] };
    }

    private bool IsRectangle()
    {
        if (_points.Count != 4) return false;
        var p = GetSortedPoints();
        return Math.Abs(p[0].Y - p[1].Y) < 1 &&
               Math.Abs(p[2].Y - p[3].Y) < 1 &&
               Math.Abs(p[0].X - p[3].X) < 1 &&
               Math.Abs(p[1].X - p[2].X) < 1 &&
               p[0].X < p[1].X && p[0].Y < p[2].Y;
    }

    private void VerifyDrawing()
    {
        if (_currentTask == null) return;
        if (_feedbackState == FeedbackState.Correct) return;
        // В режиме BySides нет интерактивного рисования
        if (_currentTask.MeasureMode == MeasureMode.BySides) return;

        if (!IsRectangle())
        {
            SetFeedback(null, "Постройте прямоугольник — все углы должны быть 90°");
            return;
        }

        var pts = GetSortedPoints();
        int gw = (int)Math.Round((pts[1].X - pts[0].X) / GridSize);
        int gh = (int)Math.Round((pts[3].Y - pts[0].Y) / GridSize);

        if (gw <= 0 || gh <= 0)
        {
            SetFeedback(null, "Размеры не могут быть равны 0");
            return;
        }

        bool correct = _validator.ValidateDrawing(_currentTask, gw, gh);

        if (correct)
            SetFeedback(null, $"Отлично! Нажмите ПРОВЕРИТЬ ({gw}x{gh})");
        else if (_currentTask.Type == TaskType.DrawByTargetPerimeter)
            SetFeedback(null, $"Периметр: {2 * (gw + gh)} (нужно {_currentTask.CorrectAnswer})");
        else if (_currentTask.Type == TaskType.DrawByTargetArea)
            SetFeedback(null, $"Площадь: {gw * gh} (нужно {_currentTask.CorrectAnswer})");
        else
            SetFeedback(null, $"Стороны: {gw}x{gh} (нужно {_currentTask.Rectangle.Width}x{_currentTask.Rectangle.Height})");
    }

    // ══════════════════════════════════════════════════════════════════
    //  UI-ПОМОЩНИКИ
    // ══════════════════════════════════════════════════════════════════
    private void SetFeedback(bool? isCorrect, string text)
    {
        if (!_isInitialized) return;
        if (FeedbackBg == null || TxtFeedback == null) return;

        bool dark = RbThemeDark?.IsChecked == true;

        if (isCorrect == null)
        {
            FeedbackBg.Background = dark
                ? new SolidColorBrush(Color.FromRgb(40, 40, 55))
                : new SolidColorBrush(Color.FromRgb(247, 249, 252));
            TxtFeedback.Text = text;
            TxtFeedback.Foreground = dark
                ? Brushes.White
                : new SolidColorBrush(Color.FromRgb(75, 75, 75));
        }
        else if (isCorrect == true)
        {
            FeedbackBg.Background  = new SolidColorBrush(Color.FromRgb(212, 245, 185));
            TxtFeedback.Text       = "✔  " + text;
            TxtFeedback.Foreground = new SolidColorBrush(Color.FromRgb(76, 173, 0));
        }
        else
        {
            FeedbackBg.Background  = new SolidColorBrush(Color.FromRgb(255, 224, 224));
            TxtFeedback.Text       = "✘  " + text;
            TxtFeedback.Foreground = new SolidColorBrush(Color.FromRgb(220, 50, 50));
        }
    }

    private void UpdateStatsUI()
    {
        if (!_isInitialized) return;
        if (TxtLives == null || ProgressBar == null) return;

        bool inf = _session.InfinityLives;
        TxtLives.Text = inf
            ? "♥ ∞"
            : (_session.Lives > 0
                ? string.Concat(Enumerable.Repeat("♥", _session.Lives))
                : "♡");
        ProgressBar.Value = _session.CurrentTaskCount * 10;
    }

    // ══════════════════════════════════════════════════════════════════
    //  ГОРЯЧИЕ КЛАВИШИ
    // ══════════════════════════════════════════════════════════════════
    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Enter:
                BtnVerify_Click(this, new RoutedEventArgs());
                break;
            case Key.R:
                BtnStart_Click(this, new RoutedEventArgs());
                break;
            case Key.F1:
                MessageBox.Show(
                    "ГОРЯЧИЕ КЛАВИШИ:\n\n" +
                    "F1    — Эта справка\n" +
                    "R     — Новая задача\n" +
                    "Enter — Проверить ответ\n\n" +
                    "КОМАНДНАЯ СТРОКА:\n" +
                    "  --demo / -d                Запуск в режиме CLI\n" +
                    "  --demo --measure ByPoints|BySides\n" +
                    "  --demo --mode Learning|Quiz\n" +
                    "  --demo --count N           Кол-во заданий\n" +
                    "  --help / -h / /?           Справка по CLI\n\n" +
                    "Настройки (тема, режимы, жизни) сохраняются автоматически.",
                    "Справка", MessageBoxButton.OK, MessageBoxImage.Information);
                break;
        }
    }
}