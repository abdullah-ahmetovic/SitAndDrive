import { Component, Inject, LOCALE_ID, OnInit } from '@angular/core';
import { CommonModule, formatDate } from '@angular/common';
import { FormBuilder, FormGroup, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { positive } from '../../../validators/form-validators';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { finalize } from 'rxjs/operators';
import { Currency, ExchangeRate } from '../../../models/currency.model';
import { CurrencyService } from '../../../services/currency.service';
import { NotificationService } from '../../../services/notification.service';

/**
 * Exchange rate list for administrators: rate history, a new rate and deleting a rate.
 * Rates are never edited. A new rate is valid from its date, and older rates stay for past payments.
 */
@Component({
  selector: 'app-exchange-rates-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatPaginatorModule,
    MatProgressSpinnerModule,
    MatSelectModule,
    MatTableModule,
  ],
  templateUrl: './exchange-rates-page.component.html',
  styleUrl: './exchange-rates-page.component.scss',
})
export class ExchangeRatesPageComponent implements OnInit {
  displayedColumns = ['currencyCode', 'rateToBase', 'validFromUtc', 'source', 'actions'];
  rates: ExchangeRate[] = [];
  totalItems = 0;
  page = 1;
  pageSize = 10;
  loading = false;
  errorMessage = '';

  /** Currencies that can have a rate: every currency except the base currency KM. */
  currencies: Currency[] = [];

  /** EUR has a fixed rate (1,95583 KM), so only the other currencies get new rates. */
  get editableCurrencies(): Currency[] {
    return this.currencies.filter((c) => c.code !== 'EUR');
  }
  currencyFilter: string | null = null;

  form: FormGroup;
  saving = false;
  formError = '';
  today = new Date().toISOString().slice(0, 10);

  constructor(
    private fb: FormBuilder,
    private currencyService: CurrencyService,
    private notify: NotificationService,
    @Inject(LOCALE_ID) private locale: string
  ) {
    this.form = this.fb.group({
      currencyCode: ['', Validators.required],
      // the smallest positive number with 6 decimals
      // positive() reads "0,5" as 0.5; Angular's min() read it as 0 and rejected every rate below 1 written with a comma.
      rateToBase: [null as number | null, [Validators.required, positive(), Validators.pattern(/^\d+([.,]\d{1,6})?$/)]],
      validFrom: [this.today, Validators.required],
    });
  }

  ngOnInit(): void {
    this.currencyService.getCurrencies().subscribe({
      next: (currencies) => (this.currencies = currencies.filter((c) => !c.isBase)),
      error: (err) => (this.errorMessage = err.error?.message || 'Valute se ne mogu učitati.'),
    });
    this.loadRates();
  }

  loadRates(): void {
    this.loading = true;
    this.errorMessage = '';
    this.currencyService
      .getRates(this.page, this.pageSize, this.currencyFilter)
      .pipe(finalize(() => (this.loading = false)))
      .subscribe({
        next: (result) => {
          this.rates = result.items;
          this.totalItems = result.totalItems;
        },
        error: (err) => {
          this.rates = [];
          this.totalItems = 0;
          this.errorMessage = err.error?.message || 'Greška pri učitavanju kursne liste.';
        },
      });
  }

  onPageChange(event: PageEvent): void {
    this.page = event.pageIndex + 1;
    this.pageSize = event.pageSize;
    this.loadRates();
  }

  applyFilter(): void {
    this.page = 1;
    this.loadRates();
  }

  addRate(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    this.saving = true;
    this.formError = '';

    this.currencyService
      .createRate({
        currencyCode: value.currencyCode,
        rateToBase: Number(String(value.rateToBase).replace(',', '.')),
        // a calendar day is saved as midnight UTC
        validFromUtc: `${value.validFrom}T00:00:00Z`,
      })
      .pipe(finalize(() => (this.saving = false)))
      .subscribe({
        next: () => {
          this.notify.success(`Kurs za ${value.currencyCode} je sačuvan.`);
          this.form.patchValue({ rateToBase: null });
          this.form.controls['rateToBase'].markAsUntouched();
          this.loadRates();
        },
        error: (err) => (this.formError = err.error?.message || 'Kurs nije sačuvan.'),
      });
  }

  deleteRate(rate: ExchangeRate): void {
    const validFrom = formatDate(rate.validFromUtc, 'dd.MM.yyyy.', this.locale);
    this.notify
      .confirm('Brisanje kursa', `Obrisati kurs ${rate.currencyCode} koji važi od ${validFrom}? Ranija plaćanja zadržavaju svoj kurs.`, 'Obriši', true)
      .subscribe((confirmed) => {
        if (!confirmed) {
          return;
        }
        this.currencyService.deleteRate(rate.id).subscribe({
          next: () => {
            this.notify.success('Kurs je obrisan.');
            this.loadRates();
          },
          error: (err) => this.notify.errorFrom(err, 'Kurs nije obrisan.'),
        });
      });
  }
}
