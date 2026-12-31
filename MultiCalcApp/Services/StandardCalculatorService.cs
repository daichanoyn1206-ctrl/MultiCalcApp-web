namespace MultiCalcApp.Services;

public record CalculationHistoryItem(string Expression, string Result);

public enum RoundinRule
{
    None, Round, Floor, Ceiling
}

public class StandardCalculatorService
{
    private decimal? _accumulator;
    private string? _pendingOperator;
    private bool _isNewInput = true;
    private string _currentExpression = string.Empty;

    public string DisplayText { get; private set; } = "0";
    public string ExpressionText => _currentExpression;
    public List<CalculationHistoryItem> History { get; } = new();

    //小数設定（桁数と端数処理）
    public int? FixedDecimalPlaces { get; private set; } = null;
    public RoundinRule CurrentRounding { get; private set; } = RoundinRule.Round;

    public void SetDecimalRule(int? places, RoundinRule rule = RoundinRule.Round)
    {
        FixedDecimalPlaces = places;
        CurrentRounding = rule;

        if (decimal.TryParse(DisplayText, out var val))
        {
            DisplayText = FormatDecimal(val);
        }
    }

    public void InputDigit(string digit)
    {
        if (_isNewInput || DisplayText == "エラー")
        {
            DisplayText = digit;
            _isNewInput = false;
            return;
        }

        if (DisplayText == "0")
        {
            DisplayText = digit;
        }
        else
        {
            DisplayText += digit;
        }
    }

    public void InputDecimal()
    {
        if (_isNewInput || DisplayText == "エラー")
        {
            DisplayText = "0.";
            _isNewInput = false;
            return;
        }

        if (!DisplayText.Contains('.'))
        {
            DisplayText += ".";
        }
    }

    public void ToggleSign()
    {
        if (DisplayText == "0" || DisplayText == "エラー") return;
        
        if (decimal.TryParse(DisplayText, out var val))
        {
            DisplayText = (-val).ToString();
        }
    }

    public void Backspace()
    {
        if (_isNewInput || DisplayText == "エラー") return;

        if (DisplayText.Length <= 1 || (DisplayText.Length == 2 && DisplayText.StartsWith('-')))
        {
            DisplayText = "0";
            _isNewInput = true;
        }
        else
        {
            DisplayText = DisplayText[..^1];
        }
    }

    public void ClearEntry()
    {
        DisplayText = "0";
        _isNewInput = true;
    }

    public void ClearAll()
    {
        _accumulator = null;
        _pendingOperator = null;
        _isNewInput = true;
        _currentExpression = string.Empty;
        DisplayText = "0";
    }

    public void SetOperator(string op)
    {
        if (DisplayText == "エラー")
        {
            ClearAll();
            return;
        }

        if (!decimal.TryParse(DisplayText, out var currentValue)) return;

        if (_accumulator is null)
        {
            _accumulator = currentValue;
        }
        else if (!_isNewInput && _pendingOperator is not null)
        {
            if (!TryCompute(currentValue, out var computed))
            {
                DisplayText = "エラー";
                _accumulator = null;
                _isNewInput = true;
                return;
            }
            _accumulator = computed;
            DisplayText = FormatDecimal(computed);
        }

        _pendingOperator = op;
        _currentExpression = $"{FormatDecimal(_accumulator.Value)} {op}";
        _isNewInput = true;
    }

    public void Calculate()
    {
        if (DisplayText == "エラー" || _accumulator is null || _pendingOperator is null) return;
        if (!decimal.TryParse(DisplayText, out var secondValue)) return;

        var fullExpr = $"{FormatDecimal(_accumulator.Value)} {_pendingOperator} {FormatDecimal(secondValue)}";

        if (!TryCompute(secondValue, out var result))
        {
            DisplayText = "エラー";
            _accumulator = null;
            _pendingOperator = null;
            _isNewInput = true;
        }

        var formattedresult = FormatDecimal(result);
        History.Insert(0, new CalculationHistoryItem(fullExpr, formattedresult));

        _currentExpression = $"{fullExpr} =";
        DisplayText = formattedresult;
        _accumulator = null;
        _pendingOperator = null;
        _isNewInput = true;
    }

    public void ClearHistory()
    {
        History.Clear();
    }

    private bool TryCompute(decimal right, out decimal result)
    {
        result = 0m;
        var left = _accumulator ?? 0m;

        switch (_pendingOperator)
        {
            case "+":
                result = left + right;
                return true;
            case "-":
                result = left - right;
                return true;
            case "x":
                result = left * right;
                return true;
            case "÷":
                if (right == 0m) return false;
                result = left / right;
                return true;
            default:
                result = right;
                return true;
        }
    }

    private string FormatDecimal(decimal value)
    {
        if (FixedDecimalPlaces is int places)
        {
            decimal rounded = CurrentRounding switch
            {
                RoundinRule.Floor => FloorAt(value, places),
                RoundinRule.Ceiling => CeilingAt(value, places),
                _ => Math.Round(value, places, MidpointRounding.AwayFromZero)
            };
            return rounded.ToString($"F{places}");
        }

        // 不要な末尾の0を整理して見やすくする
        var normalized = value / 1.0000000000000000000000000000m;
        return normalized.ToString();
    }

    private static decimal FloorAt(decimal value, int places)
    {
        var factor = (decimal)Math.Pow(10, places);
        return Math.Floor(value * factor) / factor;
    }

    private static decimal CeilingAt(decimal value, int places)
    {
        var factor = (decimal)Math.Pow(10, places);
        return Math.Ceiling(value * factor) / factor;
    }
}
