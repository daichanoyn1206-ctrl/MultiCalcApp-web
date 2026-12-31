namespace MultiCalcApp.Services;

public record TaxHistoryItem(string ModeLabel, decimal TaxRate,
       string BaseAmount, string TaxAmount, string TotalAmount);

public enum TaxClacMode
{
    AddTax,    // 税抜 -> 税込
    RemoveTax  // 税込 -> 税抜
}

public enum TaxRounding
{
    Floor,   // 切捨て
    Round,   // 四捨五入
    Ceiling  // 切上げ
}

public class TaxCalculatorService
{
    private string _inputText = "0";
    private bool _isNewinput = true;

    public TaxClacMode Mode { get; private set; } = TaxClacMode.AddTax;
    public decimal TaxRatePercent { get; private set; } = 10m;
    public TaxRounding Rounding { get; private set; } = TaxRounding.Floor;

    public decimal BaseAmount { get; private set; } = 0m;
    public decimal TaxAmount { get; private set; } = 0m;
    public decimal TotalAmount { get; private set; } = 0m;
    public string ErrorMessage { get; private set; } = string.Empty;

    public List<TaxHistoryItem> History { get; } = new();

    public string DisplayText => _inputText;

    public void SetMode(TaxClacMode mode)
    {
        Mode = mode;
        RecalculatePreview();
    }

    public void SetTaxRate(decimal ratePercent)
    {
        if (ratePercent < 0m || ratePercent > 100m) return;
        TaxRatePercent = ratePercent;
        RecalculatePreview();
    }

    public void SetRouding(TaxRounding rounding)
    {
        Rounding = rounding;
        RecalculatePreview();
    }

    public void InputDigit(string digit)
    {
        ErrorMessage = string.Empty;
        if ( _isNewinput)
        {
            _inputText = digit;
            _isNewinput = false;
        }
        else if (_inputText == "0")
        {
            _inputText = digit;
        }
        else
        {
             _inputText += digit;
        }
        RecalculatePreview();
    }

    public void InputDecimal()
    {
        ErrorMessage = string.Empty;
        if (_isNewinput)
        {
            _inputText = "0.";
            _isNewinput = false;
            return;
        }
        if (!_inputText.Contains('.'))
        {
            _inputText += ".";
        }
    }

    public void Backspace()
    {
        ErrorMessage = string.Empty;
        if (_isNewinput) return;

        if (_inputText.Length <= 1)
        {
            _inputText = "0";
            _isNewinput = true;
        }
        else
        {
            _inputText = _inputText[..^1];
        }
        RecalculatePreview();
    }

    public void ClearEntry()
    {
        _inputText = "0";
        _isNewinput = true;
        ErrorMessage = string.Empty;
        RecalculatePreview();
    }

    public void ClearAll()
    {
        ClearEntry();
    }

    public void CommitToHistory()
    {
        RecalculatePreview();
        if (!string.IsNullOrEmpty(ErrorMessage)) return;

        var modeLabel = Mode == TaxClacMode.AddTax ? "税抜→税込" : "税込→税抜";
        History.Insert(0, new TaxHistoryItem(
            modeLabel, TaxRatePercent,
            FormatYen(BaseAmount), FormatYen(TaxAmount),
            FormatYen(TotalAmount)
        ));
        _isNewinput = true;
    }

    public void ClearHistory() => History.Clear();

    public string FormatYen(decimal value) => value.ToString("N0");

    private void RecalculatePreview()
    {
        if (!decimal.TryParse(_inputText, out var input) || input < 0m)
        {
            BaseAmount = TaxAmount = TotalAmount = 0m;
            return;
        }

        var rate = TaxRatePercent / 100m;

        if (Mode == TaxClacMode.AddTax)
        {
            BaseAmount = RoundToYen(input, TaxRounding.Floor);
            TaxAmount = RoundToYen(input * rate, Rounding);
            TotalAmount = BaseAmount + TaxAmount;
        }
        else
        {
            var divisor = 1m + rate;
            if (divisor <= 0m)
            {
                ErrorMessage = "税率が不正です";
                return;
            }
            TotalAmount = input;
            BaseAmount = RoundToYen(input / divisor, Rounding);
            TaxAmount = TotalAmount - BaseAmount;
        }
    }

    private static decimal RoundToYen(decimal value, TaxRounding rounding) => rounding switch
    {
        TaxRounding.Floor => Math.Floor(value),
        TaxRounding.Ceiling => Math.Ceiling(value),
        _ => Math.Round(value, 0, MidpointRounding.AwayFromZero)
    };
}
