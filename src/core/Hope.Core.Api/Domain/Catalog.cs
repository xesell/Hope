namespace Hope.Core.Api.Domain;

public enum PetSpecies
{
    Cat,
    Dog,
    Other
}

public enum PetSex
{
    Male,
    Female,
    Unknown
}

public enum PetSize
{
    Small,
    Medium,
    Large
}

public enum PetAgeGroup
{
    Baby,
    Young,
    Adult,
    Senior
}

public enum PetStatus
{
    LookingForHome,
    Reserved,
    FoundHome
}

public enum Compatibility
{
    Unknown,
    Yes,
    No
}

public enum PetCoatColor
{
    Unknown,
    Black,
    White,
    Gray,
    Ginger,
    Brown,
    Cream,
    Spotted,
    Tricolor,
    Other
}

public enum PetEnergy
{
    Unknown,
    Low,
    Medium,
    High
}

public static class AgeGroups
{
    public const int YoungFromMonths = 6;
    public const int AdultFromMonths = 24;
    public const int SeniorFromMonths = 84;

    public static PetAgeGroup FromMonths(int months)
    {
        if (months < YoungFromMonths)
        {
            return PetAgeGroup.Baby;
        }

        if (months < AdultFromMonths)
        {
            return PetAgeGroup.Young;
        }

        if (months < SeniorFromMonths)
        {
            return PetAgeGroup.Adult;
        }

        return PetAgeGroup.Senior;
    }

    public static string Label(PetAgeGroup group) => group switch
    {
        PetAgeGroup.Baby => "до 6 месяцев",
        PetAgeGroup.Young => "от 6 месяцев до 2 лет",
        PetAgeGroup.Adult => "от 2 до 7 лет",
        _ => "старше 7 лет"
    };
}

public static class PetAge
{
    public const int MaxMonths = 360;

    public static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    public static int CurrentMonths(int storedMonths, DateOnly? birthDate, DateOnly? today = null)
    {
        if (birthDate is { } born)
        {
            return MonthsBetween(born, today ?? Today);
        }

        return storedMonths;
    }

    public static int MonthsBetween(DateOnly birthDate, DateOnly today)
    {
        var months = ((today.Year - birthDate.Year) * 12) + today.Month - birthDate.Month;
        if (today.Day < birthDate.Day)
        {
            months--;
        }

        return Math.Clamp(months, 0, MaxMonths);
    }

    public static string Label(int months, bool approximate)
    {
        var years = months / 12;
        var rest = months % 12;
        string text;
        if (years == 0)
        {
            text = $"{rest} {Plural(rest, "месяц", "месяца", "месяцев")}";
        }
        else if (rest == 0)
        {
            text = $"{years} {Plural(years, "год", "года", "лет")}";
        }
        else
        {
            text = $"{years} {Plural(years, "год", "года", "лет")} {rest} {Plural(rest, "месяц", "месяца", "месяцев")}";
        }

        return approximate ? $"примерно {text}" : text;
    }

    private static string Plural(int value, string one, string few, string many)
    {
        var n = Math.Abs(value) % 100;
        var n1 = n % 10;
        if (n is > 10 and < 20)
        {
            return many;
        }

        if (n1 == 1)
        {
            return one;
        }

        if (n1 is >= 2 and <= 4)
        {
            return few;
        }

        return many;
    }
}

public static class CatalogText
{
    public static string SpeciesLabel(PetSpecies species) => species switch
    {
        PetSpecies.Cat => "кошка",
        PetSpecies.Dog => "собака",
        _ => "другое"
    };

    public static string SexLabel(PetSex sex) => sex switch
    {
        PetSex.Male => "мальчик",
        PetSex.Female => "девочка",
        _ => "не указан"
    };

    public static string SizeLabel(PetSize size) => size switch
    {
        PetSize.Small => "маленький",
        PetSize.Medium => "средний",
        _ => "крупный"
    };

    public static string StatusLabel(PetStatus status) => status switch
    {
        PetStatus.LookingForHome => "ищет дом",
        PetStatus.Reserved => "забронирован",
        _ => "нашёл дом"
    };

    public static string CompatibilityLabel(Compatibility value) => value switch
    {
        Compatibility.Yes => "да",
        Compatibility.No => "нет",
        _ => "не указано"
    };

    public static string CoatColorLabel(PetCoatColor color) => color switch
    {
        PetCoatColor.Black => "чёрный",
        PetCoatColor.White => "белый",
        PetCoatColor.Gray => "серый",
        PetCoatColor.Ginger => "рыжий",
        PetCoatColor.Brown => "коричневый",
        PetCoatColor.Cream => "кремовый",
        PetCoatColor.Spotted => "пятнистый",
        PetCoatColor.Tricolor => "трёхцветный",
        PetCoatColor.Other => "другой",
        _ => "не указан"
    };

    public static string EnergyLabel(PetEnergy energy) => energy switch
    {
        PetEnergy.Low => "спокойный",
        PetEnergy.Medium => "умеренный",
        PetEnergy.High => "активный",
        _ => "не указан"
    };

