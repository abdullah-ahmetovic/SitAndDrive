import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';

// Shared form rules that mirror the backend validators, so a wrong value is stopped
// in the form with a message next to the field instead of coming back from the API.

const isEmpty = (value: unknown) => value === null || value === undefined || value === '';

/** Text that is only spaces counts as empty (the backend NotEmpty rule rejects it). */
export function notBlank(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null =>
    typeof control.value === 'string' && control.value.length > 0 && control.value.trim().length === 0
      ? { blank: true }
      : null;
}

/** The number must be greater than 0 (0 itself is not allowed). Accepts "," as the decimal sign. */
export function positive(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null =>
    isEmpty(control.value) || Number(String(control.value).replace(',', '.')) > 0 ? null : { positive: true };
}

/** At most the given number of decimals, e.g. 2 for money. Accepts "," and ".". */
export function maxDecimals(max: number): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    if (isEmpty(control.value)) return null;
    const decimals = String(control.value).replace(',', '.').split('.')[1] ?? '';
    return decimals.length <= max ? null : { decimals: { max } };
  };
}

/** Whole numbers only (year, days, approval number). */
export function integer(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null =>
    isEmpty(control.value) || /^-?\d+$/.test(String(control.value)) ? null : { integer: true };
}

/** A date (yyyy-MM-dd or Date) that must not be after today. */
export function notFutureDate(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    if (isEmpty(control.value)) return null;
    return toDay(control.value) > toDay(new Date()) ? { futureDate: true } : null;
  };
}

/** The person must be at least the given age today (birth date field). */
export function minAge(years: number): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    if (isEmpty(control.value)) return null;
    const today = new Date();
    const limit = new Date(today.getFullYear() - years, today.getMonth(), today.getDate());
    return toDay(control.value) > toDay(limit) ? { minAge: { years } } : null;
  };
}

/** The birth date is not further back than the given number of years (catches typos like 1825). */
export function maxAge(years: number): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    if (isEmpty(control.value)) return null;
    const today = new Date();
    const limit = new Date(today.getFullYear() - years, today.getMonth(), today.getDate());
    return toDay(control.value) < toDay(limit) ? { maxAge: { years } } : null;
  };
}

/** A reservation can be made at most this many days ahead (backend RentalPeriodRules.MaxDaysAhead). */
export const RENTAL_MAX_DAYS_AHEAD = 365;

/** The pickup day of a rental: from tomorrow to RENTAL_MAX_DAYS_AHEAD days ahead, like the backend RentalPeriodRules. */
export function pickupDay(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    if (isEmpty(control.value)) return null;
    const day = toDay(control.value);
    if (day < toDay(localDay(1))) return { pickupTooEarly: true };
    if (day > toDay(localDay(RENTAL_MAX_DAYS_AHEAD))) return { pickupTooLate: true };
    return null;
  };
}

/** The return day is at least one day after the pickup day in the sibling field (whole days are rented). */
export function returnAfter(pickupField: string): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const pickup = control.parent?.get(pickupField)?.value;
    if (isEmpty(control.value) || isEmpty(pickup)) return null;
    return toDay(control.value) <= toDay(pickup) ? { returnBeforePickup: true } : null;
  };
}

/**
 * A calendar day as yyyy-MM-dd in local time (BiH), e.g. localDay(1) is tomorrow.
 * new Date().toISOString() would give the UTC day, which is still yesterday between 00:00 and 01:00 here.
 */
export function localDay(daysFromToday = 0): string {
  const d = new Date();
  d.setDate(d.getDate() + daysFromToday);
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}

/** Day number of a date, so dates are compared without the time of day. */
export function toDay(value: string | Date): number {
  const d = typeof value === 'string' ? new Date(value.slice(0, 10) + 'T00:00:00') : value;
  return new Date(d.getFullYear(), d.getMonth(), d.getDate()).getTime();
}

/** The message shown under a field for its first error, the same text on every form. */
export function fieldError(control: AbstractControl | null, custom: Record<string, string> = {}): string {
  const errors = control?.errors;
  if (!errors) return '';

  const key = Object.keys(errors)[0];
  if (custom[key]) return custom[key];

  const e = errors[key];
  switch (key) {
    case 'required': return 'Ovo polje je obavezno.';
    case 'blank': return 'Polje ne može sadržavati samo razmake.';
    case 'maxlength': return `Najviše ${e.requiredLength} znakova.`;
    case 'minlength': return `Najmanje ${e.requiredLength} znakova.`;
    case 'min': return `Najmanja vrijednost je ${e.min}.`;
    case 'max': return `Najveća vrijednost je ${e.max}.`;
    case 'positive': return 'Vrijednost mora biti veća od 0.';
    case 'decimals': return `Najviše ${e.max} decimale.`;
    case 'integer': return 'Unesite cijeli broj.';
    case 'email': return 'Unesite ispravan email.';
    case 'futureDate': return 'Datum ne može biti u budućnosti.';
    case 'minAge': return `Morate imati najmanje ${e.years} godina.`;
    case 'maxAge': return `Datum nije ispravan (najviše ${e.years} godina).`;
    case 'pickupTooEarly': return 'Preuzimanje je moguće najranije sutra.';
    case 'pickupTooLate': return `Rezervacija je moguća najviše ${RENTAL_MAX_DAYS_AHEAD} dana unaprijed.`;
    case 'returnBeforePickup': return 'Datum povratka mora biti poslije datuma preuzimanja.';
    case 'pattern': return 'Vrijednost nije u ispravnom formatu.';
    default: return 'Vrijednost nije ispravna.';
  }
}
