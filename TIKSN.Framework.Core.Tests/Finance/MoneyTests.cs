using System;
using System.Globalization;
using System.Numerics;
using System.Text;
using System.Threading;
using Shouldly;
using TIKSN.Finance;
using Xunit;

namespace TIKSN.Tests.Finance;

public class MoneyTests
{
    [Fact]
    public void ATMWithdraw001()
    {
        var armenia = new RegionInfo("hy-AM");
        var armenianDram = new CurrencyInfo(armenia);

        var account = new Money(armenianDram, amount: 150600);
        var requested = new Money(armenianDram, amount: 5600);

        var withdrawal = requested - (requested % 1000);
        account -= withdrawal;

        account.Amount.ShouldBe(145600m);
    }

    [Fact]
    public void ATMWithdraw002()
    {
        var spain = new RegionInfo("ES");
        var euro = new CurrencyInfo(spain);

        var account = new Money(euro, amount: 2520.2m);
        var requested = new Money(euro, amount: 6.8m);

        var withdrawal = requested - (requested % 0.5m);
        account -= withdrawal;

        account.Amount.ShouldBe(2513.7m);
    }

    [Fact]
    public void Abs001()
    {
        var dollar = new CurrencyInfo(new RegionInfo("US"));
        var negative = new Money(dollar, amount: -42.5m);
        var positive = new Money(dollar, amount: 42.5m);

        var absNegative = Money.Abs(negative);
        var absPositive = Money.Abs(positive);

        absNegative.Currency.ShouldBe(dollar);
        absNegative.Amount.ShouldBe(42.5m);
        absPositive.Amount.ShouldBe(42.5m);
    }

    [Fact]
    public void Average001()
    {
        var dollar = new CurrencyInfo(new RegionInfo("US"));
        var values = new[]
        {
            new Money(dollar, amount: 10m),
            new Money(dollar, amount: 20m),
            new Money(dollar, amount: 30m),
        };

        var avg = Money.Average(values);

        avg.Currency.ShouldBe(dollar);
        avg.Amount.ShouldBe(20m);
    }

    [Fact]
    public void AverageEmptyThrows001() => _ = Should.Throw<InvalidOperationException>(() => Money.Average([]));

    [Fact]
    public void BuyAndSell001()
    {
        var italy = new RegionInfo("IT");
        var euro = new CurrencyInfo(italy);

        var buyerWallet = new Money(euro, amount: 650m);
        var sellerWallet = new Money(euro, amount: 1256.7m);
        var payment = new Money(euro, amount: 1.50m);

        buyerWallet -= payment;
        sellerWallet += payment;

        buyerWallet.Amount.ShouldBe(648.5m);
        sellerWallet.Amount.ShouldBe(1258.2m);
    }

    [Fact]
    public void BuyAndSell002()
    {
        var armenia = new RegionInfo("hy-AM");
        var armenianDram = new CurrencyInfo(armenia);

        var buyerWallet = new Money(armenianDram, amount: 5000m);

        var breadPrice = new Money(armenianDram, amount: 250m);
        var breadQuantity = 4m;

        var milkPrice = new Money(armenianDram, amount: 350m);
        var milkBottleVolume = 1.5m;
        var milkQuantity = 2;

        var butterPrice = new Money(armenianDram, amount: 2500m);
        var butterPart = 2.5m;

        buyerWallet -= (breadPrice * breadQuantity) + (milkPrice * milkBottleVolume * milkQuantity) +
            (butterPrice / butterPart);

        buyerWallet.Amount.ShouldBe(1950m);
    }

    [Fact]
    public void Ceiling001()
    {
        var dollar = new CurrencyInfo(new RegionInfo("US"));

        Money.Ceiling(new Money(dollar, amount: 12.1m)).Amount.ShouldBe(13m);
        Money.Ceiling(new Money(dollar, amount: -12.9m)).Amount.ShouldBe(-12m);
    }

    [Fact]
    public void Clamp001()
    {
        var dollar = new CurrencyInfo(new RegionInfo("US"));
        var min = new Money(dollar, amount: 10m);
        var max = new Money(dollar, amount: 100m);

        Money.Clamp(new Money(dollar, amount: 5m), min, max).Amount.ShouldBe(10m);
        Money.Clamp(new Money(dollar, amount: 50m), min, max).Amount.ShouldBe(50m);
        Money.Clamp(new Money(dollar, amount: 150m), min, max).Amount.ShouldBe(100m);
    }

    [Fact]
    public void ClampDifferentCurrencyThrows001()
    {
        var dollar = new CurrencyInfo(new RegionInfo("US"));
        var euro = new CurrencyInfo(new RegionInfo("DE"));

        _ = Should.Throw<InvalidOperationException>(() =>
            Money.Clamp(new Money(dollar, 10m), new Money(euro, 5m), new Money(dollar, 20m)));
    }

    [Fact]
    public void Commonwealth001()
    {
        var russia = new RegionInfo("RU");
        var russianRuble = new CurrencyInfo(russia);

        var ivan = new Money(russianRuble, amount: 1250m);
        var olga = new Money(russianRuble, amount: 2360m);

        var commonwealth = (ivan + olga) / 2;

        commonwealth.Amount.ShouldBe(1805m);
    }

