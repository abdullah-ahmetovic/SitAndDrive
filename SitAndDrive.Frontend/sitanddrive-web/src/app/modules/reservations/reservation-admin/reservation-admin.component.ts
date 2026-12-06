import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { AbstractControl, FormControl, FormGroup, FormsModule, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { Observable } from 'rxjs';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatSortModule, Sort } from '@angular/material/sort';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { ReservationService } from '../../../services/reservation.service';
import { InvoicePanelComponent } from '../../../components/invoice-panel/invoice-panel.component';
import {
  RESERVATION_STATUS_LABELS,
  ReservationFilter,
  ReservationListItem,
  ReservationStatus
} from '../../../models/reservation.model';
import { NotificationService } from '../../../services/notification.service';
import { fieldError, localDay, maxDecimals, notFutureDate, toDay } from '../../../validators/form-validators';

@Component({
  selector: 'app-reservation-admin',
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
    MatSortModule,
    MatProgressSpinnerModule,
    MatSelectModule,
    MatTableModule,
    InvoicePanelComponent,
  ],
  templateUrl: './reservation-admin.component.html',
  styleUrl: './reservation-admin.component.scss'
})
export class ReservationAdminComponent implements OnInit {
  displayedColumns = ['id', 'car', 'customer', 'pickup', 'return', 'days', 'status', 'actions'];
  reservations: ReservationListItem[] = [];
  totalItems = 0;
  page = 1;
  pageSize = 10;
  loading = false;
  errorMessage = '';

  // Requests that wait for a decision come first.
  filter: ReservationFilter = { status: ReservationStatus.Pending };

  readonly statuses = Object.entries(RESERVATION_STATUS_LABELS).map(([value, label]) => ({
    value: Number(value) as ReservationStatus,
    label
  }));

  today = localDay();
  closing?: ReservationListItem;
  closeError = '';
  readonly fieldError = fieldError;

  // The same rules as the backend close validator and handler.
  closeForm = new FormGroup({
    returnedDate: new FormControl('', [Validators.required, notFutureDate(), (c: AbstractControl) => this.notBeforePickup(c)]),
    discount: new FormControl<number | null>(0, [Validators.required, Validators.min(0), maxDecimals(2)])
  });
  saving = false;
  /** Reservation whose invoice is open in the invoice panel. */
  invoiceReservationId?: number;

  constructor(private reservationService: ReservationService, private notify: NotificationService) {}

  ngOnInit(): void {
    this.loadReservations();
  }

  loadReservations(): void {
    this.loading = true;
    this.errorMessage = '';

    this.reservationService.getReservations(this.page, this.pageSize, this.filter).subscribe({
      next: (result) => {
        this.reservations = result.items;
        this.totalItems = result.totalItems;
        this.loading = false;
      },
      error: (err) => {
        this.reservations = [];
        this.totalItems = 0;
        this.errorMessage = err.error?.message || 'Greška pri učitavanju rezervacija.';
        this.loading = false;
      }
    });
  }

  /** A click on a column header sorts on the server and starts again from the first page. */
  onSortChange(sort: Sort): void {
    this.filter.sortBy = sort.direction ? sort.active : null;
    this.filter.sortDescending = sort.direction === 'desc';
    this.page = 1;
    this.loadReservations();
  }

  onPageChange(event: PageEvent): void {
    this.page = event.pageIndex + 1;
    this.pageSize = event.pageSize;
    this.loadReservations();
  }

  applyFilter(): void {
    this.page = 1;
    this.loadReservations();
  }

  resetFilter(): void {
    // Reset clears the filters, the sorting chosen in the table stays.
    this.filter = { status: ReservationStatus.Pending, sortBy: this.filter.sortBy, sortDescending: this.filter.sortDescending };
    this.applyFilter();
  }

  isPending(reservation: ReservationListItem): boolean {
    return reservation.status === ReservationStatus.Pending;
  }

  isApproved(reservation: ReservationListItem): boolean {
    return reservation.status === ReservationStatus.Approved;
  }

  isCompleted(reservation: ReservationListItem): boolean {
    return reservation.status === ReservationStatus.Completed;
  }

  statusText(reservation: ReservationListItem): string {
    const label = RESERVATION_STATUS_LABELS[reservation.status];
    return reservation.isLateCancellation ? `${label} (kasno)` : label;
  }

