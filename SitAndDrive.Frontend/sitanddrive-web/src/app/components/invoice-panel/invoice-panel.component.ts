import { Component, EventEmitter, Inject, Input, LOCALE_ID, OnChanges, Output, inject } from '@angular/core';
import { CommonModule, formatNumber } from '@angular/common';
import { FormBuilder, FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { finalize } from 'rxjs/operators';
import { Currency } from '../../models/currency.model';
import {
  Invoice,
  InvoiceTransaction,
  PAYMENT_METHOD_LABELS,
  PaymentMethod,
  TransactionType
} from '../../models/reservation.model';
import { CurrencyService } from '../../services/currency.service';
import { ReservationService } from '../../services/reservation.service';
import { NotificationService } from '../../services/notification.service';
import { MoneyPipe } from '../../pipes/money.pipe';
import { fieldError, integer, maxDecimals, notBlank, positive } from '../../validators/form-validators';

/**
 * Invoice of a closed rental. The invoice is in KM. Before the payment the owner or the admin chooses the
 * currency, and the amount shows today's rate. The admin records the payment, which saves the currency,
 * the amount and the applied rate.
 */
@Component({
  selector: 'app-invoice-panel',
  standalone: true,
  imports: [MoneyPipe, CommonModule, ReactiveFormsModule, MatButtonModule, MatCardModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  templateUrl: './invoice-panel.component.html',
  styleUrl: './invoice-panel.component.scss',
})
export class InvoicePanelComponent implements OnChanges {
  @Input({ required: true }) reservationId!: number;
  /** Only the admin records payments. */
  @Input() canRecordPayment = false;
  @Output() closed = new EventEmitter<void>();

  invoice?: Invoice;
  currencies: Currency[] = [];
  errorMessage = '';
  busy = false;
  /** True while the invoice of the chosen reservation is being read: no money action can run then. */
  loading = false;

  private readonly fb = inject(FormBuilder);

  readonly fieldError = fieldError;
  readonly paymentMethods = [PaymentMethod.Cash, PaymentMethod.Card];

  readonly currencyControl = new FormControl<string>('', { nonNullable: true });

  readonly paymentForm = this.fb.group({
    paymentMethod: [PaymentMethod.Cash, Validators.required],
    // Required only for a card; the rules are switched in the constructor.
    approvalNumber: [null as number | null],
  });

  readonly refundForm = this.fb.group({
    // The upper limit (what is left of the payment) is set when the invoice is loaded.
    amount: [null as number | null, [Validators.required, positive(), maxDecimals(2)]],
    reason: ['', [Validators.required, notBlank(), Validators.maxLength(200)]],
  });

  constructor(
    private reservationService: ReservationService,
    private currencyService: CurrencyService,
    private notify: NotificationService,
    @Inject(LOCALE_ID) private locale: string
  ) {
    // Like the backend validator: a card payment needs an approval number (a whole number > 0), cash has none.
    this.paymentForm.controls.paymentMethod.valueChanges.subscribe((method) => {
      const approval = this.paymentForm.controls.approvalNumber;
      approval.setValidators(method === PaymentMethod.Card ? [Validators.required, integer(), Validators.min(1)] : []);
      if (method !== PaymentMethod.Card) approval.setValue(null);
      approval.updateValueAndValidity();
    });
  }

  /** The base currency is shown as "KM" like on every other screen; other currencies by their code. */
  label(code: string): string {
    return code === 'BAM' ? 'KM' : code;
  }

  /** Amount in the app's regional format, e.g. 1.234,56. */
  money(value: number): string {
    return formatNumber(value, this.locale, '1.2-2');
  }

  ngOnChanges(): void {
    // Another reservation was chosen: forget everything of the previous invoice first, so its amounts are never
    // shown, and no payment, refund or currency change can be sent while the new invoice is not loaded.
    this.invoice = undefined;
    this.errorMessage = '';
    this.paymentForm.reset({ paymentMethod: PaymentMethod.Cash, approvalNumber: null });
    this.refundForm.reset({ amount: null, reason: '' });
    this.load();
    if (this.currencies.length === 0) {
      // Only currencies with a rate can be chosen for a payment.
      this.currencyService.getCurrencies().subscribe({
        next: (currencies) => (this.currencies = currencies.filter((c) => c.rateToBase !== null)),
      });
    }
  }

  get isCard(): boolean {
    return this.paymentForm.controls.paymentMethod.value === PaymentMethod.Card;
  }

  /** Money actions are allowed only on an invoice that is loaded and is not being changed right now. */
  get canAct(): boolean {
    return !!this.invoice && !this.loading && !this.busy;
  }

  get transactions(): InvoiceTransaction[] {
    return this.invoice?.transactions ?? [];
  }

  get canRefund(): boolean {
    return this.canRecordPayment && !!this.invoice?.isPaid && this.invoice.refundableAmount > 0;
  }

  isRefund(transaction: InvoiceTransaction): boolean {
    return transaction.type === TransactionType.Refund;
  }

  /** The backend saves UTC, but SQL Server returns it without "Z", so it is marked here to show local time. */
  asUtc(value: string): string {
    return /Z|[+-]\d\d:\d\d$/.test(value) ? value : `${value}Z`;
  }

  methodLabel(method: number): string {
    return PAYMENT_METHOD_LABELS[method] ?? String(method);
  }

  changeCurrency(code: string): void {
    if (!this.invoice || !this.canAct) {
      return;
    }
    this.busy = true;
    this.currencyControl.disable({ emitEvent: false });
    this.errorMessage = '';
    this.reservationService
      .changeInvoiceCurrency(this.invoice.reservationId, code)
      .pipe(finalize(() => {
        this.busy = false;
        this.currencyControl.enable({ emitEvent: false });
      }))
      .subscribe({
        next: () => this.load(),
        error: (err) => {
          this.errorMessage = err.error?.message || 'Valuta nije promijenjena.';
          this.load();
        },
      });
  }

  recordPayment(): void {
    const invoice = this.invoice;
    if (!invoice || !this.canAct || invoice.amountDue === null) {
      return;
    }
    if (this.paymentForm.invalid) {
      this.paymentForm.markAllAsTouched();
      return;
    }

    const method = this.paymentForm.controls.paymentMethod.value!;
    const amount = `${this.money(invoice.amountDue)} ${this.label(invoice.currencyCode)}`;
    this.notify
      .confirm('Evidentiranje uplate', `Evidentirati uplatu ${amount} (${this.methodLabel(method)})? Nakon uplate valuta se ne može mijenjati.`, 'Evidentiraj uplatu')
      .subscribe((confirmed) => confirmed && this.sendPayment(invoice));
  }

  /**
   * Sends the amount and currency the admin saw and confirmed. If the rate or the currency changed in the
   * meantime, the backend refuses the payment instead of saving an amount nobody confirmed.
   */
  private sendPayment(invoice: Invoice): void {
    const { paymentMethod, approvalNumber } = this.paymentForm.getRawValue();
    this.busy = true;
    this.errorMessage = '';
    this.reservationService
      .payInvoice(invoice.reservationId, {
        paymentMethod: paymentMethod!,
        approvalNumber: paymentMethod === PaymentMethod.Card ? Number(approvalNumber) : null,
        expectedAmount: invoice.amountDue!,
        expectedCurrencyCode: invoice.currencyCode,
      })
      .pipe(finalize(() => (this.busy = false)))
      .subscribe({
        next: () => {
          this.notify.success('Uplata je evidentirana.');
          this.paymentForm.reset({ paymentMethod: PaymentMethod.Cash, approvalNumber: null });
          this.load();
        },
        error: (err) => {
          this.errorMessage = err.error?.message || 'Uplata nije evidentirana.';
          this.load(); // show the current amount, so the admin can confirm it again
        },
      });
  }

  refund(): void {
    const invoice = this.invoice;
    if (!invoice || !this.canAct) {
      return;
    }
    if (this.refundForm.invalid) {
      this.refundForm.markAllAsTouched();
      return;
    }

    const amount = Number(String(this.refundForm.controls.amount.value).replace(',', '.'));
    this.notify
      .confirm('Povrat novca', `Vratiti ${this.money(amount)} ${this.label(invoice.currencyCode)} kupcu (${this.methodLabel(this.payments[0].paymentMethod)})? Povrat se ne može poništiti.`, 'Vrati novac', true)
      .subscribe((confirmed) => confirmed && this.sendRefund(invoice, amount));
  }

  private sendRefund(invoice: Invoice, amount: number): void {
    this.busy = true;
    this.errorMessage = '';
    this.reservationService
      .refundPayment(invoice.reservationId, { amount, reason: this.refundForm.controls.reason.value!.trim() })
      .pipe(finalize(() => (this.busy = false)))
      .subscribe({
        next: () => {
          this.notify.success('Povrat je evidentiran.');
          this.refundForm.reset({ amount: null, reason: '' });
          this.load();
        },
        error: (err) => (this.errorMessage = err.error?.message || 'Povrat nije evidentiran.'),
      });
  }

  get payments(): InvoiceTransaction[] {
    return this.transactions.filter((t) => t.type === TransactionType.Payment);
  }

  downloadPdf(): void {
    this.reservationService.downloadInvoicePdf(this.reservationId).subscribe({
      error: (err) => (this.errorMessage = err.error?.message || 'PDF se ne može preuzeti.'),
    });
  }

  private load(): void {
    const id = this.reservationId;
    this.loading = true;
    this.reservationService
      .getInvoice(id)
      .pipe(finalize(() => (this.loading = false)))
      .subscribe({
        next: (invoice) => {
          // A late answer for a reservation that is no longer chosen is ignored.
          if (id !== this.reservationId) return;
          this.invoice = invoice;
          this.currencyControl.setValue(invoice.currencyCode, { emitEvent: false });
          // A refund can be at most what is left of the payment.
          this.refundForm.controls.amount.setValidators([
            Validators.required, positive(), maxDecimals(2), Validators.max(invoice.refundableAmount),
          ]);
          this.refundForm.controls.amount.updateValueAndValidity();
        },
        error: (err) => {
          if (id !== this.reservationId) return;
          this.invoice = undefined;
          this.errorMessage = err.error?.message || 'Račun se ne može učitati.';
        },
      });
  }
}