    [Fact]
    public void Commonwealth002()
    {
        var britain = new RegionInfo("GB");
        var pound = new CurrencyInfo(britain);

        var britainWealth = new Money(pound, amount: 356000000000m);

        var englandWealth = britainWealth * 45m / 100m;
        var scotlandWealth = britainWealth * 36m / 100m;

        englandWealth.Amount.ShouldBe(160200000000m);
        scotlandWealth.Amount.ShouldBe(128160000000m);
    }

    [Fact]
    public void CompareDifferentCurrency001()
    {
        var denmark = new RegionInfo("DK");
        var krone = new CurrencyInfo(denmark);

        var switzerland = new RegionInfo("CH");
        var franc = new CurrencyInfo(switzerland);

        var wallet1 = new Money(franc, amount: 12.6m);
        var wallet2 = new Money(krone, amount: 12.6m);

        _ = new Func<object>(() =>
            wallet1.CompareTo(wallet2)).ShouldThrow<InvalidOperationException>();
    }

    [Fact]
    public void CompareDifferentCurrency002()
    {
        var denmark = new RegionInfo("DK");
        var krone = new CurrencyInfo(denmark);

        var switzerland = new RegionInfo("CH");
        var franc = new CurrencyInfo(switzerland);

        var wallet1 = new Money(franc, amount: 12.6m);
        var wallet2 = new Money(krone, amount: 12.6m);

        _ = new Func<object>(() =>
            wallet1.Equals(wallet2)).ShouldThrow<InvalidOperationException>();
    }

    [Fact]
    public void CompareDifferentCurrency003()
    {
        var denmark = new RegionInfo("DK");
        var krone = new CurrencyInfo(denmark);

        var switzerland = new RegionInfo("CH");
        var franc = new CurrencyInfo(switzerland);

        var wallet1 = new Money(franc, amount: 12.6m);
        var wallet2 = new Money(krone, amount: 12.6m);

        _ = new Func<object>(() =>
            wallet1 > wallet2).ShouldThrow<InvalidOperationException>();
    }

    [Fact]
    public void CompareDifferentCurrency004()
    {
        var denmark = new RegionInfo("DK");
        var krone = new CurrencyInfo(denmark);

        var switzerland = new RegionInfo("CH");
        var franc = new CurrencyInfo(switzerland);

        var wallet1 = new Money(franc, amount: 12.6m);
        var wallet2 = new Money(krone, amount: 12.6m);

        _ = new Func<object>(() =>
            wallet1 < wallet2).ShouldThrow<InvalidOperationException>();
    }

    [Fact]
    public void CompareDifferentCurrency005()
    {
        var denmark = new RegionInfo("DK");
        var krone = new CurrencyInfo(denmark);

        var switzerland = new RegionInfo("CH");
        var franc = new CurrencyInfo(switzerland);

        var wallet1 = new Money(franc, amount: 12.6m);
        var wallet2 = new Money(krone, amount: 12.6m);

        _ = new Func<object>(() =>
            wallet1 >= wallet2).ShouldThrow<InvalidOperationException>();
    }

    [Fact]
    public void CompareDifferentCurrency006()
    {
        var denmark = new RegionInfo("DK");
        var krone = new CurrencyInfo(denmark);

        var switzerland = new RegionInfo("CH");
        var franc = new CurrencyInfo(switzerland);

        var wallet1 = new Money(franc, amount: 12.6m);
        var wallet2 = new Money(krone, amount: 12.6m);

        _ = new Func<object>(() =>
            wallet1 <= wallet2).ShouldThrow<InvalidOperationException>();
    }

    [Fact]
    public void CompareDifferentCurrency007()
    {
        var denmark = new RegionInfo("DK");
        var krone = new CurrencyInfo(denmark);

        var switzerland = new RegionInfo("CH");
        var franc = new CurrencyInfo(switzerland);

        var wallet1 = new Money(franc, amount: 12.6m);
        var wallet2 = new Money(krone, amount: 12.6m);

        _ = new Func<object>(() =>
            wallet1 == wallet2).ShouldThrow<InvalidOperationException>();
    }

    [Fact]
    public void CompareDifferentCurrency008()
    {
        var denmark = new RegionInfo("DK");
        var krone = new CurrencyInfo(denmark);

        var switzerland = new RegionInfo("CH");
        var franc = new CurrencyInfo(switzerland);

        var wallet1 = new Money(franc, amount: 12.6m);
        var wallet2 = new Money(krone, amount: 12.6m);

        _ = new Func<object>(() =>
            wallet1 != wallet2).ShouldThrow<InvalidOperationException>();
    }

    [Fact]
    public void CreateMoney001()
    {
        var unitedStates = new RegionInfo("US");
        var usdollar = new CurrencyInfo(unitedStates);

        var payment = new Money(usdollar);

        payment.Amount.ShouldBe(decimal.Zero);
        payment.Currency.ShouldBe(usdollar);
        payment.Currency.ISOCurrencySymbol.ShouldBe("USD");
    }

    [Fact]
    public void CreateMoney002()
    {
        var armenia = new RegionInfo("AM");
        var armenianDram = new CurrencyInfo(armenia);

        var payment = new Money(armenianDram, amount: 1000m);

        payment.Amount.ShouldBe(1000m);
        payment.Currency.ShouldBe(armenianDram);
        payment.Currency.ISOCurrencySymbol.ShouldBe("AMD");
    }

