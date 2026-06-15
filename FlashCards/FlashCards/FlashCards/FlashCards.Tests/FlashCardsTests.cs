using FlashCards.Core.Enums;
using FlashCards.Core.Models;
using FlashCards.Core.Services;

namespace FlashCards.Tests;

public class ModelsTests
{
    private static Deck CreateDeck()
    {
        return new Deck
        {
            Name = "test",
            Cards = new List<FlashCard>
            {
                new FlashCard { Question = "apple", Answer = "яблоко", Hint = "фрукт" },
                new FlashCard { Question = "cat", Answer = "кошка", Hint = "животное" },
                new FlashCard { Question = "dog", Answer = "собака", Hint = "животное" },
                new FlashCard { Question = "book", Answer = "книга" }
            }
        };
    }

    [Fact]
    public void FlashCard_Describe_ContainsQuestionAndAnswer()
    {
        var card = new FlashCard { Question = "apple", Answer = "яблоко", Hint = "фрукт" };
        var description = card.Describe();

        Assert.Contains("apple", description);
        Assert.Contains("яблоко", description);
        Assert.Contains("фрукт", description);
    }

    [Fact]
    public void FlashCard_Describe_WithoutHint_DoesNotContainHintLabel()
    {
        var card = new FlashCard { Question = "book", Answer = "книга" };
        var description = card.Describe();

        Assert.DoesNotContain("подсказка", description);
    }

    [Fact]
    public void FlashCard_MarkKnown_SetsStatusAndCounters()
    {
        var card = new FlashCard { Question = "q", Answer = "a" };

        card.MarkKnown();

        Assert.Equal(CardStatus.Known, card.Status);
        Assert.Equal(1, card.TimesShown);
        Assert.Equal(1, card.TimesKnown);
    }

    [Fact]
    public void FlashCard_MarkNeedRepeat_SetsStatusWithoutIncreasingKnown()
    {
        var card = new FlashCard { Question = "q", Answer = "a" };

        card.MarkNeedRepeat();

        Assert.Equal(CardStatus.NeedRepeat, card.Status);
        Assert.Equal(1, card.TimesShown);
        Assert.Equal(0, card.TimesKnown);
    }

    [Fact]
    public void Deck_Count_ReturnsNumberOfCards()
    {
        var deck = CreateDeck();

        Assert.Equal(4, deck.Count);
    }

    [Fact]
    public void Deck_GetByStatus_ReturnsOnlyMatchingCards()
    {
        var deck = CreateDeck();
        deck.Cards[0].MarkNeedRepeat();
        deck.Cards[1].MarkKnown();

        var needRepeat = deck.GetByStatus(CardStatus.NeedRepeat).ToList();

        Assert.Single(needRepeat);
        Assert.Equal("apple", needRepeat[0].Question);
    }

    [Fact]
    public void Deck_Shuffle_KeepsAllCardsPresent()
    {
        var deck = CreateDeck();
        var originalQuestions = deck.Cards.Select(c => c.Question).OrderBy(q => q).ToList();

        deck.Shuffle();
        var shuffledQuestions = deck.Cards.Select(c => c.Question).OrderBy(q => q).ToList();

        Assert.Equal(originalQuestions, shuffledQuestions);
        Assert.Equal(4, deck.Cards.Count);
    }

    [Fact]
    public void StudySession_IsFinished_FalseWhenNotStarted()
    {
        var deck = CreateDeck();
        var session = new StudySession(deck, GameMode.Classic, new List<FlashCard>(deck.Cards));

        Assert.False(session.IsFinished);
        Assert.Equal(deck.Cards[0], session.CurrentCard);
    }

    [Fact]
    public void StudySession_IsFinished_TrueWhenIndexReachesTotal()
    {
        var deck = CreateDeck();
        var session = new StudySession(deck, GameMode.Classic, new List<FlashCard>(deck.Cards))
        {
            CurrentIndex = 4
        };

        Assert.True(session.IsFinished);
        Assert.Null(session.CurrentCard);
    }
}

