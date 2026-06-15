using FlashCards.Core.Enums;

namespace FlashCards.Core.Models;

public abstract class BaseCard
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Question { get; set; } = string.Empty;
    public string Answer { get; set; } = string.Empty;

    public abstract string Describe();
}

public class FlashCard : BaseCard
{
    public string? Hint { get; set; }
    public CardStatus Status { get; set; } = CardStatus.NotStudied;
    public int TimesShown { get; set; }
    public int TimesKnown { get; set; }

    public override string Describe()
    {
        var hintPart = string.IsNullOrWhiteSpace(Hint) ? "" : $" (подсказка: {Hint})";
        return $"{Question} -> {Answer}{hintPart}";
    }

    public void MarkKnown()
    {
        Status = CardStatus.Known;
        TimesShown++;
        TimesKnown++;
    }

    public void MarkNeedRepeat()
    {
        Status = CardStatus.NeedRepeat;
        TimesShown++;
    }
}

public class Deck
{
    public string Name { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public List<FlashCard> Cards { get; set; } = new();

    public int Count => Cards.Count;

    public IEnumerable<FlashCard> GetByStatus(CardStatus status) =>
        Cards.Where(c => c.Status == status);

    public void Shuffle()
    {
        var rng = Random.Shared;
        for (int i = Cards.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (Cards[i], Cards[j]) = (Cards[j], Cards[i]);
        }
    }
}

public class StudySession
{
    public Deck Deck { get; }
    public GameMode Mode { get; }
    public List<FlashCard> Queue { get; }
    public int CurrentIndex { get; set; }
    public int KnownCount { get; set; }
    public int NeedRepeatCount { get; set; }
    public DateTime StartedAt { get; }

    public StudySession(Deck deck, GameMode mode, List<FlashCard> queue)
    {
        Deck = deck;
        Mode = mode;
        Queue = queue;
        StartedAt = DateTime.UtcNow;
    }

    public bool IsFinished => CurrentIndex >= Queue.Count;

    public FlashCard? CurrentCard => IsFinished ? null : Queue[CurrentIndex];

    public int Total => Queue.Count;
}