    [Fact]
    public void Equality001()
    {
        var unitedStates1 = new RegionInfo("en-US");
        var unitedStates2 = new RegionInfo("es-US");

        var dollar1 = new CurrencyInfo(unitedStates1);
        var dollar2 = new CurrencyInfo(unitedStates2);

        var money1 = new Money(dollar1, amount: 125.6m);
        var money2 = new Money(dollar2, amount: 125.6m);

        (money1 == money2).ShouldBeTrue();
        (money1 != money2).ShouldBeFalse();
        money1.Equals(money2).ShouldBeTrue();
        money2.Equals(money1).ShouldBeTrue();
        money1.CompareTo(money2).ShouldBe(0);
        money2.CompareTo(money1).ShouldBe(0);
    }

    [Fact]
    public void EqualityNull001()
    {
        var dollar = new CurrencyInfo(new RegionInfo("en-US"));
        var money = new Money(dollar, amount: 125.6m);
        Money? nullMoney = null;

        (money == nullMoney).ShouldBeFalse();
        (nullMoney == money).ShouldBeFalse();
        (nullMoney == null).ShouldBeTrue();
        (money != nullMoney).ShouldBeTrue();
        (nullMoney != money).ShouldBeTrue();
        (nullMoney != null).ShouldBeFalse();
    }

    [Fact]
    public void Equals001()
    {
        var unitedStates = new RegionInfo("en-US");
        var dollar = new CurrencyInfo(unitedStates);

        var m = new Money(dollar, amount: 145.6m);

        m.Equals(m).ShouldBeTrue();
    }

    [Fact]
    public void Equals002()
    {
        var unitedStates = new RegionInfo("en-US");
        var dollar = new CurrencyInfo(unitedStates);

        var m = new Money(dollar, amount: 145.6m);

        m.Equals(null).ShouldBeFalse();
    }

    [Fact]
    public void Equals003()
    {
        var unitedStates = new RegionInfo("en-US");
        var dollar = new CurrencyInfo(unitedStates);

        var m1 = new Money(dollar, amount: 145.6m);
        object m2 = new Money(dollar, amount: 145.6m);

        m1.Equals(m2).ShouldBeTrue();
    }

    [Fact]
    public void Floor001()
    {
        var dollar = new CurrencyInfo(new RegionInfo("US"));

        Money.Floor(new Money(dollar, amount: 12.9m)).Amount.ShouldBe(12m);
        Money.Floor(new Money(dollar, amount: -12.1m)).Amount.ShouldBe(-13m);
    }

    [Fact]
    public void GenericDivide001()
    {
        var franc = new CurrencyInfo(new RegionInfo("CH"));
        var budget = new Money(franc, amount: 1520m);

        Money.Divide(budget, (sbyte)4).Amount.ShouldBe(380m);
        Money.Divide(budget, (byte)5).Amount.ShouldBe(304m);
        Money.Divide(budget, (short)8).Amount.ShouldBe(190m);
        Money.Divide(budget, (ushort)10).Amount.ShouldBe(152m);
        Money.Divide(budget, 20).Amount.ShouldBe(76m);
        Money.Divide(budget, 40u).Amount.ShouldBe(38m);
        Money.Divide(budget, 80L).Amount.ShouldBe(19m);
        Money.Divide(budget, 160UL).Amount.ShouldBe(9.5m);
        Money.Divide(budget, (Int128)320).Amount.ShouldBe(4.75m);
        Money.Divide(budget, (UInt128)640).Amount.ShouldBe(2.375m);
        Money.Divide(budget, 2.5m).Amount.ShouldBe(608m);
        Money.Divide(budget, 2.5d).Amount.ShouldBe(608m);
    }

    [Fact]
    public void GenericMathOperators001()
    {
        static T CombineAndScale<T>(T a, T b, decimal factor, decimal divisor, decimal modulus)
            where T :
            IAdditionOperators<T, T, T>,
            ISubtractionOperators<T, T, T>,
            IUnaryPlusOperators<T, T>,
            IUnaryNegationOperators<T, T>,
            IComparisonOperators<T, T, bool>,
            IMultiplyOperators<T, decimal, T>,
            IDivisionOperators<T, decimal, T>,
            IDivisionOperators<T, T, decimal>,
            IModulusOperators<T, decimal, T>,
            IModulusOperators<T, T, decimal>
        {
            var sum = +a + b;
            var scaled = sum * factor / divisor % modulus;
            var ratio = sum / a;
            var remainder = sum % a;
            if (ratio > 0m && remainder >= 0m && scaled > -sum)
            {
                return scaled - (-a);
            }

            return scaled;
        }

        var dollar = new CurrencyInfo(new RegionInfo("US"));
        var first = new Money(dollar, amount: 100m);
        var second = new Money(dollar, amount: 50m);

        var result = CombineAndScale(first, second, factor: 3m, divisor: 2m, modulus: 100m);

        result.Currency.ShouldBe(dollar);
        result.Amount.ShouldBe(125m);
    }

