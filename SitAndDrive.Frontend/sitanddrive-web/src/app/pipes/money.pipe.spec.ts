import { registerLocaleData } from '@angular/common';
import localeBs from '@angular/common/locales/bs';
import { MoneyPipe } from './money.pipe';

describe('MoneyPipe', () => {
  registerLocaleData(localeBs);
  const pipe = new MoneyPipe('bs');

  it('shows KM for the base currency', () => {
    expect(pipe.transform(1234.5)).toBe('1.234,50 KM');
  });

  it('shows the code of another currency', () => {
    expect(pipe.transform(230.08, 'EUR')).toBe('230,08 EUR');
  });

  it('shows nothing for a missing amount', () => {
    expect(pipe.transform(null)).toBe('');
  });
});
