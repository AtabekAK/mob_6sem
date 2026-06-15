using FlashCards.Core.Models;

namespace FlashCards.Core.Services;

public class QuizOption
{
    public string Text { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
}

public class QuizGenerator
{
    private readonly Random _rng = Random.Shared;

    public List<QuizOption> GenerateOptions(FlashCard correctCard, Deck deck, int optionsCount = 4)
    {
        var options = new List<QuizOption>
        {
            new QuizOption { Text = correctCard.Answer, IsCorrect = true }
        };

        var distractors = deck.Cards
            .Where(c => c.Id != correctCard.Id && c.Answer != correctCard.Answer)
            .Select(c => c.Answer)
            .Distinct()
            .OrderBy(_ => _rng.Next())
            .Take(optionsCount - 1)
            .ToList();

        foreach (var d in distractors)
        {
            options.Add(new QuizOption { Text = d, IsCorrect = false });
        }

        while (options.Count < optionsCount && deck.Cards.Count > 0)
        {
            var filler = deck.Cards[_rng.Next(deck.Cards.Count)].Answer;
            if (!options.Any(o => o.Text == filler))
                options.Add(new QuizOption { Text = filler, IsCorrect = false });
            else
                break;
        }

        return options.OrderBy(_ => _rng.Next()).ToList();
    }
}
