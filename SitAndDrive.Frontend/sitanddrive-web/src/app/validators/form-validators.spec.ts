import { localDay, toDay } from './form-validators';

describe('form-validators dates', () => {
  afterEach(() => vi.useRealTimers());

  it('localDay gives the local calendar day, also just after midnight', () => {
    vi.useFakeTimers();
    vi.setSystemTime(new Date(2030, 0, 1, 0, 30)); // 00:30 on 1 January, local time

    expect(localDay()).toBe('2030-01-01');
    expect(localDay(1)).toBe('2030-01-02');
    expect(localDay(-1)).toBe('2029-12-31');
  });

  it('toDay compares dates without the time of day', () => {
    expect(toDay('2030-06-10')).toBe(new Date(2030, 5, 10).getTime());
    expect(toDay('2030-06-10T15:45:00')).toBe(toDay('2030-06-10'));
  });
});
