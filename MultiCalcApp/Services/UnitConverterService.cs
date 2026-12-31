using System.Globalization;

namespace MultiCalcApp.Services;

public enum UnitCategory
{
    Length, Weight, Temperature, Data
}

public record UnitDefinition(string Code, string Label, decimal ToBaseFactor);
public record UnitHistoryItem(string CategoryLabel, string FromText, string ToText);
public class UnitConverterService
{
    private static readonly Dictionary<UnitCategory, List<UnitDefinition>> UnitsByCategory = new()
    {
        [UnitCategory.Length] = new()
        {
            new("mm", "mm", 0.001m),
            new("cm", "cm", 0.01m),
            new("m", "m", 1m),
            new("km", "km", 1000m),
            new("in", "in", 0.0254m),
            new("ft", "ft", 0.3048m),
            new("yd", "yd", 0.9144m),
            new("mi", "mi", 1609.344m),
        },
        [UnitCategory.Weight] = new()
        {
            new("mg", "mg", 0.000001m),
            new("g", "g", 0.001m),
            new("kg", "kg", 1m),
            new("t", "t", 1000m),
            new("oz", "oz", 0.028349523125m),
            new("lb", "lb", 0.45359237m),
        },
        [UnitCategory.Temperature] = new()
        {
            new("C", "℃", 1m),
            new("F", "℉",1m),
            new("K", "K", 1m),
        },
        [UnitCategory.Data] = new()
        {
            new("B", "B", 1m),
            new("KB", "KB", 1024m),
            new("MB", "MB", 1024m * 1024m),
            new("GB", "GB", 1024m * 1024m * 1024m),
            new("TB", "TB", 1024m * 1024m * 1024m * 1024m),
        }
    };

    private string _inputText = "1";
    private bool _isNewInput = true;

    public UnitCategory Category { get; private set; } = UnitCategory.Length;
    public string FromUnit { get; private set; } = "m";
    public string ToUnit { get; private set; } = "cm";
    public int DecimalPlaces { get; private set; } = 4;

    public List<UnitHistoryItem> History { get; } = new();

    public IReadOnlyList<UnitDefinition> CurrentUnits => UnitsByCategory[Category];
    public string InputText => _inputText;

    public string CategoryLabel => Category switch
    {
        UnitCategory.Length => "長さ",
        UnitCategory.Weight => "重さ",
        UnitCategory.Temperature => "温度",
        UnitCategory.Data => "データ",
        _ => "単位"
    };

    public decimal ConvertedValue
    {
        get
        {
            if (!decimal.TryParse(_inputText, NumberStyles.Any, CultureInfo.InvariantCulture, out var value))
                return 0m;

            return ConvertValue(Category, value, FromUnit, ToUnit);
        }
    }

    public string OutputText => FormatNumber(ConvertedValue, DecimalPlaces);

    public void SetCategory(UnitCategory category)
    {
        if (Category == category) return;
        Category = category;

        var list = UnitsByCategory[category];
        FromUnit = list[0].Code;
        ToUnit = list.Count > 1 ? list[1].Code : list[0].Code;

        _inputText = category == UnitCategory.Temperature ? "0" : "1";
        _isNewInput = true;
    }

    public void SetFromUnit(string code)
    {
        if (CurrentUnits.Any(u => u.Code == code))
            FromUnit = code;
    }

    public void SetToUnit(string code)
    {
        if (CurrentUnits.Any(u => u.Code == code))
            ToUnit = code;
    }

    public void SwapUnits()
    {
        (FromUnit, ToUnit) = (ToUnit, FromUnit);
    }

    public void SetDecimalPlaces(int places)
    {
        if (places is >= 0 and <= 8)
            DecimalPlaces = places;
    }

    public void InputDigit(string digit)
    {
        if (string.IsNullOrEmpty(digit)) return;

        if (_isNewInput || _inputText == "エラー")
        {
            _inputText = digit == "00" ? "0" : digit;
            _isNewInput = false;
            return;
        }

        if (_inputText == "0")
        {
            _inputText = digit == "00" ? "0" : digit;
            return;
        }

        if (_inputText == "-0")
        {
            _inputText += digit == "00" ? "-0" : "-" + digit;
            return;
        }

        if (_inputText.Length >= 18) return;
        _inputText += digit;
    }

    public void InputDecimal()
    {
        if (_isNewInput || _inputText == "エラー")
        {
            _inputText = "0.";
            _isNewInput = false;
            return;
        }

        if (!_inputText.Contains('.'))
        {
            _inputText += ".";
        }
    }

    public void ToggleSign()
    {
        if (Category != UnitCategory.Temperature && !decimal.TryParse(_inputText, out _))
            return;

        if (_inputText.StartsWith('-'))
            _inputText = _inputText[1..];
        else if (_inputText != "0")
            _inputText = "-" + _inputText;
    }

    public void Backspace()
    {
        if (_isNewInput) return;

        if (_inputText.Length <= 1 || (_inputText.Length == 2 && _inputText.StartsWith('-')))
        {
            _inputText = "0";
            _isNewInput = true;
        }
        else
        {
            _inputText = _inputText[..^1];
        }
    }

    public void ClearEntry()
    {
        _inputText = "0";
        _isNewInput = true;
    }

    public void CommitToHistory()
    {
        var fromLabel = GetLabel(FromUnit);
        var toLabel = GetLabel(ToUnit);
        History.Insert(0, new UnitHistoryItem(
            CategoryLabel, $"{_inputText} {fromLabel}",
            $"{OutputText} {toLabel}"));
        _isNewInput = true;
    }

    public void ClearHistory() => History.Clear();

    private string GetLabel(string code) =>
        CurrentUnits.FirstOrDefault(u => u.Code == code)?.Label ?? code;

    private static decimal ConvertValue(UnitCategory category, decimal value, string from, string to)
    {
        if (from == to) return value;

        if (category == UnitCategory.Temperature)
        {
            // 一旦 摂氏(℃)に変換
            decimal celsius = from switch
            {
                "F" => (value - 32m) * 5m / 9m,
                "K" => value - 273.15m, _ => value
            };

            return to switch
            {
                "F" => celsius * 9m / 5m + 32m,
                "K" => celsius + 273.15m, _ => celsius
            };
        }

        var units = UnitsByCategory[category];
        var fromDef = units.First(u => u.Code == from);
        var toDef = units.First(u => u.Code == to);

        var baseValue = value * fromDef.ToBaseFactor;
        return baseValue / toDef.ToBaseFactor;
    }

    private static string FormatNumber(decimal value, int places)
    {
        var rounded = Math.Round(value, places, MidpointRounding.AwayFromZero);
        if (places == 0) return rounded.ToString("0", CultureInfo.InvariantCulture);

        var s = rounded.ToString($"F{places}", CultureInfo.InvariantCulture).TrimEnd('.');
        return string.IsNullOrEmpty(s) ? "0" : s;
    }
}
