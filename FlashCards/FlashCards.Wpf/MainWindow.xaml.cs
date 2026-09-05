using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using FlashCards.Core.Enums;
using FlashCards.Core.Events;
using FlashCards.Core.Models;
using FlashCards.Core.Services;
using FlashCards.Core.Settings;

namespace FlashCards.Wpf;

public partial class MainWindow : Window
{
    private readonly AppSettings _settings;
    private readonly JsonDeckRepository _repo;
    private readonly SessionEngine _engine;
    private readonly QuizGenerator _quizGen = new();

    private Deck? _currentDeck;
    private bool _isFlipped;
    private List<QuizOption>? _currentOptions;

    public MainWindow()
    {
        InitializeComponent();

        _settings = AppSettings.Load();
        _repo = new JsonDeckRepository();
        _engine = new SessionEngine();

        _engine.ProgressChanged += Engine_ProgressChanged;
        _engine.SessionCompleted += Engine_SessionCompleted;

        LoadCategories();
        ApplySettingsToUi();
        ApplyTheme(_settings.Theme);
        ApplyLanguage(_settings.Language);
    }

    private void LoadCategories()
    {
        var categories = _repo.GetAvailableCategories().ToList();
        CategoryCombo.ItemsSource = categories;

        if (categories.Contains(_settings.LastCategory))
            CategoryCombo.SelectedItem = _settings.LastCategory;
        else if (categories.Count > 0)
            CategoryCombo.SelectedIndex = 0;
    }

    private void ApplySettingsToUi()
    {
        foreach (ComboBoxItem item in ModeCombo.Items)
        {
            if ((string)item.Tag == _settings.DefaultMode.ToString())
            {
                ModeCombo.SelectedItem = item;
                break;
            }
        }
        if (ModeCombo.SelectedItem == null)
            ModeCombo.SelectedIndex = 0;

        foreach (ComboBoxItem item in ThemeCombo.Items)
        {
            if ((string)item.Tag == _settings.Theme.ToString())
            {
                ThemeCombo.SelectedItem = item;
                break;
            }
        }

        foreach (ComboBoxItem item in LangCombo.Items)
        {
            if ((string)item.Tag == _settings.Language.ToString())
            {
                LangCombo.SelectedItem = item;
                break;
            }
        }
    }

    private void ApplyTheme(AppTheme theme)
    {
        Color bg, fg, card;

        if (theme == AppTheme.Dark)
        {
            bg = Color.FromRgb(0x1E, 0x1E, 0x1E);
            fg = Color.FromRgb(0xF0, 0xF0, 0xF0);
            card = Color.FromRgb(0x2D, 0x2D, 0x2D);
        }
        else
        {
            bg = Color.FromRgb(0xFF, 0xFF, 0xFF);
            fg = Color.FromRgb(0x20, 0x20, 0x20);
            card = Color.FromRgb(0xF0, 0xF0, 0xF0);
        }

        Resources["BgBrush"] = new SolidColorBrush(bg);
        Resources["FgBrush"] = new SolidColorBrush(fg);
        Resources["CardBrush"] = new SolidColorBrush(card);
    }

    private void ApplyLanguage(AppLanguage lang)
    {
        bool ru = lang == AppLanguage.Ru;

        CategoryLabel.Text = ru ? "Категория:" : "Category:";
        ModeLabel.Text = ru ? "Режим:" : "Mode:";
        ThemeLabel.Text = ru ? "Тема:" : "Theme:";
        LangLabel.Text = ru ? "Язык:" : "Language:";

        StartButton.Content = ru ? "Начать заново (R)" : "Restart (R)";
        HelpButton.Content = ru ? "Справка (F1)" : "Help (F1)";
        FlipButton.Content = ru ? "Перевернуть (Space)" : "Flip (Space)";
        KnownButton.Content = ru ? "Знал" : "Knew it";
        UnknownButton.Content = ru ? "Не знал" : "Didn't know";

        if (_engine.CurrentSession == null)
        {
            StatusText.Text = ru
                ? "Выберите категорию и режим, затем нажмите R"
                : "Select a category and mode, then press R";
        }
    }

