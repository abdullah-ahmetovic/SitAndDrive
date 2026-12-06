import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { ReservationService } from '../../../services/reservation.service';
import { InvoicePanelComponent } from '../../../components/invoice-panel/invoice-panel.component';
import {
  RESERVATION_STATUS_LABELS,
  ReservationListItem,
  ReservationStatus
} from '../../../models/reservation.model';
import { NotificationService } from '../../../services/notification.service';
import { fieldError, toDay } from '../../../validators/form-validators';

@Component({
  selector: 'app-my-reservations',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatPaginatorModule,
    MatProgressSpinnerModule,
    MatSelectModule,
    MatTableModule,
    InvoicePanelComponent,
  ],
  templateUrl: './my-reservations.component.html',
  styleUrl: './my-reservations.component.scss'
})
export class MyReservationsComponent implements OnInit {
  displayedColumns = ['car', 'pickup', 'return', 'days', 'status', 'actions'];
  reservations: ReservationListItem[] = [];
  totalItems = 0;
  page = 1;
  statusFilter: ReservationStatus | null = null;
  readonly statuses = Object.entries(RESERVATION_STATUS_LABELS).map(([value, label]) => ({
    value: Number(value) as ReservationStatus,
    label
  }));
  pageSize = 10;
  loading = false;
  errorMessage = '';

  private readonly fb = inject(FormBuilder);
  readonly fieldError = fieldError;

  readonly ratings = [5, 4, 3, 2, 1];
  /** Max comment length, the same as CarReview.Constraints.CommentMaxLength on the backend. */
  readonly commentMaxLength = 500;
  reviewing?: ReservationListItem;
  readonly reviewForm = this.fb.nonNullable.group({
    rating: [5, [Validators.required, Validators.min(1), Validators.max(5)]],
    comment: ['', [Validators.maxLength(this.commentMaxLength)]]
  });
  reviewError = '';
  saving = false;

  /** Reservation whose invoice is open: the customer chooses the payment currency there. */
  invoiceReservationId?: number;

  constructor(private reservationService: ReservationService, private notify: NotificationService) {}

  ngOnInit(): void {
    this.loadReservations();
  }

  loadReservations(): void {
    this.loading = true;
    this.errorMessage = '';

    this.reservationService.getMyReservations(this.page, this.pageSize, this.statusFilter).subscribe({
      next: (result) => {
        this.reservations = result.items;
        this.totalItems = result.totalItems;
        this.loading = false;
      },
      error: (err) => {
        this.errorMessage = err.error?.message || 'Greška pri učitavanju rezervacija.';
        this.loading = false;
      }
    });
  }

  onPageChange(event: PageEvent): void {
    this.page = event.pageIndex + 1;
    this.pageSize = event.pageSize;
    this.loadReservations();
  }

  /** Waiting or approved, and only before the pickup day starts (00:00 here), like the backend cancel rule. */
  canCancel(reservation: ReservationListItem): boolean {
    const active = reservation.status === ReservationStatus.Pending || reservation.status === ReservationStatus.Approved;
    return active && Date.now() < toDay(reservation.pickupDate);
  }

  hasInvoice(reservation: ReservationListItem): boolean {
    return reservation.status === ReservationStatus.Completed;
  }

  canReview(reservation: ReservationListItem): boolean {
    return reservation.status === ReservationStatus.Completed && !reservation.isReviewed;
  }

  startReview(reservation: ReservationListItem): void {
    this.reviewing = reservation;
    this.reviewForm.reset({ rating: 5, comment: '' });
    this.reviewError = '';
  }

  cancelReview(): void {
    this.reviewing = undefined;
  }

  saveReview(): void {
    this.reviewForm.markAllAsTouched();
    if (!this.reviewing || this.reviewForm.invalid) {
      return;
    }

    const { rating, comment } = this.reviewForm.getRawValue();
    this.saving = true;

    this.reservationService.createReview(this.reviewing.id, {
      rating,
      comment: comment.trim() || null
    }).subscribe({
      next: () => {
        this.saving = false;
        this.reviewing = undefined;
        this.notify.success('Ocjena je sačuvana.');
        this.loadReservations();
      },
      error: (err) => {
        this.saving = false;
        this.reviewError = err.error?.message || 'Greška pri spremanju ocjene.';
      }
    });
  }

  downloadInvoice(reservation: ReservationListItem): void {
    this.reservationService.downloadInvoicePdf(reservation.id).subscribe({
      error: (err) => this.notify.errorFrom(err, 'PDF se ne može preuzeti.')
    });
  }

  statusLabel(status: ReservationStatus): string {
    return RESERVATION_STATUS_LABELS[status];
  }

  cancel(reservation: ReservationListItem): void {
    this.notify
      .confirm('Otkazivanje rezervacije', `Otkazati rezervaciju za ${reservation.carName}? Otkazivanje je besplatno, ali se otkazivanje blizu dana preuzimanja bilježi kao kasno.`, 'Otkaži rezervaciju', true)
      .subscribe((confirmed) => {
        if (!confirmed) {
          return;
        }
        this.reservationService.cancel(reservation.id).subscribe({
          next: () => {
            this.notify.success('Rezervacija je otkazana.');
            this.loadReservations();
          },
          error: (err) => this.notify.errorFrom(err, 'Rezervacija nije otkazana.')
        });
      });
  }
}
