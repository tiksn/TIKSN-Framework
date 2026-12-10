using System.Globalization;
using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;
using TIKSN.Globalization;

namespace TIKSN.Finance.ForeignExchange.Bank;

public class FederalReserveSystem : IFederalReserveSystem
{
    private static readonly Uri DataUrl =
        new("https://www.federalreserve.gov/releases/h10/data/FRB_h10_xml.zip");

    private static readonly CultureInfo EnglishUnitedStates = new("en-US");
    private static readonly TimeSpan ExchangeRatesCacheDuration = TimeSpan.FromHours(6d);
    private static readonly SemaphoreSlim ExchangeRatesSemaphore = new(initialCount: 1, maxCount: 1);
    private static IReadOnlyCollection<RawExchangeRate>? exchangeRatesCache;
    private static DateTimeOffset exchangeRatesCacheExpiration;
    private static readonly TimeZoneInfo FederalReserveTimeZone = FindFederalReserveTimeZone();
    private static readonly CurrencyInfo UnitedStatesDollar = new(new RegionInfo("en-US"));

    private readonly ICurrencyFactory currencyFactory;
    private readonly ICurrencyPairFactory currencyPairFactory;
    private readonly HttpClient httpClient;
    private readonly TimeProvider timeProvider;

    public FederalReserveSystem(
        HttpClient httpClient,
        ICurrencyFactory currencyFactory,
        ICurrencyPairFactory currencyPairFactory,
        TimeProvider timeProvider)
    {
        this.httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        this.currencyFactory = currencyFactory ?? throw new ArgumentNullException(nameof(currencyFactory));
        this.currencyPairFactory = currencyPairFactory ?? throw new ArgumentNullException(nameof(currencyPairFactory));
        this.timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
    }

    public async Task<Money> ConvertCurrencyAsync(
        Money baseMoney,
        CurrencyInfo counterCurrency,
        DateTimeOffset asOn,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(baseMoney);
        ArgumentNullException.ThrowIfNull(counterCurrency);

        var pair = this.currencyPairFactory.Create(baseMoney.Currency, counterCurrency);

        var rate = await this.GetExchangeRateAsync(pair, asOn, cancellationToken).ConfigureAwait(false);

        return new Money(counterCurrency, rate * baseMoney.Amount);
    }

    public async Task<IReadOnlyCollection<CurrencyPair>> GetCurrencyPairsAsync(
        DateTimeOffset asOn,
        CancellationToken cancellationToken)
    {
        ValidateDate(asOn, this.timeProvider);

        var result = new List<CurrencyPair>();

        var rates = await this.GetRatesAsync(asOn, cancellationToken).ConfigureAwait(false);

        foreach (var someCurrency in rates.Keys)
        {
            result.Add(this.currencyPairFactory.Create(UnitedStatesDollar, someCurrency));
            result.Add(this.currencyPairFactory.Create(someCurrency, UnitedStatesDollar));
        }

        return result;
    }

    public async Task<decimal> GetExchangeRateAsync(
        CurrencyPair pair,
        DateTimeOffset asOn,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(pair);

        ValidateDate(asOn, this.timeProvider);

        var rates = await this.GetRatesAsync(asOn, cancellationToken).ConfigureAwait(false);

        if (pair.BaseCurrency == UnitedStatesDollar)
        {
            if (rates.TryGetValue(pair.CounterCurrency, out var rate))
            {
                return rate;
            }
        }
        else if (
            pair.CounterCurrency == UnitedStatesDollar &&
            rates.TryGetValue(pair.BaseCurrency, out var counterRate))
        {
            return decimal.One / counterRate;
        }

        throw new ArgumentException($"Currency pair '{pair}' not supported.", nameof(pair));
    }

    public async Task<IReadOnlyCollection<ExchangeRate>> GetExchangeRatesAsync(
        DateTimeOffset asOn,
        CancellationToken cancellationToken)
    {
        var requestedDate = TimeZoneInfo.ConvertTime(asOn, FederalReserveTimeZone);
        var requestedDateOnly = DateOnly.FromDateTime(requestedDate.DateTime);
        var rawRates = await GetRawExchangeRatesAsync(
            this.httpClient,
            this.timeProvider,
            cancellationToken).ConfigureAwait(false);
        var result = new List<ExchangeRate>();

        foreach (var currencyRates in rawRates.GroupBy(static rate => rate.CurrencyCode, StringComparer.Ordinal))
        {
            var rate = currencyRates
                .Where(observation => observation.AsOn <= requestedDateOnly)
                .MaxBy(static observation => observation.AsOn);

            if (rate is not null)
            {
                var currencyCode = rate.CurrencyCode switch
                {
                    "ZAL" => "ZAR",
                    "VEB" => "VEF",
                    _ => rate.CurrencyCode,
                };
                var observationDate = TimeZoneInfo.ConvertTimeToUtc(
                    rate.AsOn.ToDateTime(TimeOnly.MinValue),
                    FederalReserveTimeZone);

                result.Add(new ExchangeRate(
                    this.currencyPairFactory.Create(UnitedStatesDollar, this.currencyFactory.Create(currencyCode)),
                    new DateTimeOffset(observationDate),
                    rate.Rate));
            }
        }

        if (result.Count == 0)
        {
            throw new InvalidOperationException(
                $"Federal Reserve returned no exchange rates on or before {requestedDateOnly:yyyy-MM-dd}.");
        }

        return result;
    }