    [Fact]
    public void GenericMod001()
    {
        var krone = new CurrencyInfo(new RegionInfo("DK"));
        var budget = new Money(krone, amount: 135m);

        Money.Mod(budget, (sbyte)12).Amount.ShouldBe(3m);
        Money.Mod(budget, (byte)10).Amount.ShouldBe(5m);
        Money.Mod(budget, (short)11).Amount.ShouldBe(3m);
        Money.Mod(budget, (ushort)25).Amount.ShouldBe(10m);
        Money.Mod(budget, 26).Amount.ShouldBe(5m);
        Money.Mod(budget, 30u).Amount.ShouldBe(15m);
        Money.Mod(budget, 40L).Amount.ShouldBe(15m);
        Money.Mod(budget, 64UL).Amount.ShouldBe(7m);
        Money.Mod(budget, (Int128)70).Amount.ShouldBe(65m);
        Money.Mod(budget, (UInt128)100).Amount.ShouldBe(35m);
        Money.Mod(budget, 12.5m).Amount.ShouldBe(10m);
        Money.Mod(budget, 12.5d).Amount.ShouldBe(10m);
    }

    [Fact]
    public void GenericMultiply001()
    {
        var pound = new CurrencyInfo(new RegionInfo("GB"));
        var payment = new Money(pound, amount: 12.5m);

        Money.Multiply(payment, (sbyte)2).Amount.ShouldBe(25m);
        Money.Multiply(payment, (byte)3).Amount.ShouldBe(37.5m);
        Money.Multiply(payment, (short)4).Amount.ShouldBe(50m);
        Money.Multiply(payment, (ushort)5).Amount.ShouldBe(62.5m);
        Money.Multiply(payment, 6).Amount.ShouldBe(75m);
        Money.Multiply(payment, 7u).Amount.ShouldBe(87.5m);
        Money.Multiply(payment, 8L).Amount.ShouldBe(100m);
        Money.Multiply(payment, 9UL).Amount.ShouldBe(112.5m);
        Money.Multiply(payment, (Int128)10).Amount.ShouldBe(125m);
        Money.Multiply(payment, (UInt128)11).Amount.ShouldBe(137.5m);
        Money.Multiply(payment, 1.5m).Amount.ShouldBe(18.75m);
        Money.Multiply(payment, 1.5d).Amount.ShouldBe(18.75m);
        Money.Multiply(3, payment).Amount.ShouldBe(37.5m);
        Money.Multiply(1.5m, payment).Amount.ShouldBe(18.75m);
    }

    [Fact]
    public void GreaterThan001()
    {
        var unitedStates = new RegionInfo("US");
        var dollar = new CurrencyInfo(unitedStates);

        var hundred = new Money(dollar, amount: 100m);
        var thousand = new Money(dollar, amount: 1000m);

        (thousand > hundred).ShouldBeTrue();
        (thousand < hundred).ShouldBeFalse();
    }

    [Fact]
    public void GreaterThanOrEqual001()
    {
        var unitedStates = new RegionInfo("US");
        var dollar = new CurrencyInfo(unitedStates);

        var m1 = new Money(dollar, amount: 100m);
        var m2 = new Money(dollar, amount: 1000m);

        (m1 >= m2).ShouldBeFalse();
        (m2 >= m1).ShouldBeTrue();
        (m1.CompareTo(m2) >= 0).ShouldBeFalse();
        (m2.CompareTo(m1) >= 0).ShouldBeTrue();
    }

    [Fact]
    public void GreaterThanOrEqual002()
    {
        var unitedStates = new RegionInfo("US");
        var dollar = new CurrencyInfo(unitedStates);

        var m1 = new Money(dollar, amount: 100m);
        var m2 = new Money(dollar, amount: 100m);

        (m1 >= m2).ShouldBeTrue();
        (m2 >= m1).ShouldBeTrue();
        (m1.CompareTo(m2) >= 0).ShouldBeTrue();
        (m2.CompareTo(m1) >= 0).ShouldBeTrue();
    }

    [Fact]
    public void Inequality001()
    {
        var unitedStates = new RegionInfo("US");
        var dollar = new CurrencyInfo(unitedStates);

        var hundred = new Money(dollar, amount: 100m);
        var thousand = new Money(dollar, amount: 1000m);

        (hundred == thousand).ShouldBeFalse();
        (hundred != thousand).ShouldBeTrue();
        hundred.Equals(thousand).ShouldBeFalse();
        thousand.Equals(hundred).ShouldBeFalse();
        hundred.CompareTo(thousand).ShouldNotBe(0);
        thousand.CompareTo(hundred).ShouldNotBe(0);
    }

    [Fact]
    public void LessThan001()
    {
        var unitedStates = new RegionInfo("US");
        var dollar = new CurrencyInfo(unitedStates);

        var hundred = new Money(dollar, amount: 100m);
        var thousand = new Money(dollar, amount: 1000m);

        (hundred < thousand).ShouldBeTrue();
        (hundred > thousand).ShouldBeFalse();
        (hundred.CompareTo(thousand) < 0).ShouldBeTrue();
        (thousand.CompareTo(hundred) > 0).ShouldBeTrue();
    }

    [Fact]
    public void LessThanOrEqual001()
    {
        var unitedStates = new RegionInfo("US");
        var dollar = new CurrencyInfo(unitedStates);

        var hundred = new Money(dollar, amount: 100m);
        var thousand = new Money(dollar, amount: 1000m);

        (hundred <= thousand).ShouldBeTrue();
        (thousand <= hundred).ShouldBeFalse();
        (hundred.CompareTo(thousand) <= 0).ShouldBeTrue();
    }

