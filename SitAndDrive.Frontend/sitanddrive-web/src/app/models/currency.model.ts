// Currencies and exchange rates from the 2026/27 course starter.
// The base currency is KM (BAM). rateToBase = how many KM one unit of a currency is worth (EUR = 1.95583).

/** GET /Currencies: enabled currencies, the base currency first. */
export interface Currency {
  code: string;
  name: string;
  symbol: string;
  decimalPlaces: number;
  isBase: boolean;
  /** Rate valid now; 1 for KM, null while a currency has no rate. */
  rateToBase: number | null;
  rateValidFromUtc: string | null;
}

/** GET /Currencies/rates: the exchange rate history, newest first. */
export interface ExchangeRate {
  id: number;
  currencyCode: string;
  rateToBase: number;
  validFromUtc: string;
  source: string;
}

export interface ExchangeRatePage {
  items: ExchangeRate[];
  totalItems: number;
}

/** POST /Currencies/rates: rates are never edited, a new rate is added instead. */
export interface CreateExchangeRate {
  currencyCode: string;
  rateToBase: number;
  validFromUtc: string;
}

/** POST /Currencies/rates/refresh */
export interface RefreshExchangeRatesResult {
  updated: number;
  source: string;
  skipped: string[];
}
