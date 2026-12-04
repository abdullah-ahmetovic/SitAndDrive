namespace Market.Application.Modules.Finance.ExchangeRates;

/// <summary>
/// The convertible mark is pegged to the euro by the currency board (1 EUR = 1.95583 KM).
/// The seeded EUR rate is therefore the only one and cannot be added to or deleted.
/// </summary>
public static class FixedRate
{
    public const string EuroCode = "EUR";
}
