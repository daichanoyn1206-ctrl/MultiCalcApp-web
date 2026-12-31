using System.Globalization;
using System.Numerics;

namespace MultiCalcApp.Services;

public enum NumberBase
{
    Hex, Dec, Oct,Bin
}

public class ProgrammerCalculatorService
{
    private ulong? _accumulator;
    private string? _pendingOperator;
    private bool _isNewInput = true;

    public NumberBase CurrentBase { get; private set; } = NumberBase.Hex;
    public int BitWidth { get; private set; } = 32;
    public ulong CurrentValue { get; private set; } = 0UL;
    public string ExpressionText { get; private set; } = string.Empty;

    // 小数モード用（構成は整数モードと同じ4段基数表示で扱う）
    public bool IsDecimalMode { get; private set; } = false;
    public decimal DecimalValue { get; private set; } = 0m;
    private string _decimalInputText = "0";
    private decimal? _decimalAccumulator;
    private string? _decimalOperator;
    private bool _isNewDecimalInput = true;

    public ulong Mask => BitWidth switch
    {
        8 => 0xFFUL,
        16 => 0xFFFFUL,
        32 => 0xFFFFFFFFUL,
        _ => ulong.MaxValue
    };

    public string HexText => IsDecimalMode 
        ? FormatDecimalInBase(DecimalValue, NumberBase.Hex)
        : FormatIntInBase(CurrentValue & Mask, NumberBase.Hex);
    public string DecText => IsDecimalMode
        ? FormatDecimalInBase(DecimalValue, NumberBase.Dec)
        : FormatIntInBase(CurrentValue & Mask, NumberBase.Dec);
    public string OctText => IsDecimalMode
        ? FormatDecimalInBase(DecimalValue, NumberBase.Oct)
        : FormatIntInBase(CurrentValue & Mask, NumberBase.Oct);
    public string BinText => IsDecimalMode
        ? FormatDecimalInBase(DecimalValue, NumberBase.Bin)
        : FormatIntInBase(CurrentValue & Mask, NumberBase.Bin);

    public string ActiveDisplayText =>  CurrentBase switch
    {
        NumberBase.Hex => HexText,
        NumberBase.Dec => DecText,
        NumberBase.Oct => OctText,
        NumberBase.Bin => BinText,
        _ => DecText
    };

    public void SetDecimalMode(bool enableDecimal)
    {
        if (IsDecimalMode == enableDecimal) return;

        if (enableDecimal)
        {
            IsDecimalMode = true;
            DecimalValue = CurrentValue & Mask;
            _decimalInputText = FormatDecimalInBase(DecimalValue, CurrentBase);
            _decimalAccumulator = null;
            _decimalOperator = null;
            _isNewDecimalInput = true;
            ExpressionText = string.Empty;
        }
        else
        {
            IsDecimalMode = false;
            var truncated = decimal.Truncate(DecimalValue);
            if (truncated < 0m) truncated = 0m;
            if (truncated > Mask) truncated = Mask;
            CurrentValue = (ulong)truncated;
            _accumulator = null;
            _pendingOperator = null;
            _isNewInput = true;
            ExpressionText = string.Empty;
        }
    }

    public void SetBase(NumberBase nextBase)
    {
        CurrentBase = nextBase;
        if (IsDecimalMode)
        {
            _decimalInputText = FormatDecimalInBase(DecimalValue, CurrentBase);
            _isNewDecimalInput = true;
        }
        else
        {
            _isNewInput = true;
        }       
    }

    public void SetBitWidth(int bits)
    {
        if (bits is 8 or 16 or 32 or 64)
        {
            BitWidth = bits;
            CurrentValue &= Mask;
            if (IsDecimalMode)
            {
                var truncated = decimal.Truncate(DecimalValue);
                var frac = DecimalValue - truncated;
                if (truncated < 0m) truncated = 0m;
                if (truncated > Mask) truncated = Mask;
                DecimalValue = (ulong)truncated + frac;
                _decimalInputText = FormatDecimalInBase(DecimalValue, CurrentBase);
            }
        }
    }

