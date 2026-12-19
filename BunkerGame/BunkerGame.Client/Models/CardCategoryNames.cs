using BunkerGame.Shared.Models;

namespace BunkerGame.Client.Models;

public static class CardCategoryNames
{
    public static string GetTitle(CardCategory category)
    {
        return category switch
        {
            CardCategory.Profession => "Профессия",
            CardCategory.Biology => "Биология",
            CardCategory.Health => "Здоровье",
            CardCategory.Hobby => "Хобби",
            CardCategory.Baggage => "Багаж",
            CardCategory.Fact => "Доп. факт",
            _ => category.ToString()
        };
    }
}
