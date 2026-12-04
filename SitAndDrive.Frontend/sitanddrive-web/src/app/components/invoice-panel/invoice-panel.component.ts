import { Component, EventEmitter, Inject, Input, LOCALE_ID, OnChanges, Output } from '@angular/core';
import { CommonModule, formatNumber } from '@angular/common';
import { FormsModule } from '@angular/forms';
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

/**
 * Invoice of a closed rental. The invoice is in KM. Before the payment the owner or the admin chooses the
 * currency, and the amount shows today's rate. The admin records the payment, which saves the currency,
 * the amount and the applied rate.
 */
@Component({
  selector: 'app-invoice-panel',
  standalone: true,
  imports: [CommonModule, FormsModule, MatButtonModule, MatCardModule, MatFormFieldModule, MatInputModule, MatSelectModule],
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
  successMessage = '';
  busy = false;

  readonly paymentMethods = [PaymentMethod.Cash, PaymentMethod.Card];
  paymentMethod = PaymentMethod.Cash;
  approvalNumber: number | null = null;

  refundAmount: number | null = null;
  refundReason = '';

  constructor(
    private reservationService: ReservationService,
    private currencyService: CurrencyService,
    private notify: NotificationService,
    @Inject(LOCALE_ID) private locale: string
  ) {}

  /** The base currency is shown as "KM" like on every other screen; other currencies by their code. */
  label(code: string): string {
    return code === 'BAM' ? 'KM' : code;
  }

  /** Amount in the app's regional format, e.g. 1.234,56. */
  money(value: number): string {
    return formatNumber(value, this.locale, '1.2-2');
  }

  ngOnChanges(): void {
    this.successMessage = '';
    this.load();
    if (this.currencies.length === 0) {
      // Only currencies with a rate can be chosen for a payment.
      this.currencyService.getCurrencies().subscribe({
        next: (currencies) => (this.currencies = currencies.filter((c) => c.rateToBase !== null)),
      });
    }
  }

  get isCard(): boolean {
    return this.paymentMethod === PaymentMethod.Card;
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
    this.busy = true;
    this.errorMessage = '';
    this.successMessage = '';
    this.reservationService
      .changeInvoiceCurrency(this.reservationId, code)
      .pipe(finalize(() => (this.busy = false)))
      .subscribe({
        next: () => this.load(),
        error: (err) => {
          this.errorMessage = err.error?.message || 'Valuta nije promijenjena.';
          this.load();
        },
      });
  }

  recordPayment(): void {
    if (!this.invoice || this.busy) {
      return;
    }
    // The backend expects a whole number greater than 0 (long).
    if (this.isCard && !(this.approvalNumber && Number.isInteger(Number(this.approvalNumber)) && this.approvalNumber > 0)) {
      this.errorMessage = 'Broj odobrenja je obavezan za plaćanje karticom i mora biti cijeli broj veći od 0.';
      return;
    }

    const amount = `${this.money(this.invoice.amountDue ?? 0)} ${this.label(this.invoice.currencyCode)}`;
    this.notify
      .confirm('Evidentiranje uplate', `Evidentirati uplatu ${amount} (${this.methodLabel(this.paymentMethod)})? Nakon uplate valuta se ne može mijenjati.`, 'Evidentiraj uplatu')
      .subscribe((confirmed) => confirmed && this.sendPayment());
  }

  private sendPayment(): void {
    this.busy = true;
    this.errorMessage = '';
    this.reservationService
      .payInvoice(this.reservationId, {
        paymentMethod: this.paymentMethod,
        approvalNumber: this.isCard ? this.approvalNumber : null,
      })
      .pipe(finalize(() => (this.busy = false)))
      .subscribe({
        next: () => {
          this.notify.success('Uplata je evidentirana.');
          this.approvalNumber = null;
          this.load();
        },
        error: (err) => (this.errorMessage = err.error?.message || 'Uplata nije evidentirana.'),
      });
  }

  refund(): void {
    if (!this.invoice || this.busy) {
      return;
    }
    const amount = Number(this.refundAmount);
    if (!(amount > 0) || amount > this.invoice.refundableAmount || !/^\d+(\.\d{1,2})?$/.test(String(amount))) {
      this.errorMessage = `Iznos povrata mora biti između 0,01 i ${this.money(this.invoice.refundableAmount)} ${this.label(this.invoice.currencyCode)}.`;
      return;
    }
    if (!this.refundReason.trim()) {
      this.errorMessage = 'Razlog povrata je obavezan.';
      return;
    }
    this.notify
      .confirm('Povrat novca', `Vratiti ${this.money(amount)} ${this.label(this.invoice.currencyCode)} kupcu (${this.methodLabel(this.payments[0].paymentMethod)})? Povrat se ne može poništiti.`, 'Vrati novac', true)
      .subscribe((confirmed) => confirmed && this.sendRefund(amount));
  }

  private sendRefund(amount: number): void {
    this.busy = true;
    this.errorMessage = '';
    this.successMessage = '';
    this.reservationService
      .refundPayment(this.reservationId, { amount, reason: this.refundReason.trim() })
      .pipe(finalize(() => (this.busy = false)))
      .subscribe({
        next: () => {
          this.notify.success('Povrat je evidentiran.');
          this.refundAmount = null;
          this.refundReason = '';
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
    this.reservationService.getInvoice(this.reservationId).subscribe({
      next: (invoice) => (this.invoice = invoice),
      error: (err) => (this.errorMessage = err.error?.message || 'Račun se ne može učitati.'),
    });
  }
}