    public bool IsDigitAllowed(string token)
    {
        if (string.IsNullOrEmpty(token) || token.Length != 1)
        {
            return false;
        }

        var ch = char.ToUpperInvariant(token[0]);
        return CurrentBase switch
        {
            NumberBase.Bin => ch is '0' or '1',
            NumberBase.Oct => ch is >= '0' and <= '7',
            NumberBase.Dec => ch is >= '0' and <= '9',
            NumberBase.Hex => (ch is >= '0' and <= '9') || (ch is >= 'A' and <= 'F'),
            _ => false
        };
    }

    public void InputToken(string token)
    {
        if (!IsDigitAllowed(token)) return;

        if (IsDecimalMode)
        {
            var upper = token.ToUpperInvariant();
            if (_isNewDecimalInput || _decimalInputText == "エラー")
            {
                _decimalInputText = upper;
                _isNewDecimalInput = false;
            }
            else if (_decimalInputText == "0")
            {
                _decimalInputText = upper;
            }
            else
            {
                _decimalInputText += upper;
            }

            if (TryParseDecimalInBase(_decimalInputText, CurrentBase, out var parsed))
            {
                DecimalValue = parsed;
            }
            return;
        }

        var baseRadix = GetRadix(CurrentBase);
        var digitValue = (ulong)Convert.ToInt64(token, baseRadix);
        var radixUlong = (ulong)baseRadix;

        if (_isNewInput)
        {
            CurrentValue = digitValue & Mask;
            _isNewInput = false;
            return;
        }

        var next = (CurrentValue * radixUlong + digitValue) & Mask;
        CurrentValue = next;
    }

    public void InputDecimalPoint()
    {
        if (!IsDecimalMode) return;

        if (_isNewDecimalInput || _decimalInputText == "エラー")
        {
            _decimalInputText = "0.";
            _isNewDecimalInput = false;
            return;
        }

        if (!_decimalInputText.Contains('.'))
        {
            _decimalInputText += ".";
        }
    }

    public void Backspace()
    {
        if (IsDecimalMode)
        {
            if (_isNewDecimalInput || _decimalInputText == "エラー") return;

            if (_decimalInputText.Length <= 1)
            {
                _decimalInputText = "0";
                DecimalValue = 0m;
                _isNewDecimalInput = true;
            }
            else
            {
                _decimalInputText = _decimalInputText[..^1];
                if (TryParseDecimalInBase(_decimalInputText, CurrentBase, out var parsed))
                {
                    DecimalValue = parsed;
                }
            }
            return;
        }

        if (_isNewInput) return;

        var baseRadix = (ulong)GetRadix(CurrentBase);
        CurrentValue = (CurrentValue / baseRadix) & Mask;
    }

    public void ClearEntry()
    {
        if (IsDecimalMode)
        {
            _decimalInputText = "0";
            DecimalValue = 0m;
            _isNewDecimalInput = true;
            return;
        }

        CurrentValue = 0UL;
        _isNewInput = true;
    }

    public void ClearAll()
    {
        _accumulator = null;
        _pendingOperator = null;
        _isNewInput = true;
        CurrentValue = 0UL;

        _decimalAccumulator = null;
        _decimalOperator = null;
        _isNewDecimalInput = true;
        DecimalValue = 0m;
        _decimalInputText = "0";

        ExpressionText = string.Empty;
    }

    public void BitwiseNot()
    {
        if (IsDecimalMode) return;
        CurrentValue = (~CurrentValue) & Mask;
        _isNewInput = true;
    }