    private static TimeZoneInfo FindFederalReserveTimeZone()
    {
        if (TimeZoneInfo.TryFindSystemTimeZoneById("America/New_York", out var ianaTimeZone))
        {
            return ianaTimeZone;
        }

        return TimeZoneInfo.FindSystemTimeZoneById("Eastern Standard Time");
    }

    private static async Task<IReadOnlyCollection<RawExchangeRate>> GetRawExchangeRatesAsync(
        HttpClient httpClient,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        await ExchangeRatesSemaphore.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var now = timeProvider.GetUtcNow();
            if (exchangeRatesCache is not null && now < exchangeRatesCacheExpiration)
            {
                return exchangeRatesCache;
            }

            using var response = await httpClient.GetAsync(
                DataUrl,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken).ConfigureAwait(false);
            _ = response.EnsureSuccessStatusCode();

            var zipStream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            await using (zipStream.ConfigureAwait(false))
            {
                var result = await ReadRawExchangeRatesAsync(zipStream, cancellationToken).ConfigureAwait(false);
                exchangeRatesCache = result;
                exchangeRatesCacheExpiration = timeProvider.GetUtcNow().Add(ExchangeRatesCacheDuration);
                return result;
            }
        }
        finally
        {
            _ = ExchangeRatesSemaphore.Release();
        }
    }

    private static bool IsCurrencyPerUsdSeries(XElement? seriesElement)
    {
        if (seriesElement is null)
        {
            return false;
        }

        if (string.Equals(seriesElement.Attribute("UNIT")?.Value, "Currency:_Per_USD",
                StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var seriesName = seriesElement.Attribute("SERIES_NAME")?.Value;

        if (!string.IsNullOrWhiteSpace(seriesName))
        {
            return seriesName.StartsWith("RXI_", StringComparison.OrdinalIgnoreCase);
        }

        return false;
    }

    private static async Task<IReadOnlyCollection<RawExchangeRate>> ReadRawExchangeRatesAsync(
        Stream zipStream,
        CancellationToken cancellationToken)
    {
        var archive = new ZipArchive(zipStream, ZipArchiveMode.Read);
        await using (archive.ConfigureAwait(false))
        {
            var dataEntry = archive.GetEntry("H10_data.xml")
                ?? throw new InvalidDataException("Federal Reserve H.10 archive did not contain H10_data.xml.");
            var dataStream = await dataEntry.OpenAsync(cancellationToken).ConfigureAwait(false);
            await using (dataStream.ConfigureAwait(false))
            {
                using var xmlReader = XmlReader.Create(dataStream, new XmlReaderSettings { Async = true });
                var xdoc = await XDocument.LoadAsync(xmlReader, LoadOptions.None, cancellationToken)
                    .ConfigureAwait(false);
                var result = new List<RawExchangeRate>();
                var seriesElements = xdoc
                    .Element("{http://www.SDMX.org/resources/SDMXML/schemas/v1_0/message}MessageGroup")
                    ?.Element("{http://www.federalreserve.gov/structure/compact/common}DataSet")
                    ?.Elements("{http://www.federalreserve.gov/structure/compact/H10_H10}Series") ?? [];

                foreach (var seriesElement in seriesElements)
                {
                    var fx = seriesElement?.Attribute("FX")?.Value;
                    var seriesName = seriesElement?.Attribute("SERIES_NAME")?.Value;

                    if (!string.IsNullOrWhiteSpace(fx)
                        && seriesName?.StartsWith("RXI", StringComparison.OrdinalIgnoreCase) == true)
                    {
                        var obsElements = seriesElement?.Elements(
                            "{http://www.federalreserve.gov/structure/compact/common}Obs") ?? [];

                        foreach (var obsElement in obsElements)
                        {
                            var obsStatus = obsElement?.Attribute("OBS_STATUS")?.Value;
                            if (!string.Equals(obsStatus, "ND", StringComparison.Ordinal))
                            {
                                var obsValue = decimal.Parse(
                                    obsElement?.Attribute("OBS_VALUE")?.Value ?? string.Empty,
                                    EnglishUnitedStates);
                                var period = DateOnly.ParseExact(
                                    obsElement?.Attribute("TIME_PERIOD")?.Value ?? string.Empty,
                                    "yyyy-MM-dd",
                                    CultureInfo.InvariantCulture);

                                var obsValueRate = IsCurrencyPerUsdSeries(seriesElement)
                                    ? obsValue
                                    : decimal.One / obsValue;

                                result.Add(new RawExchangeRate(fx, period, obsValueRate));
                            }
                        }
                    }
                }

                if (result.Count == 0)
                {
                    throw new InvalidDataException(
                        "Federal Reserve H.10 archive contained no currency observations.");
                }

                return result;
            }
        }
    }

    private static void ValidateDate(DateTimeOffset asOn, TimeProvider timeProvider)
    {
        if (asOn > timeProvider.GetUtcNow())
        {
            throw new ArgumentException("Exchange rate forecasting are not supported.", nameof(asOn));
        }
    }

    private async Task<Dictionary<CurrencyInfo, decimal>> GetRatesAsync(
        DateTimeOffset asOn,
        CancellationToken cancellationToken)
    {
        var rates = await this.GetExchangeRatesAsync(asOn, cancellationToken).ConfigureAwait(false);
        var result = new Dictionary<CurrencyInfo, decimal>();

        foreach (var rawRate in rates)
        {
            result.Add(rawRate.Pair.CounterCurrency, rawRate.Rate);
        }

        return result;
    }

    private sealed record RawExchangeRate(string CurrencyCode, DateOnly AsOn, decimal Rate);
}
