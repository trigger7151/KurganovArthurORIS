using BunkerGame.Shared.Models;

namespace BunkerGame.Server.Game;

public class GameContentGenerator
{
    private static readonly List<DisasterInfo> Disasters =
    [
        new DisasterInfo
        {
            Title = "Ядерная зима",
            Description = "После глобального конфликта планету накрыли радиоактивные облака. Температура на поверхности упала до -45°C.",
            StayDuration = "2 года"
        },
        new DisasterInfo
        {
            Title = "Биологическая угроза",
            Description = "Неизвестный вирус стремительно распространился по континентам. Поверхность небезопасна до завершения мутаций.",
            StayDuration = "1 год и 6 месяцев"
        },
        new DisasterInfo
        {
            Title = "Падение астероида",
            Description = "Крупный астероид вызвал цунами и выброс пепла в атмосферу. Солнечный свет почти не доходит до земли.",
            StayDuration = "3 года"
        },
        new DisasterInfo
        {
            Title = "Солнечная супервспышка",
            Description = "Мощнейший выброс радиации вывел из строя всю электронику и разрушил озоновый слой.",
            StayDuration = "1 год"
        },
        new DisasterInfo
        {
            Title = "Извержение супервулкана",
            Description = "Небо затянуло вулканическим пеплом, кислотные дожди уничтожили урожай и открытые источники воды.",
            StayDuration = "2 года и 6 месяцев"
        }
    ];

    private static readonly List<string> BunkerAreas =
    [
        "75 м²",
        "110 м²",
        "140 м²",
        "180 м²"
    ];

    private static readonly List<string> BunkerFeatures =
    [
        "Оборудованный медицинский блок",
        "Гидропонная ферма для выращивания овощей",
        "Мастерская с набором электроинструментов",
        "Система очистки воды требует регулярного ремонта",
        "Запасы консервов рассчитаны впритык",
        "Есть автономный дизель-генератор и запас топлива",
        "Библиотека с техническими и медицинскими справочниками",
        "Вентиляция периодически даёт сбои",
        "Комната отдыха с настольными играми",
        "Оружейный сейф с сигнальными ракетами"
    ];

    private static readonly List<string> Professions =
    [
        "Хирург",
        "Инженер-электрик",
        "Агроном",
        "Программист",
        "Пожарный",
        "Учитель биологии",
        "Повар",
        "Военный психолог",
        "Автомеханик",
        "Фармацевт",
        "Архитектор",
        "Журналист"
    ];

    private static readonly List<string> Biologies =
    [
        "Мужчина, 27 лет",
        "Женщина, 25 лет",
        "Мужчина, 42 года",
        "Женщина, 34 года",
        "Мужчина, 19 лет",
        "Женщина, 51 год",
        "Мужчина, 36 лет",
        "Женщина, 29 лет",
        "Мужчина, 58 лет",
        "Женщина, 22 года"
    ];

    private static readonly List<string> Healths =
    [
        "Полностью здоров",
        "Идеальное здоровье",
        "Близорукость (-3)",
        "Лёгкая астма",
        "Аллергия на пыльцу",
        "Хроническая бессонница",
        "Плоскостопие",
        "Повышенное давление",
        "Перелом руки в прошлом, полностью сросся",
        "Склонность к мигреням"
    ];

    private static readonly List<string> Hobbies =
    [
        "Ремонт радиотехники",
        "Садоводство",
        "Охота и рыбалка",
        "Кулинария",
        "Шахматы",
        "Скалолазание",
        "Шитьё и ремонт одежды",
        "Игра на гитаре",
        "Стрельба из лука",
        "Первая помощь и туризм"
    ];

    private static readonly List<string> Baggages =
    [
        "Расширенная аптечка",
        "Набор семян овощей",
        "Мультитул и изолента",
        "Две рации и батарейки",
        "Фильтр для очистки воды",
        "Фонарь с динамо-машиной",
        "Набор ножей и огниво",
        "Справочник по выживанию",
        "Коробка антибиотиков",
        "Тёплые спальные мешки"
    ];

    private static readonly List<string> Facts =
    [
        "Боится замкнутых пространств",
        "Знает 4 иностранных языка",
        "Умеет водить любой транспорт",
        "Панически боится темноты",
        "Отлично переносит стресс",
        "Не умеет готовить",
        "Имеет опыт жизни в экспедиции",
        "Храпит во сне",
        "Умеет собирать солнечные батареи",
        "Конфликтный характер"
    ];

    public DisasterInfo GenerateDisaster()
    {
        DisasterInfo source = Disasters[Random.Shared.Next(Disasters.Count)];
        return new DisasterInfo
        {
            Title = source.Title,
            Description = source.Description,
            StayDuration = source.StayDuration
        };
    }

    public BunkerInfo GenerateBunker()
    {
        List<string> features = PickUnique(BunkerFeatures, 3);
        return new BunkerInfo
        {
            Area = BunkerAreas[Random.Shared.Next(BunkerAreas.Count)],
            Capacity = 2,
            Features = features
        };
    }

    public List<List<TraitCard>> DealHands(int playerCount)
    {
        List<string> professions = PickUnique(Professions, playerCount);
        List<string> biologies = PickUnique(Biologies, playerCount);
        List<string> healths = PickUnique(Healths, playerCount);
        List<string> hobbies = PickUnique(Hobbies, playerCount);
        List<string> baggages = PickUnique(Baggages, playerCount);
        List<string> facts = PickUnique(Facts, playerCount);

        var hands = new List<List<TraitCard>>(playerCount);
        for (int i = 0; i < playerCount; i++)
        {
            hands.Add(
            [
                new TraitCard { Category = CardCategory.Profession, Value = professions[i], IsRevealed = false },
                new TraitCard { Category = CardCategory.Biology, Value = biologies[i], IsRevealed = false },
                new TraitCard { Category = CardCategory.Health, Value = healths[i], IsRevealed = false },
                new TraitCard { Category = CardCategory.Hobby, Value = hobbies[i], IsRevealed = false },
                new TraitCard { Category = CardCategory.Baggage, Value = baggages[i], IsRevealed = false },
                new TraitCard { Category = CardCategory.Fact, Value = facts[i], IsRevealed = false }
            ]);
        }

        return hands;
    }

    private static List<string> PickUnique(List<string> pool, int count)
    {
        List<string> copy = [.. pool];
        for (int i = copy.Count - 1; i > 0; i--)
        {
            int j = Random.Shared.Next(i + 1);
            (copy[i], copy[j]) = (copy[j], copy[i]);
        }

        return copy.Take(count).ToList();
    }
}
