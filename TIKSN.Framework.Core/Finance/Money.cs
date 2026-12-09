using System.Diagnostics;
using System.Globalization;
using System.Numerics;

namespace TIKSN.Finance;

public sealed class Money :
    IEquatable<Money>,
    IComparable<Money>,
    ISpanFormattable,
    IUtf8SpanFormattable,
    IComparable,
    IAdditionOperators<Money, Money, Money>,
    ISubtractionOperators<Money, Money, Money>,
    IUnaryPlusOperators<Money, Money>,
    IUnaryNegationOperators<Money, Money>,
    IComparisonOperators<Money, Money, bool>,
    IMultiplyOperators<Money, decimal, Money>,
    IMultiplicativeIdentity<Money, decimal>,
    IDivisionOperators<Money, decimal, Money>,
    IDivisionOperators<Money, Money, decimal>,
    IModulusOperators<Money, decimal, Money>,
    IModulusOperators<Money, Money, decimal>
{
    public Money(CurrencyInfo currency, decimal amount = decimal.Zero)
    {
        this.Currency = currency;
        this.Amount = amount;
    }

    public static decimal MultiplicativeIdentity => decimal.One;

    public decimal Amount { get; }

    public CurrencyInfo Currency { get; }

    public static Money Abs(Money value)
    {
        ArgumentNullException.ThrowIfNull(value);

        return new(value.Currency, Math.Abs(value.Amount));
    }

    public static Money Add(Money left, Money right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        AssertCurrenciesIdentical(left, right);

        return new(left.Currency, left.Amount + right.Amount);
    }

    public static Money Average(IEnumerable<Money> values)
    {
        var (currency, total, count) = AggregateValues(values);

        return new(currency, total / count);
    }

    public static Money Ceiling(Money value)
    {
        ArgumentNullException.ThrowIfNull(value);

        return new(value.Currency, Math.Ceiling(value.Amount));
    }

    public static Money Clamp(Money value, Money min, Money max)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(min);
        ArgumentNullException.ThrowIfNull(max);

        AssertCurrenciesIdentical(value, min);
        AssertCurrenciesIdentical(value, max);

        return new(value.Currency, Math.Clamp(value.Amount, min.Amount, max.Amount));
    }

    public static int CompareTo(Money first, Money second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);

        return first.CompareTo(second);
    }

    public static decimal Divide(Money left, Money right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        AssertCurrenciesIdentical(left, right);

        return left.Amount / right.Amount;
    }

    public static Money Divide<T>(Money left, T right)
        where T : INumber<T>
    {
        ArgumentNullException.ThrowIfNull(left);

        return new(left.Currency, left.Amount / decimal.CreateChecked(right));
    }

    public static bool Equals(Money? first, Money? second)
    {
        if ((first is null) && (second is null))
        {
            return true;
        }

        if (first is null)
        {
            return false;
        }

        if (second is null)
        {
            return false;
        }

        if (ReferenceEquals(first, second))
        {
            return true;
        }

        AssertCurrenciesIdentical(first, second);

        return first.Amount.Equals(second.Amount);
    }

    public static Money Floor(Money value)
    {
        ArgumentNullException.ThrowIfNull(value);

        return new(value.Currency, Math.Floor(value.Amount));
    }

    public static Money Max(Money left, Money right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        AssertCurrenciesIdentical(left, right);

        return left.Amount >= right.Amount ? left : right;
    }

    public static Money Min(Money left, Money right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        AssertCurrenciesIdentical(left, right);

        return left.Amount <= right.Amount ? left : right;
    }

    public static decimal Mod(Money left, Money right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        AssertCurrenciesIdentical(left, right);

        return left.Amount % right.Amount;
    }

    public static Money Mod<T>(Money left, T right)
        where T : INumber<T>
    {
        ArgumentNullException.ThrowIfNull(left);

        return new(left.Currency, left.Amount % decimal.CreateChecked(right));
    }

    public static Money Multiply<T>(Money left, T right)
        where T : INumber<T>
    {
        ArgumentNullException.ThrowIfNull(left);

        return new(left.Currency, left.Amount * decimal.CreateChecked(right));
    }

    public static Money Multiply<T>(T left, Money right)
        where T : INumber<T> => Multiply(right, left);

    public static Money Negate(Money money)
    {
        ArgumentNullException.ThrowIfNull(money);

        return new(money.Currency, -money.Amount);
    }

    public static Money Plus(Money money)
    {
        ArgumentNullException.ThrowIfNull(money);

        return money;
    }

    public static Money Round(Money value) => Round(value, 0, MidpointRounding.ToEven);

    public static Money Round(Money value, int decimals) => Round(value, decimals, MidpointRounding.ToEven);

    public static Money Round(Money value, MidpointRounding mode) => Round(value, 0, mode);

    public static Money Round(Money value, int decimals, MidpointRounding mode)
    {
        ArgumentNullException.ThrowIfNull(value);

        return new(value.Currency, Math.Round(value.Amount, decimals, mode));
    }

    public static int Sign(Money value)
    {
        ArgumentNullException.ThrowIfNull(value);

        return Math.Sign(value.Amount);
    }

    public static Money Subtract(Money left, Money right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        AssertCurrenciesIdentical(left, right);

        return new(left.Currency, left.Amount - right.Amount);
    }

    public static Money Sum(IEnumerable<Money> values)
    {
        var (currency, total, _) = AggregateValues(values);

        return new(currency, total);
    }

    public static Money Sum(CurrencyInfo currency, IEnumerable<Money> values)
    {
        ArgumentNullException.ThrowIfNull(currency);

        var (_, total, _) = AggregateValues(values, currency);

        return new(currency, total);
    }

    public static Money Truncate(Money value)
    {
        ArgumentNullException.ThrowIfNull(value);

        return new(value.Currency, Math.Truncate(value.Amount));
    }

    public static Money Zero(CurrencyInfo currency)
    {
        ArgumentNullException.ThrowIfNull(currency);

        return new(currency, decimal.Zero);
    }

    public static Money operator +(Money left, Money right) => Add(left, right);

    public static decimal operator /(Money left, Money right) => Divide(left, right);

    public static Money operator /(Money left, decimal right) => Divide(left, right);

    public static bool operator ==(Money? left, Money? right) => Equals(left, right);

    public static bool operator >(Money left, Money right) => CompareTo(left, right) > 0;

    public static bool operator >=(Money left, Money right) => CompareTo(left, right) >= 0;

    public static bool operator !=(Money? left, Money? right) => !Equals(left, right);

    public static bool operator <(Money left, Money right) => CompareTo(left, right) < 0;

    public static bool operator <=(Money left, Money right) => CompareTo(left, right) <= 0;

    public static Money operator %(Money left, decimal right) => Mod(left, right);

    public static decimal operator %(Money left, Money right) => Mod(left, right);

    public static Money operator *(decimal left, Money right) => Multiply(left, right);

    public static Money operator *(Money left, decimal right) => Multiply(left, right);

    public static Money operator -(Money left, Money right) => Subtract(left, right);

    public static Money operator -(Money value) => Negate(value);

    public static Money operator +(Money value) => Plus(value);

    public int CompareTo(Money? other)
    {
        if (other is null)
        {
            return 1;
        }

        if (ReferenceEquals(this, other))
        {
            return 0;
        }

        AssertCurrenciesIdentical(this, other);

        return this.Amount.CompareTo(other.Amount);
    }

    public int CompareTo(object? obj)
    {
        if (obj == null)
        {
            return 1;
        }

        if (obj is Money x)
        {
            return this.CompareTo(x);
        }

        throw new ArgumentException("", nameof(obj));
    }

    public bool Equals(Money? other) => Equals(this, other);

    public override bool Equals(object? obj)
    {
        if (ReferenceEquals(this, obj))
        {
            return true;
        }

        var thatMoney = obj as Money;

        if (thatMoney is not null)
        {
            return this.Equals(thatMoney);
        }

        return false;
    }

    public override int GetHashCode() => HashCode.Combine(this.Currency, this.Amount);

    public string ToString(string? format, IFormatProvider? formatProvider)
    {
        var (nfi, amountFormat) = this.PrepareFormat(format, formatProvider);

        return this.Amount.ToString(amountFormat, nfi);
    }

    public override string ToString() => this.ToString(string.Empty, CultureInfo.CurrentCulture);

    public string ToString(string format) => this.ToString(format, CultureInfo.CurrentCulture);

    public bool TryFormat(
        Span<char> destination,
        out int charsWritten,
        ReadOnlySpan<char> format,
        IFormatProvider? provider)
    {
        var (nfi, amountFormat) = this.PrepareFormat(format, provider);

        return this.Amount.TryFormat(destination, out charsWritten, amountFormat, nfi);
    }

    public bool TryFormat(
        Span<byte> utf8Destination,
        out int bytesWritten,
        ReadOnlySpan<char> format,
        IFormatProvider? provider)
    {
        var (nfi, amountFormat) = this.PrepareFormat(format, provider);

        return this.Amount.TryFormat(utf8Destination, out bytesWritten, amountFormat, nfi);
    }

    private static (CurrencyInfo Currency, decimal Total, long Count) AggregateValues(
        IEnumerable<Money> values,
        CurrencyInfo? defaultCurrency = null)
    {
        ArgumentNullException.ThrowIfNull(values);

        var currency = defaultCurrency;
        var total = decimal.Zero;
        var count = 0L;

        foreach (var current in values)
        {
            if (current is null)
            {
                throw new ArgumentException("Money collection cannot contain null elements.", nameof(values));
            }

            if (currency is null)
            {
                currency = current.Currency;
            }
            else
            {
                AssertCurrenciesIdentical(currency, current.Currency);
            }

            total += current.Amount;
            count++;
        }

        if (currency is null)
        {
            throw new InvalidOperationException("Sequence contains no elements.");
        }

        return (currency, total, count);
    }

    private static void AssertCurrenciesIdentical(Money first, Money second) =>
        AssertCurrenciesIdentical(first.Currency, second.Currency);

    private static void AssertCurrenciesIdentical(CurrencyInfo first, CurrencyInfo second)
    {
        if (!first.Equals(second))
        {
            throw new InvalidOperationException("Money values are in different currencies.");
        }
    }

    private (NumberFormatInfo FormatInfo, string AmountFormat) PrepareFormat(
        ReadOnlySpan<char> format,
        IFormatProvider? formatProvider)
    {
        var nfi = (NumberFormatInfo)NumberFormatInfo.GetInstance(formatProvider).Clone();

        Debug.Assert(!nfi.IsReadOnly);
        var currencyFormat = 'S';
        var amountFormat = "C";

        if (!format.IsEmpty)
        {
            currencyFormat = format[0];

            if (format.Length > 1)
            {
                amountFormat = $"C{format[1..]}";
            }
        }

        nfi.CurrencySymbol = currencyFormat switch
        {
            'S' => this.Currency.CurrencySymbol,
            'I' => this.Currency.ISOCurrencySymbol,
            _ => throw new FormatException(),
        };

        return (nfi, amountFormat);
    }
}