    private void CategoryCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CategoryCombo.SelectedItem is string category)
        {
            _settings.LastCategory = category;
        }
    }

    private void ModeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ModeCombo.SelectedItem is ComboBoxItem item && Enum.TryParse<GameMode>((string)item.Tag, out var mode))
        {
            _settings.DefaultMode = mode;
            UpdateModeControlsVisibility(mode);
        }
    }

    private void ThemeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ThemeCombo.SelectedItem is ComboBoxItem item && Enum.TryParse<AppTheme>((string)item.Tag, out var theme))
        {
            _settings.Theme = theme;
            ApplyTheme(theme);
        }
    }

    private void LangCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LangCombo.SelectedItem is ComboBoxItem item && Enum.TryParse<AppLanguage>((string)item.Tag, out var lang))
        {
            _settings.Language = lang;
            ApplyLanguage(lang);
        }
    }

    private void UpdateModeControlsVisibility(GameMode mode)
    {
        ClassicControls.Visibility = mode == GameMode.Quiz ? Visibility.Collapsed : Visibility.Visible;
        QuizOptionsPanel.Visibility = Visibility.Collapsed;
    }

    private void StartButton_Click(object sender, RoutedEventArgs e) => StartSession();

    private void StartSession()
    {
        if (CategoryCombo.SelectedItem is not string category)
        {
            ResultText.Text = "Выберите категорию.";
            return;
        }

        if (ModeCombo.SelectedItem is not ComboBoxItem modeItem ||
            !Enum.TryParse<GameMode>((string)modeItem.Tag, out var mode))
        {
            ResultText.Text = "Выберите режим.";
            return;
        }

        try
        {
            _currentDeck = _repo.LoadDeck(category);
        }
        catch (Exception ex)
        {
            ResultText.Text = $"Ошибка загрузки колоды: {ex.Message}";
            return;
        }

        if (_currentDeck.Count == 0)
        {
            ResultText.Text = "Колода пуста.";
            return;
        }

        if (mode == GameMode.Repeat && !_currentDeck.GetByStatus(CardStatus.NeedRepeat).Any())
        {
            bool ru = _settings.Language == AppLanguage.Ru;
            ResultText.Text = ru
                ? "Нет карточек для повторения."
                : "No cards to repeat.";
            return;
        }

        var session = _engine.StartSession(_currentDeck, mode);

        ResultText.Text = "";
        UpdateModeControlsVisibility(mode);
        ShowCurrentCard();
        UpdateProgress();
    }

    private void ShowCurrentCard()
    {
        var session = _engine.CurrentSession;
        if (session == null || session.IsFinished)
            return;

        var card = session.CurrentCard!;
        bool ru = _settings.Language == AppLanguage.Ru;

        StatusText.Text = ru ? $"Карточка {session.CurrentIndex + 1} из {session.Total}" : $"Card {session.CurrentIndex + 1} of {session.Total}";
        QuestionText.Text = card.Question;
        HintText.Text = string.IsNullOrWhiteSpace(card.Hint) ? "" : (ru ? $"Подсказка: {card.Hint}" : $"Hint: {card.Hint}");

        AnswerText.Visibility = Visibility.Collapsed;
        AnswerText.Text = "";
        _isFlipped = false;

        if (session.Mode == GameMode.Quiz)
        {
            QuizOptionsPanel.Visibility = Visibility.Visible;
            _currentOptions = _quizGen.GenerateOptions(card, _currentDeck!);

            var buttons = new[] { QuizOption1, QuizOption2, QuizOption3, QuizOption4 };
            for (int i = 0; i < buttons.Length; i++)
            {
                if (i < _currentOptions.Count)
                {
                    buttons[i].Content = _currentOptions[i].Text;
                    buttons[i].Visibility = Visibility.Visible;
                    buttons[i].IsEnabled = true;
                    buttons[i].ClearValue(Control.BackgroundProperty);
                }
                else
                {
                    buttons[i].Visibility = Visibility.Collapsed;
                }
            }
        }
        else
        {
            QuizOptionsPanel.Visibility = Visibility.Collapsed;
            KnownButton.IsEnabled = false;
            UnknownButton.IsEnabled = false;
            FlipButton.IsEnabled = true;
        }
    }

    private void FlipButton_Click(object sender, RoutedEventArgs e) => FlipCard();

    private void FlipCard()
    {
        var session = _engine.CurrentSession;
        if (session == null || session.IsFinished || _isFlipped)
            return;

        var card = _engine.FlipCard();
        if (card == null)
            return;

        AnswerText.Text = card.Answer;
        AnswerText.Visibility = Visibility.Visible;
        _isFlipped = true;

        KnownButton.IsEnabled = true;
        UnknownButton.IsEnabled = true;
        FlipButton.IsEnabled = false;
    }

    private void KnownButton_Click(object sender, RoutedEventArgs e) => AnswerCurrentCard(true);

    private void UnknownButton_Click(object sender, RoutedEventArgs e) => AnswerCurrentCard(false);

    private void AnswerCurrentCard(bool known)
    {
        var session = _engine.CurrentSession;
        if (session == null || session.IsFinished || !_isFlipped)
            return;

        _engine.AnswerCard(known);

        if (!session.IsFinished)
            ShowCurrentCard();
    }

    private void QuizOption_Click(object sender, RoutedEventArgs e)
    {
        var session = _engine.CurrentSession;
        if (session == null || session.IsFinished || _currentOptions == null)
            return;

        if (sender is not Button clickedButton)
            return;

        var clickedText = clickedButton.Content.ToString();
        var chosen = _currentOptions.FirstOrDefault(o => o.Text == clickedText);
        if (chosen == null)
            return;

        bool ru = _settings.Language == AppLanguage.Ru;
        var card = session.CurrentCard!;

        var buttons = new[] { QuizOption1, QuizOption2, QuizOption3, QuizOption4 };
        foreach (var btn in buttons)
            btn.IsEnabled = false;

        foreach (var btn in buttons)
        {
            var opt = _currentOptions.FirstOrDefault(o => o.Text == btn.Content.ToString());
            if (opt == null) continue;

            if (opt.IsCorrect)
                btn.Background = Brushes.LightGreen;
            else if (btn == clickedButton && !chosen.IsCorrect)
                btn.Background = Brushes.LightCoral;
        }

        AnswerText.Text = (chosen.IsCorrect ? (ru ? "Верно! " : "Correct! ") : (ru ? "Неверно. " : "Wrong. ")) +
                           (ru ? $"Ответ: {card.Answer}" : $"Answer: {card.Answer}");
        AnswerText.Visibility = Visibility.Visible;

        _engine.AnswerCard(chosen.IsCorrect);

        if (!session.IsFinished)
        {
            Dispatcher.InvokeAsync(async () =>
            {
                await System.Threading.Tasks.Task.Delay(900);
                ShowCurrentCard();
            });
        }
    }

    private void Engine_ProgressChanged(object? sender, ProgressChangedEventArgs e)
    {
        Dispatcher.Invoke(UpdateProgress);
    }

    private void UpdateProgress()
    {
        var session = _engine.CurrentSession;
        if (session == null)
        {
            ProgressBarControl.Value = 0;
            ProgressText.Text = "0/0";
            return;
        }

        ProgressBarControl.Value = session.Total == 0 ? 0 : (double)session.CurrentIndex / session.Total * 100.0;
        ProgressText.Text = $"{session.CurrentIndex}/{session.Total}";
    }

    private void Engine_SessionCompleted(object? sender, SessionCompletedEventArgs e)
    {
        Dispatcher.Invoke(() =>
        {
            bool ru = _settings.Language == AppLanguage.Ru;

            ResultText.Text = ru
                ? $"Сессия завершена! Знал: {e.KnownCount} из {e.TotalCards} ({e.SuccessPercent:F1}%)"
                : $"Session complete! Knew: {e.KnownCount} of {e.TotalCards} ({e.SuccessPercent:F1}%)";

            StatusText.Text = ru ? "Нажмите R чтобы начать заново" : "Press R to restart";
            QuestionText.Text = "";
            HintText.Text = "";
            AnswerText.Visibility = Visibility.Collapsed;
            QuizOptionsPanel.Visibility = Visibility.Collapsed;
            ClassicControls.Visibility = Visibility.Collapsed;

            if (_currentDeck != null)
                _repo.SaveDeck(_currentDeck);
        });
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.F1:
                ShowHelp();
                e.Handled = true;
                break;

            case Key.Space:
                if (_engine.CurrentSession != null &&
                    _engine.CurrentSession.Mode != GameMode.Quiz &&
                    !_isFlipped && !_engine.CurrentSession.IsFinished)
                {
                    FlipCard();
                    e.Handled = true;
                }
                break;

            case Key.Enter:
                var session = _engine.CurrentSession;
                if (session != null && session.Mode != GameMode.Quiz && _isFlipped && !session.IsFinished)
                {
                    AnswerCurrentCard(true);
                    e.Handled = true;
                }
                break;

            case Key.R:
                StartSession();
                e.Handled = true;
                break;
        }
    }

    private void HelpButton_Click(object sender, RoutedEventArgs e) => ShowHelp();

    private void ShowHelp()
    {
        bool ru = _settings.Language == AppLanguage.Ru;

        string text = ru ? @"FlashCards — справка

Горячие клавиши:
  F1     — эта справка
  Space  — перевернуть карточку (Classic)
  Enter  — отметить ""Знал"" (Classic, после переворота)
  R      — начать новую сессию

Режимы:
  Classic — переворот карточки, оценка себя
  Quiz    — выбор из 4 вариантов ответа
  Repeat  — повтор карточек, отмеченных ""Не знал""

Параметры командной строки (CLI):
  --category <имя>   категория карточек
  --mode <режим>     Classic | Quiz | Repeat
  --count <число>    ограничить количество карточек
  --list             показать категории и выйти
  --help             показать справку и выйти"
        : @"FlashCards — Help

Hotkeys:
  F1     — this help
  Space  — flip card (Classic)
  Enter  — mark ""Knew it"" (Classic, after flip)
  R      — start a new session

Modes:
  Classic — flip the card, self-assess
  Quiz    — choose from 4 answer options
  Repeat  — repeat cards marked ""Didn't know""

CLI parameters:
  --category <name>  card category
  --mode <mode>       Classic | Quiz | Repeat
  --count <n>         limit number of cards
  --list              show categories and exit
  --help              show help and exit";

        MessageBox.Show(text, ru ? "Справка" : "Help", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void EditorButton_Click(object sender, RoutedEventArgs e)
    {
        var editor = new CardEditorWindow(_repo) { Owner = this };
        editor.ShowDialog();
        LoadCategories();
    }

    private void StatsButton_Click(object sender, RoutedEventArgs e)
    {
        var stats = new StatisticsWindow(_repo) { Owner = this };
        stats.ShowDialog();
    }

    private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        _settings.Save();
    }
}