    public void SetOperator(string op)
    {
        if (IsDecimalMode)
        {
            if (op is not ("+" or "-" or "×" or "÷")) return;
            if (!TryParseDecimalInBase(_decimalInputText,CurrentBase,out var current)) return;

            if (_decimalAccumulator is null)
            {
                _decimalAccumulator = current;
            }
            else if (!_isNewDecimalInput && _decimalOperator is not null)
            {
                if (!TryComputeDecimal(_decimalAccumulator.Value, current, _decimalOperator, out var computed))
                {
                    ExpressionText = "0除算エラー";
                    _decimalAccumulator = null;
                    _decimalOperator = null;
                    _isNewDecimalInput = true;
                    return;
                }
                _decimalAccumulator = computed;
                DecimalValue = computed;
                _decimalInputText = FormatDecimalInBase(computed, CurrentBase);
            }

            _decimalOperator = op;
            ExpressionText = $"{FormatDecimalInBase(_decimalAccumulator.Value, CurrentBase)} {op}";
            _isNewDecimalInput = true;
            return;
        }

        var maskedCurrent = CurrentValue & Mask;

        if (_accumulator is null)
        {
            _accumulator = maskedCurrent;
        }
        else if (!_isNewInput && _pendingOperator is not null)
        {
            if (!TryCompute(_accumulator.Value, maskedCurrent, _pendingOperator, out var computed))
            {
                ExpressionText = "0除算エラー";
                _accumulator = null;
                _isNewInput = true;
                return;
            }
            _accumulator = computed & Mask;
            CurrentValue = _accumulator.Value;
        }

        _pendingOperator = op;
        ExpressionText = $"{FormatIntInBase(_accumulator.Value, CurrentBase)}{op}";
        _isNewInput = true;
    }

    public void Calculate()
    {
        if (IsDecimalMode)
        {
            if (_decimalAccumulator is null || _decimalOperator is null) return;
            if (!TryParseDecimalInBase(_decimalInputText, CurrentBase, out var rightDec)) return;

            var leftDec = _decimalAccumulator.Value;
            if (!TryComputeDecimal(leftDec, rightDec, _decimalOperator, out var resDec))
            {
                ExpressionText = "0除算エラー";
                _decimalAccumulator = null;
                _decimalOperator = null;
                _isNewDecimalInput = true;
                return;
            }

            ExpressionText = $"{FormatDecimalInBase(leftDec, CurrentBase)} {_decimalOperator} {FormatDecimalInBase(rightDec, CurrentBase)} =";
            DecimalValue = resDec;
            _decimalInputText = FormatDecimalInBase(resDec, CurrentBase);
            _decimalAccumulator = null;
            _decimalOperator = null;
            _isNewDecimalInput = true;
            return;
        }

        if (_accumulator is null || _pendingOperator is null) return;

        var right = CurrentValue & Mask;
        var left = _accumulator.Value;

        if (!TryCompute(left, right, _pendingOperator, out var result))
        {
            ExpressionText = "0除算エラー";
            _accumulator = null;
            _pendingOperator = null;
            _isNewInput = true;
            return;
        }

        var maskedResult = result & Mask;
        ExpressionText = $"{FormatIntInBase(left, CurrentBase)} {_pendingOperator} {FormatIntInBase(right, CurrentBase)} =";
        CurrentValue = maskedResult;
        _accumulator = null;
        _pendingOperator = null;
        _isNewInput = true;
    }

    private static bool TryParseDecimalInBase(string text, NumberBase numberBase, out decimal result)
    {
        result = 0m;
        if (string.IsNullOrWhiteSpace(text)) return false;

        var trimmed = text.Trim();
        var isNegative = trimmed.StartsWith('-');
        if (isNegative) trimmed = trimmed[1..];
        if (string.IsNullOrEmpty(trimmed)) return false;

        var parts = trimmed.Split('.');
        if (parts.Length > 2) return false;

        var radix = GetRadix(numberBase);
        decimal total = 0m;

        var intPartStr = string.IsNullOrEmpty(parts[0]) ? "0" : parts[0];
        foreach (var ch in intPartStr)
        {
            var d = CharToDigit(ch, radix);
            if (d < 0) return false;
            total = total * radix + d;
        }

        if (parts.Length == 2 && parts[1].Length > 0)
        {
            decimal scale = radix;
            foreach (var ch in parts[1])
            {
                var d = CharToDigit(ch, radix);
                if (d < 0) return false;
                total += d / scale;
                scale *= radix;
            }
        }
        result = isNegative ? -total : total;
        return true;
    }