public class SessionEngineTests
{
    private static Deck CreateDeck()
    {
        return new Deck
        {
            Name = "test",
            Cards = new List<FlashCard>
            {
                new FlashCard { Question = "apple", Answer = "яблоко" },
                new FlashCard { Question = "cat", Answer = "кошка" },
                new FlashCard { Question = "dog", Answer = "собака" },
                new FlashCard { Question = "book", Answer = "книга" }
            }
        };
    }

    [Fact]
    public void StartSession_Classic_QueueContainsAllCards()
    {
        var engine = new SessionEngine();
        var deck = CreateDeck();

        var session = engine.StartSession(deck, GameMode.Classic);

        Assert.Equal(deck.Cards.Count, session.Queue.Count);
        Assert.Equal(GameMode.Classic, session.Mode);
    }

    [Fact]
    public void StartSession_Repeat_QueueContainsOnlyNeedRepeatCards()
    {
        var engine = new SessionEngine();
        var deck = CreateDeck();
        deck.Cards[0].MarkNeedRepeat();
        deck.Cards[2].MarkNeedRepeat();

        var session = engine.StartSession(deck, GameMode.Repeat);

        Assert.Equal(2, session.Queue.Count);
        Assert.All(session.Queue, c => Assert.Equal(CardStatus.NeedRepeat, c.Status));
    }

    [Fact]
    public void AnswerCard_Known_IncreasesKnownCountAndAdvances()
    {
        var engine = new SessionEngine();
        var deck = CreateDeck();
        var session = engine.StartSession(deck, GameMode.Classic);

        engine.AnswerCard(true);

        Assert.Equal(1, session.KnownCount);
        Assert.Equal(0, session.NeedRepeatCount);
        Assert.Equal(1, session.CurrentIndex);
    }

    [Fact]
    public void AnswerCard_NotKnown_IncreasesNeedRepeatCountAndAdvances()
    {
        var engine = new SessionEngine();
        var deck = CreateDeck();
        var session = engine.StartSession(deck, GameMode.Classic);

        engine.AnswerCard(false);

        Assert.Equal(0, session.KnownCount);
        Assert.Equal(1, session.NeedRepeatCount);
        Assert.Equal(1, session.CurrentIndex);
    }

    [Fact]
    public void ProgressChanged_RaisedAfterEachAnswer()
    {
        var engine = new SessionEngine();
        var deck = CreateDeck();
        engine.StartSession(deck, GameMode.Classic);

        int raisedCount = 0;
        engine.ProgressChanged += (s, e) => raisedCount++;

        engine.AnswerCard(true);
        engine.AnswerCard(false);

        Assert.Equal(2, raisedCount);
    }

    [Fact]
    public void SessionCompleted_RaisedOnlyAfterLastCard()
    {
        var engine = new SessionEngine();
        var deck = CreateDeck();
        var session = engine.StartSession(deck, GameMode.Classic);

        bool completedRaised = false;
        engine.SessionCompleted += (s, e) => completedRaised = true;

        for (int i = 0; i < session.Total - 1; i++)
        {
            engine.AnswerCard(true);
            Assert.False(completedRaised);
        }

        engine.AnswerCard(true);
        Assert.True(completedRaised);
    }

    [Fact]
    public void SessionCompleted_ReportsCorrectCounters()
    {
        var engine = new SessionEngine();
        var deck = CreateDeck();
        var session = engine.StartSession(deck, GameMode.Classic);

        SessionCompletedEventArgsSnapshot? snapshot = null;
        engine.SessionCompleted += (s, e) =>
            snapshot = new SessionCompletedEventArgsSnapshot(e.TotalCards, e.KnownCount, e.NeedRepeatCount);

        engine.AnswerCard(true);
        engine.AnswerCard(true);
        engine.AnswerCard(false);
        engine.AnswerCard(false);

        Assert.NotNull(snapshot);
        Assert.Equal(4, snapshot!.Total);
        Assert.Equal(2, snapshot.Known);
        Assert.Equal(2, snapshot.NeedRepeat);
    }

    private record SessionCompletedEventArgsSnapshot(int Total, int Known, int NeedRepeat);
}