    public static bool TrySpecies(string? text, out PetSpecies species) =>
        Try(text, MapSpecies, out species);

    public static bool TrySex(string? text, out PetSex sex) =>
        Try(text, MapSex, out sex);

    public static bool TrySize(string? text, out PetSize size) =>
        Try(text, MapSize, out size);

    public static bool TryAgeGroup(string? text, out PetAgeGroup group) =>
        Try(text, MapAgeGroup, out group);

    public static bool TryStatus(string? text, out PetStatus status) =>
        Try(text, MapStatus, out status);

    public static bool TryCompatibility(string? text, out Compatibility value)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            value = Compatibility.Unknown;
            return true;
        }

        return Try(text, MapCompatibility, out value);
    }

    public static bool TryCoatColor(string? text, out PetCoatColor color)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            color = PetCoatColor.Unknown;
            return true;
        }

        return Try(text, MapCoatColor, out color);
    }

    public static bool TryEnergy(string? text, out PetEnergy energy)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            energy = PetEnergy.Unknown;
            return true;
        }

        return Try(text, MapEnergy, out energy);
    }

    public static string AdoptionMessage(string petName) =>
        $"Здравствуйте! Хочу забрать питомца: {petName.Trim()}.";

    public static string? WhatsAppUrl(string? phone, string message)
    {
        var digits = new string((phone ?? string.Empty).Where(char.IsDigit).ToArray());
        if (digits.Length == 0)
        {
            return null;
        }

        return $"https://wa.me/{digits}?text={Uri.EscapeDataString(message)}";
    }

    private static bool Try<T>(string? text, Func<string, T?> map, out T value) where T : struct
    {
        value = default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var parsed = map(Key(text));
        if (parsed is null)
        {
            return false;
        }

        value = parsed.Value;
        return true;
    }

    private static string Key(string value) =>
        value.Trim().ToLowerInvariant().Replace(" ", "").Replace("-", "").Replace('ё', 'е');

    private static PetSpecies? MapSpecies(string key) => key switch
    {
        "cat" or "кошка" or "кот" => PetSpecies.Cat,
        "dog" or "собака" or "пес" => PetSpecies.Dog,
        "other" or "другое" => PetSpecies.Other,
        _ => null
    };

    private static PetSex? MapSex(string key) => key switch
    {
        "male" or "мальчик" or "самец" => PetSex.Male,
        "female" or "девочка" or "самка" => PetSex.Female,
        "unknown" or "неуказан" or "неизвестно" => PetSex.Unknown,
        _ => null
    };

    private static PetSize? MapSize(string key) => key switch
    {
        "small" or "маленький" or "мелкий" => PetSize.Small,
        "medium" or "средний" => PetSize.Medium,
        "large" or "крупный" or "большой" => PetSize.Large,
        _ => null
    };

    private static PetAgeGroup? MapAgeGroup(string key) => key switch
    {
        "baby" or "малыш" or "до6месяцев" => PetAgeGroup.Baby,
        "young" or "молодой" or "от6месяцевдо2лет" => PetAgeGroup.Young,
        "adult" or "взрослый" or "от2до7лет" => PetAgeGroup.Adult,
        "senior" or "пожилой" or "старше7лет" => PetAgeGroup.Senior,
        _ => null
    };

    private static PetStatus? MapStatus(string key) => key switch
    {
        "lookingforhome" or "ищетдом" => PetStatus.LookingForHome,
        "reserved" or "забронирован" => PetStatus.Reserved,
        "foundhome" or "нашелдом" => PetStatus.FoundHome,
        _ => null
    };

    private static Compatibility? MapCompatibility(string key) => key switch
    {
        "yes" or "да" or "true" => Compatibility.Yes,
        "no" or "нет" or "false" => Compatibility.No,
        "unknown" or "неуказано" => Compatibility.Unknown,
        _ => null
    };

    private static PetCoatColor? MapCoatColor(string key) => key switch
    {
        "black" or "черный" or "чёрный" => PetCoatColor.Black,
        "white" or "белый" => PetCoatColor.White,
        "gray" or "grey" or "серый" => PetCoatColor.Gray,
        "ginger" or "red" or "рыжий" or "оранжевый" => PetCoatColor.Ginger,
        "brown" or "коричневый" => PetCoatColor.Brown,
        "cream" or "кремовый" or "бежевый" => PetCoatColor.Cream,
        "spotted" or "пятнистый" or "пестрый" or "пёстрый" => PetCoatColor.Spotted,
        "tricolor" or "трехцветный" or "трёхцветный" => PetCoatColor.Tricolor,
        "other" or "другой" => PetCoatColor.Other,
        "unknown" or "неуказан" => PetCoatColor.Unknown,
        _ => null
    };

    private static PetEnergy? MapEnergy(string key) => key switch
    {
        "low" or "спокойный" or "низкий" => PetEnergy.Low,
        "medium" or "умеренный" or "средний" => PetEnergy.Medium,
        "high" or "активный" or "высокий" => PetEnergy.High,
        "unknown" or "неуказан" => PetEnergy.Unknown,
        _ => null
    };
}
