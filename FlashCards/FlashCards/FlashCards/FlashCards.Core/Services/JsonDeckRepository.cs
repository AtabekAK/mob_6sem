using System.Text.Json;
using FlashCards.Core.Models;

namespace FlashCards.Core.Services;

public class JsonDeckRepository : IDeckRepository
{
    private readonly string _dataFolder;

    private static readonly JsonSerializerOptions ReadOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public JsonDeckRepository(string? dataFolder = null)
    {
        _dataFolder = dataFolder ?? Path.Combine(AppContext.BaseDirectory, "Data");
    }

    public IEnumerable<string> GetAvailableCategories()
    {
        if (!Directory.Exists(_dataFolder))
            return Enumerable.Empty<string>();

        return Directory.GetFiles(_dataFolder, "*.json")
            .Select(f => Path.GetFileNameWithoutExtension(f)!)
            .OrderBy(name => name);
    }

    public Deck LoadDeck(string category)
    {
        var filePath = Path.Combine(_dataFolder, $"{category}.json");

        if (!File.Exists(filePath))
            throw new FileNotFoundException($"Файл колоды не найден: {filePath}");

        var json = File.ReadAllText(filePath);
        var rawCards = JsonSerializer.Deserialize<List<CardDto>>(json, ReadOptions) ?? new();

        var deck = new Deck
        {
            Name = category,
            FileName = filePath,
            Cards = rawCards.Select(dto => new FlashCard
            {
                Question = dto.Question,
                Answer = dto.Answer,
                Hint = dto.Hint
            }).ToList()
        };

        return deck;
    }

    public void SaveDeck(Deck deck)
    {
        var rawCards = deck.Cards.Select(c => new CardDto
        {
            Question = c.Question,
            Answer = c.Answer,
            Hint = c.Hint
        }).ToList();

        var options = new JsonSerializerOptions { WriteIndented = true };
        var json = JsonSerializer.Serialize(rawCards, options);

        Directory.CreateDirectory(_dataFolder);
        File.WriteAllText(Path.Combine(_dataFolder, $"{deck.Name}.json"), json);
    }

    private class CardDto
    {
        public string Question { get; set; } = string.Empty;
        public string Answer { get; set; } = string.Empty;
        public string? Hint { get; set; }
    }
}
