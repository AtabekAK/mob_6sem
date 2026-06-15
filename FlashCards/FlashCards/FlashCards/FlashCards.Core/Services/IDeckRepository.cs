using FlashCards.Core.Models;

namespace FlashCards.Core.Services;

public interface IDeckRepository
{
    IEnumerable<string> GetAvailableCategories();
    Deck LoadDeck(string category);
    void SaveDeck(Deck deck);
}
