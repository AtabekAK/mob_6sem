using FlashCards.Core.Enums;
using FlashCards.Core.Events;
using FlashCards.Core.Models;

namespace FlashCards.Core.Services;

public interface ISessionStrategy
{
    GameMode Mode { get; }
    List<FlashCard> BuildQueue(Deck deck);
}

public class ClassicStrategy : ISessionStrategy
{
    public GameMode Mode => GameMode.Classic;

    public List<FlashCard> BuildQueue(Deck deck)
    {
        var queue = new List<FlashCard>(deck.Cards);
        ShuffleInPlace(queue);
        return queue;
    }

    public static void ShuffleInPlace(List<FlashCard> list)
    {
        var rng = Random.Shared;
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}

public class QuizStrategy : ISessionStrategy
{
    public GameMode Mode => GameMode.Quiz;

    public List<FlashCard> BuildQueue(Deck deck)
    {
        var queue = new List<FlashCard>(deck.Cards);
        ClassicStrategy.ShuffleInPlace(queue);
        return queue;
    }
}

public class RepeatStrategy : ISessionStrategy
{
    public GameMode Mode => GameMode.Repeat;

    public List<FlashCard> BuildQueue(Deck deck)
    {
        var queue = deck.Cards.Where(c => c.Status == CardStatus.NeedRepeat).ToList();
        ClassicStrategy.ShuffleInPlace(queue);
        return queue;
    }
}

public class SessionEngine
{
    public event EventHandler<CardFlippedEventArgs>? CardFlipped;
    public event EventHandler<ProgressChangedEventArgs>? ProgressChanged;
    public event EventHandler<SessionCompletedEventArgs>? SessionCompleted;

    public StudySession? CurrentSession { get; private set; }

    private readonly Dictionary<GameMode, ISessionStrategy> _strategies = new()
    {
        { GameMode.Classic, new ClassicStrategy() },
        { GameMode.Quiz, new QuizStrategy() },
        { GameMode.Repeat, new RepeatStrategy() }
    };

    public StudySession StartSession(Deck deck, GameMode mode)
    {
        if (!_strategies.TryGetValue(mode, out var strategy))
            throw new ArgumentException($"Неизвестный режим: {mode}");

        var queue = strategy.BuildQueue(deck);
        var session = new StudySession(deck, mode, queue);
        CurrentSession = session;
        return session;
    }

    public FlashCard? FlipCard()
    {
        if (CurrentSession == null || CurrentSession.IsFinished)
            return null;

        var card = CurrentSession.CurrentCard!;
        CardFlipped?.Invoke(this, new CardFlippedEventArgs(card, isAnswerVisible: true));
        return card;
    }

    public void AnswerCard(bool wasKnown)
    {
        if (CurrentSession == null || CurrentSession.IsFinished)
            return;

        var session = CurrentSession;
        var card = session.CurrentCard!;

        if (wasKnown)
        {
            card.MarkKnown();
            session.KnownCount++;
        }
        else
        {
            card.MarkNeedRepeat();
            session.NeedRepeatCount++;
        }

        session.CurrentIndex++;

        ProgressChanged?.Invoke(this, new ProgressChangedEventArgs(
            session.CurrentIndex, session.Total, session.KnownCount, session.NeedRepeatCount));

        if (session.IsFinished)
        {
            var duration = DateTime.UtcNow - session.StartedAt;
            SessionCompleted?.Invoke(this, new SessionCompletedEventArgs(
                session.Total, session.KnownCount, session.NeedRepeatCount, duration));
        }
    }
}
