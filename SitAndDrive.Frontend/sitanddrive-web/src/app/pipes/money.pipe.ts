import { Inject, LOCALE_ID, Pipe, PipeTransform } from '@angular/core';
import { formatNumber } from '@angular/common';

/**
 * An amount with two decimals in the app's format and its currency:
 * {{ 1234.5 | money }} gives "1.234,50 KM", {{ 230.08 | money:'EUR' }} gives "230,08 EUR".
 * The base currency BAM is shown as "KM", like everywhere in the app.
 */
@Pipe({ name: 'money', standalone: false })
export class MoneyPipe implements PipeTransform {
  constructor(@Inject(LOCALE_ID) private locale: string) {}

  transform(value: number | null | undefined, currencyCode = 'BAM'): string {
    if (value === null || value === undefined) {
      return '';
    }
    const currency = currencyCode === 'BAM' ? 'KM' : currencyCode;
    return `${formatNumber(value, this.locale, '1.2-2')} ${currency}`;
  }
}