    [Fact]
    public void LessThanOrEqual002()
    {
        var unitedStates = new RegionInfo("US");
        var dollar = new CurrencyInfo(unitedStates);

        var m1 = new Money(dollar, amount: 100m);
        var m2 = new Money(dollar, amount: 100m);

        (m1 <= m2).ShouldBeTrue();
        (m2 <= m1).ShouldBeTrue();
        (m1.CompareTo(m2) <= 0).ShouldBeTrue();
        (m2.CompareTo(m2) <= 0).ShouldBeTrue();
    }

    [Fact]
    public void LessThanOrEqual003()
    {
        var unitedStates = new RegionInfo("US");
        var dollar = new CurrencyInfo(unitedStates);

        var m1 = new Money(dollar, amount: 100m);
        var m2 = new Money(dollar, amount: 1000m);

        (m1 <= m2).ShouldBeTrue();
        (m2 <= m1).ShouldBeFalse();
        (m1.CompareTo(m2) <= 0).ShouldBeTrue();
        (m2.CompareTo(m1) <= 0).ShouldBeFalse();
    }

    [Fact]
    public void Max001()
    {
        var dollar = new CurrencyInfo(new RegionInfo("US"));
        var lower = new Money(dollar, amount: 10m);
        var higher = new Money(dollar, amount: 25m);

        Money.Max(lower, higher).ShouldBe(higher);
        Money.Max(higher, lower).ShouldBe(higher);
    }

    [Fact]
    public void Min001()
    {
        var dollar = new CurrencyInfo(new RegionInfo("US"));
        var lower = new Money(dollar, amount: 10m);
        var higher = new Money(dollar, amount: 25m);

        Money.Min(lower, higher).ShouldBe(lower);
        Money.Min(higher, lower).ShouldBe(lower);
    }

    [Fact]
    public void MultiplicativeIdentity001()
    {
        static TScale Identity<TMoney, TScale>()
            where TMoney : IMultiplicativeIdentity<TMoney, TScale> =>
            TMoney.MultiplicativeIdentity;

        var dollar = new CurrencyInfo(new RegionInfo("US"));
        var money = new Money(dollar, amount: 42.5m);

        var identity = Identity<Money, decimal>();

        identity.ShouldBe(1m);
        (money * identity).ShouldBe(money);
    }

    [Fact]
    public void OperatorDivision001()
    {
        var switzerland = new RegionInfo("CH");
        var franc = new CurrencyInfo(switzerland);

        var budget = new Money(franc, amount: 1520m);

        sbyte part = 4;

        var fund = budget / part;

        fund.Amount.ShouldBe(380m);
    }

    [Fact]
    public void OperatorDivision002()
    {
        var switzerland = new RegionInfo("CH");
        var franc = new CurrencyInfo(switzerland);

        var budget = new Money(franc, amount: 650m);

        byte part = 5;

        var fund = budget / part;

        fund.Amount.ShouldBe(130m);
    }

    [Fact]
    public void OperatorDivision003()
    {
        var switzerland = new RegionInfo("CH");
        var franc = new CurrencyInfo(switzerland);

        var budget = new Money(franc, amount: 420m);

        short part = 6;

        var fund = budget / part;

        fund.Amount.ShouldBe(70m);
    }

    [Fact]
    public void OperatorDivision004()
    {
        var switzerland = new RegionInfo("CH");
        var franc = new CurrencyInfo(switzerland);

        var budget = new Money(franc, amount: 712m);

        ushort part = 10;

        var fund = budget / part;

        fund.Amount.ShouldBe(71.2m);
    }

    [Fact]
    public void OperatorDivision005()
    {
        var switzerland = new RegionInfo("CH");
        var franc = new CurrencyInfo(switzerland);

        var budget = new Money(franc, amount: 1260m);

        var part = 42;

        var fund = budget / part;

        fund.Amount.ShouldBe(30.0m);
    }

    [Fact]
    public void OperatorDivision006()
    {
        var switzerland = new RegionInfo("CH");
        var franc = new CurrencyInfo(switzerland);

        var budget = new Money(franc, amount: 252m);

        uint part = 6;

        var fund = budget / part;

        fund.Amount.ShouldBe(42m);
    }

    [Fact]
    public void OperatorDivision007()
    {
        var switzerland = new RegionInfo("CH");
        var franc = new CurrencyInfo(switzerland);

        var budget = new Money(franc, amount: 48m);

        long part = 12;

        var fund = budget / part;

        fund.Amount.ShouldBe(4m);
    }

    [Fact]
    public void OperatorDivision008()
    {
        var switzerland = new RegionInfo("CH");
        var franc = new CurrencyInfo(switzerland);

        var budget = new Money(franc, amount: 43.2m);

        ulong part = 36;

        var fund = budget / part;

        fund.Amount.ShouldBe(1.2m);
    }

    [Fact]
    public void OperatorDivision009()
    {
        var switzerland = new RegionInfo("CH");
        var franc = new CurrencyInfo(switzerland);

        var budget = new Money(franc, amount: 176m);

        var part = 88m;

        var fund = budget / part;

        fund.Amount.ShouldBe(2m);
    }

    [Fact]
    public void OperatorDivision010()
    {
        var switzerland = new RegionInfo("CH");
        var franc = new CurrencyInfo(switzerland);

        var budget = new Money(franc, amount: 882m);

        var part = 42m;

        var fund = budget / part;

        fund.Amount.ShouldBe(21m);
    }

