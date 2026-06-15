using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using FlashCards.Core.Enums;
using FlashCards.Core.Models;
using FlashCards.Core.Services;

namespace FlashCards.Wpf;

public class CardStatRow
{
    public string Question { get; set; } = "";
    public string Answer { get; set; } = "";
    public string Status { get; set; } = "";
    public int TimesShown { get; set; }
    public int TimesKnown { get; set; }
    public string SuccessRate { get; set; } = "";
}

public partial class StatisticsWindow : Window
{
    private readonly JsonDeckRepository _repo;

    public StatisticsWindow(JsonDeckRepository repo)
    {
        InitializeComponent();
        _repo = repo;
        LoadCategories();
    }

    private void LoadCategories()
    {
        var cats = _repo.GetAvailableCategories().ToList();
        CategoryCombo.ItemsSource = cats;
        if (cats.Count > 0)
            CategoryCombo.SelectedIndex = 0;
    }

    private void CategoryCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CategoryCombo.SelectedItem is string category)
            LoadStats(category);
    }

    private void LoadStats(string category)
    {
        try
        {
            var deck = _repo.LoadDeck(category);

            var rows = deck.Cards.Select(c => new CardStatRow
            {
                Question = c.Question,
                Answer = c.Answer,
                Status = c.Status switch
                {
                    CardStatus.Known => "✓ Знал",
                    CardStatus.NeedRepeat => "✗ Повтор",
                    _ => "— Новая"
                },
                TimesShown = c.TimesShown,
                TimesKnown = c.TimesKnown,
                SuccessRate = c.TimesShown == 0
                    ? "—"
                    : $"{(double)c.TimesKnown / c.TimesShown * 100:F0}%"
            }).ToList();

            StatsGrid.ItemsSource = rows;

            int total = deck.Count;
            int known = deck.Cards.Count(c => c.Status == CardStatus.Known);
            int needRepeat = deck.Cards.Count(c => c.Status == CardStatus.NeedRepeat);
            int notStudied = deck.Cards.Count(c => c.Status == CardStatus.NotStudied);

            SummaryText.Text = $"Всего: {total}  |  ✓ Знал: {known}  |  ✗ Повтор: {needRepeat}  |  — Новых: {notStudied}";
        }
        catch (Exception ex)
        {
            SummaryText.Text = $"Ошибка: {ex.Message}";
        }
    }

    private void ResetButton_Click(object sender, RoutedEventArgs e)
    {
        if (CategoryCombo.SelectedItem is not string category)
            return;

        var result = MessageBox.Show(
            $"Сбросить статистику для колоды «{category}»?\nСтатусы и счётчики всех карточек обнулятся.",
            "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning);

        if (result != MessageBoxResult.Yes)
            return;

        try
        {
            var deck = _repo.LoadDeck(category);
            foreach (var card in deck.Cards)
            {
                card.Status = FlashCards.Core.Enums.CardStatus.NotStudied;
                card.TimesShown = 0;
                card.TimesKnown = 0;
            }
            _repo.SaveDeck(deck);
            LoadStats(category);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) Close();
    }
}
