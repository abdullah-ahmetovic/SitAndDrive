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

describe('form-validators rental period', () => {
  afterEach(() => vi.useRealTimers());

  it('pickupDay allows tomorrow up to 365 days ahead, like the backend', async () => {
    const { FormControl } = await import('@angular/forms');
    const { pickupDay } = await import('./form-validators');
    vi.useFakeTimers();
    vi.setSystemTime(new Date(2030, 5, 1, 12, 0)); // 1 June 2030

    expect(pickupDay()(new FormControl('2030-06-01'))).toEqual({ pickupTooEarly: true });
    expect(pickupDay()(new FormControl('2030-06-02'))).toBeNull();
    expect(pickupDay()(new FormControl('2031-06-01'))).toBeNull();
    expect(pickupDay()(new FormControl('2031-06-02'))).toEqual({ pickupTooLate: true });
  });

  it('returnAfter needs at least one whole day after the pickup', async () => {
    const { FormControl, FormGroup } = await import('@angular/forms');
    const { returnAfter } = await import('./form-validators');
    const form = new FormGroup({
      from: new FormControl('2030-06-10'),
      to: new FormControl('2030-06-10', returnAfter('from'))
    });
    // The validator reads the sibling field, which exists only once the group is built.
    form.controls.to.updateValueAndValidity();

    expect(form.controls.to.errors).toEqual({ returnBeforePickup: true });
    form.controls.to.setValue('2030-06-11');
    expect(form.controls.to.errors).toBeNull();
  });
});
