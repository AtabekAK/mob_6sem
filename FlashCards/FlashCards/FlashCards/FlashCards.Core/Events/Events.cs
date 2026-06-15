using FlashCards.Core.Enums;

namespace FlashCards.Core.Events;

public class CardFlippedEventArgs : EventArgs
{
    public FlashCards.Core.Models.FlashCard Card { get; }
    public bool IsAnswerVisible { get; }

    public CardFlippedEventArgs(FlashCards.Core.Models.FlashCard card, bool isAnswerVisible)
    {
        Card = card;
        IsAnswerVisible = isAnswerVisible;
    }
}

public class ProgressChangedEventArgs : EventArgs
{
    public int CurrentIndex { get; }
    public int TotalCards { get; }
    public int KnownCount { get; }
    public int NeedRepeatCount { get; }

    public ProgressChangedEventArgs(int currentIndex, int totalCards, int knownCount, int needRepeatCount)
    {
        CurrentIndex = currentIndex;
        TotalCards = totalCards;
        KnownCount = knownCount;
        NeedRepeatCount = needRepeatCount;
    }

    public double PercentComplete => TotalCards == 0 ? 0 : (double)(CurrentIndex) / TotalCards * 100.0;
}

public class SessionCompletedEventArgs : EventArgs
{
    public int TotalCards { get; }
    public int KnownCount { get; }
    public int NeedRepeatCount { get; }
    public TimeSpan Duration { get; }

    public SessionCompletedEventArgs(int totalCards, int knownCount, int needRepeatCount, TimeSpan duration)
    {
        TotalCards = totalCards;
        KnownCount = knownCount;
        NeedRepeatCount = needRepeatCount;
        Duration = duration;
    }

    public double SuccessPercent => TotalCards == 0 ? 0 : (double)KnownCount / TotalCards * 100.0;
}