public class QuizGeneratorTests
{
    private static Deck CreateDeck()
    {
        return new Deck
        {
            Name = "test",
            Cards = new List<FlashCard>
            {
                new FlashCard { Question = "apple", Answer = "яблоко" },
                new FlashCard { Question = "cat", Answer = "кошка" },
                new FlashCard { Question = "dog", Answer = "собака" },
                new FlashCard { Question = "book", Answer = "книга" },
                new FlashCard { Question = "house", Answer = "дом" }
            }
        };
    }

    [Fact]
    public void GenerateOptions_ContainsExactlyOneCorrectOption()
    {
        var generator = new QuizGenerator();
        var deck = CreateDeck();
        var card = deck.Cards[0];

        var options = generator.GenerateOptions(card, deck);

        Assert.Single(options.Where(o => o.IsCorrect));
        Assert.Contains(options, o => o.IsCorrect && o.Text == card.Answer);
    }

    [Fact]
    public void GenerateOptions_ReturnsRequestedCount()
    {
        var generator = new QuizGenerator();
        var deck = CreateDeck();
        var card = deck.Cards[0];

        var options = generator.GenerateOptions(card, deck, 4);

        Assert.Equal(4, options.Count);
    }

    [Fact]
    public void GenerateOptions_DistractorsAreUniqueAnswers()
    {
        var generator = new QuizGenerator();
        var deck = CreateDeck();
        var card = deck.Cards[0];

        var options = generator.GenerateOptions(card, deck);
        var texts = options.Select(o => o.Text).ToList();

        Assert.Equal(texts.Distinct().Count(), texts.Count);
    }
}

public class JsonDeckRepositoryTests : IDisposable
{
    private readonly string _tempFolder;

    public JsonDeckRepositoryTests()
    {
        _tempFolder = Path.Combine(Path.GetTempPath(), "FlashCardsTests_" + Guid.NewGuid());
        Directory.CreateDirectory(_tempFolder);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempFolder))
            Directory.Delete(_tempFolder, recursive: true);
    }

    [Fact]
    public void LoadDeck_ReadsCardsFromJsonFile()
    {
        var json = """
        [
          { "question": "apple", "answer": "яблоко", "hint": "фрукт" },
          { "question": "cat", "answer": "кошка", "hint": "животное" }
        ]
        """;
        File.WriteAllText(Path.Combine(_tempFolder, "demo.json"), json);

        var repo = new JsonDeckRepository(_tempFolder);
        var deck = repo.LoadDeck("demo");

        Assert.Equal(2, deck.Count);
        Assert.Equal("apple", deck.Cards[0].Question);
        Assert.Equal("яблоко", deck.Cards[0].Answer);
        Assert.Equal("фрукт", deck.Cards[0].Hint);
    }

    [Fact]
    public void LoadDeck_ThrowsWhenFileMissing()
    {
        var repo = new JsonDeckRepository(_tempFolder);

        Assert.Throws<FileNotFoundException>(() => repo.LoadDeck("missing"));
    }

    [Fact]
    public void SaveDeck_WritesCardsToJsonFile()
    {
        var repo = new JsonDeckRepository(_tempFolder);
        var deck = new Deck
        {
            Name = "saved",
            Cards = new List<FlashCard>
            {
                new FlashCard { Question = "x", Answer = "y", Hint = "z" }
            }
        };

        repo.SaveDeck(deck);
        var loaded = repo.LoadDeck("saved");

        Assert.Single(loaded.Cards);
        Assert.Equal("x", loaded.Cards[0].Question);
        Assert.Equal("y", loaded.Cards[0].Answer);
    }

    [Fact]
    public void GetAvailableCategories_ReturnsFileNamesWithoutExtension()
    {
        File.WriteAllText(Path.Combine(_tempFolder, "english.json"), "[]");
        File.WriteAllText(Path.Combine(_tempFolder, "math.json"), "[]");

        var repo = new JsonDeckRepository(_tempFolder);
        var categories = repo.GetAvailableCategories().ToList();

        Assert.Contains("english", categories);
        Assert.Contains("math", categories);
    }
}