    [Fact]
    public void OperatorDivision011()
    {
        var switzerland = new RegionInfo("CH");
        var franc = new CurrencyInfo(switzerland);

        var budget = new Money(franc, amount: 744m);

        var part = 62m;

        var fund = budget / part;

        fund.Amount.ShouldBe(12m);
    }

    [Fact]
    public void OperatorModulus001()
    {
        var denmark = new RegionInfo("DK");
        var krone = new CurrencyInfo(denmark);

        var budget = new Money(krone, amount: 30m);

        sbyte whole = 12;

        var truncated = budget % whole;

        truncated.Amount.ShouldBe(6m);
        (truncated.Amount < whole).ShouldBeTrue();
    }

    [Fact]
    public void OperatorModulus002()
    {
        var denmark = new RegionInfo("DK");
        var krone = new CurrencyInfo(denmark);

        var budget = new Money(krone, amount: 62m);

        byte whole = 10;

        var truncated = budget % whole;

        truncated.Amount.ShouldBe(2m);
        (truncated.Amount < whole).ShouldBeTrue();
    }

    [Fact]
    public void OperatorModulus003()
    {
        var denmark = new RegionInfo("DK");
        var krone = new CurrencyInfo(denmark);

        var budget = new Money(krone, amount: 62m);

        short whole = 9;

        var truncated = budget % whole;

        truncated.Amount.ShouldBe(8m);
        (truncated.Amount < whole).ShouldBeTrue();
    }

    [Fact]
    public void OperatorModulus004()
    {
        var denmark = new RegionInfo("DK");
        var krone = new CurrencyInfo(denmark);

        var budget = new Money(krone, amount: 135m);

        ushort whole = 25;

        var truncated = budget % whole;

        truncated.Amount.ShouldBe(10m);
        (truncated.Amount < whole).ShouldBeTrue();
    }

    [Fact]
    public void OperatorModulus005()
    {
        var denmark = new RegionInfo("DK");
        var krone = new CurrencyInfo(denmark);

        var budget = new Money(krone, amount: 98m);

        var whole = 264;

        var truncated = budget % whole;

        truncated.Amount.ShouldBe(98m);
        (truncated.Amount < whole).ShouldBeTrue();
    }

    [Fact]
    public void OperatorModulus006()
    {
        var denmark = new RegionInfo("DK");
        var krone = new CurrencyInfo(denmark);

        var budget = new Money(krone, amount: 42.2m);

        uint whole = 26;

        var truncated = budget % whole;

        truncated.Amount.ShouldBe(16.2m);
        (truncated.Amount < whole).ShouldBeTrue();
    }

    [Fact]
    public void OperatorModulus007()
    {
        var denmark = new RegionInfo("DK");
        var krone = new CurrencyInfo(denmark);

        var budget = new Money(krone, amount: 6568.8m);

        long whole = 464;

        var truncated = budget % whole;

        truncated.Amount.ShouldBe(72.8m);
        (truncated.Amount < whole).ShouldBeTrue();
    }

    [Fact]
    public void OperatorModulus008()
    {
        var denmark = new RegionInfo("DK");
        var krone = new CurrencyInfo(denmark);

        var budget = new Money(krone, amount: 89.9m);

        ulong whole = 64;

        var truncated = budget % whole;

        truncated.Amount.ShouldBe(25.9m);
        (truncated.Amount < whole).ShouldBeTrue();
    }

    [Fact]
    public void OperatorModulus009()
    {
        var denmark = new RegionInfo("DK");
        var krone = new CurrencyInfo(denmark);

        var budget = new Money(krone, amount: 2500m);

        var whole = 64.7m;

        var truncated = budget % whole;

        truncated.Amount.ShouldBe(41.4m);
        (truncated.Amount < whole).ShouldBeTrue();
    }

    [Fact]
    public void OperatorModulus010()
    {
        var denmark = new RegionInfo("DK");
        var krone = new CurrencyInfo(denmark);

        var budget = new Money(krone, amount: 4526m);

        var whole = 24.4m;

        var truncated = budget % whole;

        truncated.Amount.ShouldBe(12m);
        (truncated.Amount < whole).ShouldBeTrue();
    }

    [Fact]
    public void OperatorMultiply001()
    {
        var britain = new RegionInfo("GB");
        var pound = new CurrencyInfo(britain);

        var payment = new Money(pound, amount: 12.5m);

        sbyte m = 23;

        var wallet = payment * m;

        wallet.Amount.ShouldBe(287.5m);
    }

    [Fact]
    public void OperatorMultiply002()
    {
        var britain = new RegionInfo("GB");
        var pound = new CurrencyInfo(britain);

        var payment = new Money(pound, amount: 22.5m);

        byte m = 24;

        var wallet = payment * m;

        wallet.Amount.ShouldBe(540m);
    }

    [Fact]
    public void OperatorMultiply003()
    {
        var britain = new RegionInfo("GB");
        var pound = new CurrencyInfo(britain);

        var payment = new Money(pound, amount: 26m);

        short m = 240;

        var wallet = payment * m;

        wallet.Amount.ShouldBe(6240m);
    }

    [Fact]
    public void OperatorMultiply004()
    {
        var britain = new RegionInfo("GB");
        var pound = new CurrencyInfo(britain);

        var payment = new Money(pound, amount: 250m);

        ushort m = 667;

        var wallet = payment * m;

        wallet.Amount.ShouldBe(166750m);
    }

