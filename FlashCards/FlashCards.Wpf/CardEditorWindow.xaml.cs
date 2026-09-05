using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using FlashCards.Core.Models;
using FlashCards.Core.Services;

namespace FlashCards.Wpf;

public partial class CardEditorWindow : Window
{
    private readonly JsonDeckRepository _repo;
    private Deck? _currentDeck;
    private FlashCard? _selectedCard;

    public CardEditorWindow(JsonDeckRepository repo)
    {
        InitializeComponent();
        _repo = repo;
        LoadCategories();
    }

    private void LoadCategories()
    {
        var categories = _repo.GetAvailableCategories().ToList();
        CategoryCombo.ItemsSource = categories;
        if (categories.Count > 0)
            CategoryCombo.SelectedIndex = 0;
    }

    private void CategoryCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CategoryCombo.SelectedItem is string category)
            LoadDeck(category);
    }

    private void LoadDeck(string category)
    {
        try
        {
            _currentDeck = _repo.LoadDeck(category);
            RefreshList();
            StatusLabel.Text = $"Загружено: {_currentDeck.Count} карточек";
        }
        catch (Exception ex)
        {
            StatusLabel.Text = $"Ошибка: {ex.Message}";
            StatusLabel.Foreground = System.Windows.Media.Brushes.Red;
        }
    }

    private void RefreshList()
    {
        CardsList.ItemsSource = null;
        CardsList.ItemsSource = _currentDeck?.Cards;
    }

    private void CardsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CardsList.SelectedItem is FlashCard card)
        {
            _selectedCard = card;
            QuestionBox.Text = card.Question;
            AnswerBox.Text = card.Answer;
            HintBox.Text = card.Hint ?? "";
        }
    }

    private void AddButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDeck == null)
        {
            SetStatus("Сначала выберите или создайте категорию.", false);
            return;
        }

        var q = QuestionBox.Text.Trim();
        var a = AnswerBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(q) || string.IsNullOrWhiteSpace(a))
        {
            SetStatus("Заполните Вопрос и Ответ.", false);
            return;
        }

        var card = new FlashCard
        {
            Question = q,
            Answer = a,
            Hint = string.IsNullOrWhiteSpace(HintBox.Text) ? null : HintBox.Text.Trim()
        };

        _currentDeck.Cards.Add(card);
        RefreshList();
        ClearFields();
        SetStatus($"Добавлена карточка. Всего: {_currentDeck.Count}", true);
    }

    private void SaveCardButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedCard == null)
        {
            SetStatus("Выберите карточку в списке.", false);
            return;
        }

        var q = QuestionBox.Text.Trim();
        var a = AnswerBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(q) || string.IsNullOrWhiteSpace(a))
        {
            SetStatus("Заполните Вопрос и Ответ.", false);
            return;
        }

        _selectedCard.Question = q;
        _selectedCard.Answer = a;
        _selectedCard.Hint = string.IsNullOrWhiteSpace(HintBox.Text) ? null : HintBox.Text.Trim();

        RefreshList();
        SetStatus("Карточка обновлена.", true);
    }

    private void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDeck == null || _selectedCard == null)
        {
            SetStatus("Выберите карточку для удаления.", false);
            return;
        }

        var result = MessageBox.Show(
            $"Удалить карточку «{_selectedCard.Question}»?",
            "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning);

        if (result == MessageBoxResult.Yes)
        {
            _currentDeck.Cards.Remove(_selectedCard);
            _selectedCard = null;
            ClearFields();
            RefreshList();
            SetStatus($"Удалено. Осталось: {_currentDeck.Count}", true);
        }
    }

    private void ClearButton_Click(object sender, RoutedEventArgs e)
    {
        ClearFields();
        _selectedCard = null;
        CardsList.SelectedItem = null;
    }

    private void CreateCategoryButton_Click(object sender, RoutedEventArgs e)
    {
        var name = NewCategoryBox.Text.Trim().ToLower();
        if (string.IsNullOrWhiteSpace(name))
        {
            SetStatus("Введите имя новой категории.", false);
            return;
        }

        var newDeck = new Deck { Name = name, Cards = new List<FlashCard>() };
        _repo.SaveDeck(newDeck);

        LoadCategories();
        CategoryCombo.SelectedItem = name;
        NewCategoryBox.Text = "";
        SetStatus($"Категория «{name}» создана.", true);
    }

    private void SaveDeckButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDeck == null)
        {
            SetStatus("Нет открытой колоды.", false);
            return;
        }

        _repo.SaveDeck(_currentDeck);
        SetStatus($"Колода «{_currentDeck.Name}» сохранена ({_currentDeck.Count} карточек).", true);
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
            Close();
        if (e.Key == Key.F1)
            MessageBox.Show("Редактор карточек:\n\nВыберите категорию → выберите карточку → редактируйте поля → Сохранить изменения.\nДля новой карточки заполните поля и нажмите «Добавить новую».\nEsc — закрыть окно.", "Справка", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void ClearFields()
    {
        QuestionBox.Text = "";
        AnswerBox.Text = "";
        HintBox.Text = "";
    }

    private void SetStatus(string msg, bool ok)
    {
        StatusLabel.Text = msg;
        StatusLabel.Foreground = ok
            ? System.Windows.Media.Brushes.Green
            : System.Windows.Media.Brushes.Red;
    }
}