    private bool TryComputeDecimal(decimal left, decimal right, string op, out decimal result)
    {
        result = 0m;
        switch (op)
        {
            case "+":
                result = left + right;
                return true;
            case "-":
                result = left - right;
                return true;
            case "×":
                result = left * right;
                return true;
            case "÷":
                if (right == 0m) return false;
                result = left / right;
                return true;
            default:
                return false;
        }
    }

    private bool TryCompute(ulong left, ulong right, string op, out ulong result)
    {
        result = 0UL;
        switch (op)
        {
            case "+":
                result = (left + right)& Mask;
                return true;
            case "-":
                result = (left - right)& Mask;
                return true;
            case "×":
                result = (left * right)& Mask;
                return true;
            case "÷":
                if (right == 0UL) return false;
                result = (left / right)& Mask;
                return true;
            case "AND":
                result = (left & right) & Mask;
                return true;
            case "OR":
                result = (left |  right) & Mask;
                return true;
            case "XOR":
                result = (left ^ right) & Mask;
                return true;
            case "LSH":
                var shiftL = (int)(right % (ulong)BitWidth);
                result = (left << shiftL) & Mask;
                return true;
            case "RSH":
                var shiftR = (int)(right % (ulong)BitWidth);
                result = (left >> shiftR) & Mask;
                return true;
            default:
                return false;
        }
    }

    private static int GetRadix(NumberBase numberBase) => numberBase switch
    {
        NumberBase.Hex => 16,
        NumberBase.Dec => 10,
        NumberBase.Oct => 8,
        NumberBase.Bin => 2,
        _ => 10
    };

    private static string FormatIntInBase(ulong value, NumberBase numberBase) => numberBase switch
    {
        NumberBase.Hex => Convert.ToString((long)value, 16).ToUpperInvariant(),
        NumberBase.Dec => value.ToString(CultureInfo.InvariantCulture),
        NumberBase.Oct => Convert.ToString((long)value,8),
        NumberBase.Bin => Convert.ToString((long)value,2),
        _ => value.ToString()
    };

    private static string FormatDecimalInBase(decimal value, NumberBase numberBase, int maxFracDigits = 6)
    {
        var isNegative = value < 0m;
        var absVal = Math.Abs(value);
        var intPart = decimal.Truncate(absVal);
        var fracPart = absVal - intPart;

        var intStr = numberBase switch
        {
            NumberBase.Hex => Convert.ToString((long)intPart, 16).ToUpperInvariant(),
            NumberBase.Dec => intPart.ToString("0", CultureInfo.InvariantCulture),
            NumberBase.Oct => Convert.ToString((long)intPart, 8),
            NumberBase.Bin => Convert.ToString((long)intPart, 2),
            _ => intPart.ToString("0", CultureInfo.InvariantCulture)
        };

        if (fracPart == 0m)
        {
            return (isNegative ? "-" : "") + intStr;
        }

        var radix = GetRadix(numberBase);
        var fracChars = new List<char>();
        var currentFrac = fracPart;

        for (var i = 0; i < maxFracDigits && currentFrac > 0m; i++)
        {
            currentFrac *= radix;
            var digit = (int)decimal.Truncate(currentFrac);
            currentFrac -= digit;
            fracChars.Add(DigitToChar(digit));
        }

        var fracStr = new string(fracChars.ToArray()).TrimEnd('0');
        var sign = isNegative ? "-" : "";
        return string.IsNullOrEmpty(fracStr)
            ? $"{sign}{intStr}"
            : $"{sign}{intStr}.{fracStr}";
    }

    private static char DigitToChar(int digit) => 
        digit < 10 ? (char)('0' + digit) : (char)('A' + (digit - 10));

    private static int CharToDigit(char ch, int radix)
    {
        var u = char.ToUpperInvariant(ch);
        int val = u switch
        {
            >= '0' and <= '9' => u - '0',
            >= 'A' and <= 'F' => u - 'A' + 10,
            _ => -1
        };
        return (val >= 0 && val < radix) ? val : -1;
    }
}