  approve(reservation: ReservationListItem): void {
    this.notify
      .confirm('Odobravanje rezervacije', `Odobriti rezervaciju #${reservation.id} za ${reservation.customerName}?`, 'Odobri')
      .subscribe((confirmed) => {
        if (confirmed) {
          this.decide(this.reservationService.approve(reservation.id), 'Rezervacija je odobrena.');
        }
      });
  }

  reject(reservation: ReservationListItem): void {
    this.notify
      .confirm('Odbijanje rezervacije', `Odbiti rezervaciju #${reservation.id} za ${reservation.customerName}?`, 'Odbij', true)
      .subscribe((confirmed) => {
        if (confirmed) {
          this.decide(this.reservationService.reject(reservation.id), 'Rezervacija je odbijena.');
        }
      });
  }

  /** The customer did not come for the car: the reservation is closed without an invoice and the car is free again. */
  markNoShow(reservation: ReservationListItem): void {
    this.notify
      .confirm(
        'Nepreuzeta rezervacija',
        `Kupac ${reservation.customerName} nije preuzeo auto za rezervaciju #${reservation.id}? Rezervacija se zatvara bez računa.`,
        'Nije preuzeto',
        true)
      .subscribe((confirmed) => {
        if (confirmed) {
          this.decide(this.reservationService.markNoShow(reservation.id), 'Rezervacija je označena kao nepreuzeta.');
        }
      });
  }

  startClosing(reservation: ReservationListItem): void {
    this.closing = reservation;
    this.closeForm.reset({ returnedDate: this.today, discount: 0 });
    this.closeForm.markAllAsTouched();
    this.closeError = '';
    this.invoiceReservationId = undefined;
  }

  cancelClosing(): void {
    this.closing = undefined;
  }

  closeRental(): void {
    if (!this.closing) {
      return;
    }

    this.closeForm.markAllAsTouched();
    if (this.closeForm.invalid) {
      return;
    }

    const id = this.closing.id;
    const value = this.closeForm.getRawValue();

    this.notify
      .confirm('Zatvaranje najma', `Zatvoriti najam #${id} (${this.closing.carName}) i napraviti račun? Ovo se ne može poništiti.`, 'Zatvori najam')
      .subscribe((ok) => {
        if (!ok) {
          return;
        }
        this.saving = true;
        this.reservationService.close(id, {
          returnedDate: value.returnedDate!,
          discount: Number(value.discount)
        }).subscribe({
          next: () => {
            this.saving = false;
            this.closing = undefined;
            this.notify.success('Najam je zatvoren i račun je napravljen.');
            this.loadReservations();
            this.showInvoice(id);
          },
          error: (err) => {
            this.saving = false;
            // A discount above the base price is shown at the discount field.
            if (err.error?.code === 'reservation.discount_too_high') {
              this.closeForm.controls.discount.setErrors({ tooHigh: true });
              return;
            }
            this.closeError = err.error?.message || 'Greška pri zatvaranju rezervacije.';
          }
        });
      });
  }

  /**
   * Only an approved rental whose pickup day has come can be closed (the backend rejects an earlier return).
   * From the same day the admin can also mark that the customer did not come.
   */
  canClose(reservation: ReservationListItem): boolean {
    return this.isApproved(reservation) && toDay(reservation.pickupDate) <= toDay(this.today);
  }

  /** An approved rental past its planned return day that is not closed yet: the car has not come back. */
  isOverdue(reservation: ReservationListItem): boolean {
    return this.isApproved(reservation) && toDay(reservation.returnDate) < toDay(this.today);
  }

  /** The car cannot come back before it was picked up. */
  private notBeforePickup(control: AbstractControl): ValidationErrors | null {
    if (!control.value || !this.closing) {
      return null;
    }
    return toDay(control.value) < toDay(this.closing.pickupDate) ? { beforePickup: true } : null;
  }

  showInvoice(id: number): void {
    this.closing = undefined;
    this.invoiceReservationId = id;
  }

  private decide(request: Observable<void>, successMessage: string): void {
    request.subscribe({
      next: () => {
        this.notify.success(successMessage);
        this.loadReservations();
      },
      error: (err) => this.notify.errorFrom(err, 'Akcija nije uspjela.')
    });
  }
}