    [Fact]
    public void OperatorMultiply005()
    {
        var britain = new RegionInfo("GB");
        var pound = new CurrencyInfo(britain);

        var payment = new Money(pound, amount: 24.4m);

        uint m = 598;

        var wallet = payment * m;

        wallet.Amount.ShouldBe(14591.2m);
    }

    [Fact]
    public void OperatorMultiply006()
    {
        var britain = new RegionInfo("GB");
        var pound = new CurrencyInfo(britain);

        var payment = new Money(pound, amount: 4.44m);

        long m = 662;

        var wallet = payment * m;

        wallet.Amount.ShouldBe(2939.28m);
    }

    [Fact]
    public void OperatorMultiply007()
    {
        var britain = new RegionInfo("GB");
        var pound = new CurrencyInfo(britain);

        var payment = new Money(pound, amount: 88.2m);

        ulong m = 42;

        var wallet = payment * m;

        wallet.Amount.ShouldBe(3704.4m);
    }

    [Fact]
    public void OperatorMultiply008()
    {
        var britain = new RegionInfo("GB");
        var pound = new CurrencyInfo(britain);

        var payment = new Money(pound, amount: 242m);

        var m = 6.2m;

        var wallet = payment * m;

        wallet.Amount.ShouldBe(1500.4m);
    }

    [Fact]
    public void OperatorMultiply009()
    {
        var britain = new RegionInfo("GB");
        var pound = new CurrencyInfo(britain);

        var payment = new Money(pound, amount: 56m);

        var m = 8.4m;

        var wallet = payment * m;

        wallet.Amount.ShouldBe(470.4m);
    }

    [Fact]
    public void OperatorMultiply010()
    {
        var britain = new RegionInfo("GB");
        var pound = new CurrencyInfo(britain);

        var payment = new Money(pound, amount: 69m);

        var m = 1.44m;

        var wallet = payment * m;

        wallet.Amount.ShouldBe(99.36m);
    }

    [Fact]
    public void OperatorMultiply011()
    {
        var pound = new CurrencyInfo(new RegionInfo("GB"));
        var payment = new Money(pound, amount: 12.5m);

        var wallet1 = 3 * payment;
        var wallet2 = 1.5m * payment;

        wallet1.Amount.ShouldBe(37.5m);
        wallet2.Amount.ShouldBe(18.75m);
    }

    [Fact]
    public void Round001()
    {
        var dollar = new CurrencyInfo(new RegionInfo("US"));

        Money.Round(new Money(dollar, amount: 2.5m)).Amount.ShouldBe(2m);
        Money.Round(new Money(dollar, amount: 2.5m), MidpointRounding.AwayFromZero).Amount.ShouldBe(3m);
        Money.Round(new Money(dollar, amount: 2.345m), decimals: 2).Amount.ShouldBe(2.34m);
        Money.Round(new Money(dollar, amount: 2.345m), decimals: 2, MidpointRounding.AwayFromZero).Amount
            .ShouldBe(2.35m);
    }

    [Fact]
    public void Sign001()
    {
        var dollar = new CurrencyInfo(new RegionInfo("US"));

        Money.Sign(new Money(dollar, amount: -5m)).ShouldBe(-1);
        Money.Sign(new Money(dollar, amount: 0m)).ShouldBe(0);
        Money.Sign(new Money(dollar, amount: 5m)).ShouldBe(1);
    }

    [Fact]
    public void Sum001()
    {
        var dollar = new CurrencyInfo(new RegionInfo("US"));
        var values = new[]
        {
            new Money(dollar, amount: 10m),
            new Money(dollar, amount: 20.5m),
            new Money(dollar, amount: 30m),
        };

        var sum1 = Money.Sum(values);
        var sum2 = Money.Sum(dollar, values);
        var emptySum = Money.Sum(dollar, []);

        sum1.Currency.ShouldBe(dollar);
        sum1.Amount.ShouldBe(60.5m);
        sum2.Amount.ShouldBe(60.5m);
        emptySum.Currency.ShouldBe(dollar);
        emptySum.Amount.ShouldBe(0m);
    }

    [Fact]
    public void SumDifferentCurrencyThrows001()
    {
        var dollar = new CurrencyInfo(new RegionInfo("US"));
        var euro = new CurrencyInfo(new RegionInfo("DE"));

        _ = Should.Throw<InvalidOperationException>(() =>
            Money.Sum([new Money(dollar, 10m), new Money(euro, 20m)]));
        _ = Should.Throw<InvalidOperationException>(() =>
            Money.Sum(dollar, [new Money(euro, 20m)]));
    }

    [Fact]
    public void ToString022()
    {
        var unitedKingdom = new RegionInfo("GB");
        var pound = new CurrencyInfo(unitedKingdom);

        var price = new Money(pound, amount: 66.32m);

        _ = new Func<object>(() =>
            price.ToString("K", new CultureInfo("pl-PL"))).ShouldThrow<FormatException>();
    }

    [Theory]
    [InlineData("US", "16.6", "en-US", "$16.60")]
    [InlineData("US", "24.4", "en-GB", "$24.40")]
    [InlineData("US", "62.68", "de-DE", "62,68 $")]
    [InlineData("US", "12.36", "ga-IE", "$12.36")]
    [InlineData("US", "5.6", "nl-NL", "$ 5,60")]
    [InlineData("US", "36.6", "hy-AM", "36,60 $")]
    [InlineData("US", "36.6", "uk-UA", "36,60 $")]
    [InlineData("DE", "58.7", "en-US", "€58.70")]
    [InlineData("DE", "12.4", "en-GB", "€12.40")]
    [InlineData("DE", "14.24", "ga-IE", "€14.24")]
    [InlineData("DE", "16.6", "nl-NL", "€ 16,60")]
    [InlineData("DE", "14.5", "hy-AM", "14,50 €")]
    [InlineData("DE", "14.5", "uk-UA", "14,50 €")]
    [InlineData("DE", "16.5", "de-DE", "16,50 €")]
    [InlineData("AM", "2500.24", "de-DE", "2.500,24 ֏")]
    public void ToStringInDifferentCultures(string countryCode, string amount, string culture, string expected)
    {
        var stringValue = string.Empty;

        var thread = new Thread(() =>
        {
            var country = new RegionInfo(countryCode);
            var currency = new CurrencyInfo(country);

            var price = new Money(currency, decimal.Parse(amount, CultureInfo.InvariantCulture));

            Thread.CurrentThread.CurrentCulture = new CultureInfo(culture);
            stringValue = price.ToString();
        });

        thread.Start();
        thread.Join();

        stringValue.ShouldBe(expected);
    }

    [Theory]
    [InlineData("GB", "56.42", "en-US", "S", "£56.42")]
    [InlineData("GB", "14.6", "en-GB", "S2", "£14.60")]
    [InlineData("GB", "25.96", "de-DE", "S5", "25,96000 £")]
    [InlineData("GB", "12.21", "ga-IE", "S1", "£12.2")]
    [InlineData("GB", "16.36", "nl-NL", "S1", "£ 16,4")]
    [InlineData("GB", "66.326", "hy-AM", "S1", "66,3 £")]
    [InlineData("GB", "162.2", "el-GR", "", "162,20 £")]
    [InlineData("GB", "142.26", "it-IT", "", "142,26 £")]
    [InlineData("GB", "66.32", "sv-SE", null, "66,32 £")]
    [InlineData("AM", "2500", "en-US", "I", "AMD2,500.00")]
    [InlineData("AM", "2500.2", "en-GB", "I3", "AMD2,500.200")]
    public void ToStringWithFormat(string countryCode, string amount, string culture, string? format, string expected)
    {
        var country = new RegionInfo(countryCode);
        var currency = new CurrencyInfo(country);

        var price = new Money(currency, decimal.Parse(amount, CultureInfo.InvariantCulture));

        var ci = new CultureInfo(culture);

        price.ToString(format, ci).ShouldBe(expected);
    }

    [Fact]
    public void Truncate001()
    {
        var dollar = new CurrencyInfo(new RegionInfo("US"));

        Money.Truncate(new Money(dollar, amount: 12.9m)).Amount.ShouldBe(12m);
        Money.Truncate(new Money(dollar, amount: -12.9m)).Amount.ShouldBe(-12m);
    }

    [Fact]
    public void TryFormatChar001()
    {
        var pound = new CurrencyInfo(new RegionInfo("GB"));
        var price = new Money(pound, amount: 56.42m);
        var culture = new CultureInfo("en-US");

        Span<char> buffer = stackalloc char[32];
        price.TryFormat(buffer, out var written, "I2", culture).ShouldBeTrue();
        buffer[..written].ToString().ShouldBe("GBP56.42");

        Span<char> smallBuffer = stackalloc char[2];
        price.TryFormat(smallBuffer, out var smallWritten, "S", culture).ShouldBeFalse();
        smallWritten.ShouldBe(0);
    }

    [Fact]
    public void TryFormatUtf8001()
    {
        var pound = new CurrencyInfo(new RegionInfo("GB"));
        var price = new Money(pound, amount: 56.42m);
        var culture = new CultureInfo("en-US");

        Span<byte> buffer = stackalloc byte[32];
        price.TryFormat(buffer, out var written, "S2", culture).ShouldBeTrue();
        Encoding.UTF8.GetString(buffer[..written]).ShouldBe("£56.42");

        Span<byte> smallBuffer = stackalloc byte[2];
        price.TryFormat(smallBuffer, out var smallWritten, "S2", culture).ShouldBeFalse();
        smallWritten.ShouldBe(0);
    }

    [Fact]
    public void UnaryNegation001()
    {
        var thetheUSA = new RegionInfo("US");
        var dollar = new CurrencyInfo(thetheUSA);

        var m1 = new Money(dollar, amount: 235.6m);
        var m2 = -m1;

        m2.Currency.ShouldBe(m1.Currency);
        m2.Amount.ShouldBe(-235.6m);
    }

    [Fact]
    public void UnaryPlus001()
    {
        var theUSA = new RegionInfo("US");
        var dollar = new CurrencyInfo(theUSA);

        var m1 = new Money(dollar, amount: 235.6m);
        var m2 = +m1;

        m2.Currency.ShouldBe(m1.Currency);
        m2.Amount.ShouldBe(235.6m);
    }

    [Fact]
    public void Zero001()
    {
        var dollar = new CurrencyInfo(new RegionInfo("US"));

        var zero = Money.Zero(dollar);

        zero.Currency.ShouldBe(dollar);
        zero.Amount.ShouldBe(decimal.Zero);
    }
}
