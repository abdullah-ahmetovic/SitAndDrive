import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { ReservationService } from '../../../services/reservation.service';
import {
  ReservationListItem,
  ReservationStatus,
  reservationStatusText
} from '../../../models/reservation.model';

@Component({
  selector: 'app-my-reservations',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatPaginatorModule,
    MatProgressSpinnerModule,
    MatSelectModule,
    MatTableModule,
  ],
  templateUrl: './my-reservations.component.html',
  styleUrl: './my-reservations.component.scss'
})
export class MyReservationsComponent implements OnInit {
  displayedColumns = ['car', 'pickup', 'return', 'days', 'status', 'actions'];
  reservations: ReservationListItem[] = [];
  totalItems = 0;
  page = 1;
  pageSize = 10;
  loading = false;
  errorMessage = '';

  readonly ratings = [5, 4, 3, 2, 1];
  reviewing?: ReservationListItem;
  rating = 5;
  comment = '';
  reviewError = '';
  saving = false;

  constructor(private reservationService: ReservationService) {}

  ngOnInit(): void {
    this.loadReservations();
  }

  loadReservations(): void {
    this.loading = true;
    this.errorMessage = '';

    this.reservationService.getMyReservations(this.page, this.pageSize).subscribe({
      next: (result) => {
        this.reservations = result.items;
        this.totalItems = result.totalItems;
        this.loading = false;
      },
      error: (err) => {
        this.errorMessage = err.error?.message || 'Greska pri ucitavanju rezervacija.';
        this.loading = false;
      }
    });
  }

  onPageChange(event: PageEvent): void {
    this.page = event.pageIndex + 1;
    this.pageSize = event.pageSize;
    this.loadReservations();
  }

  canCancel(reservation: ReservationListItem): boolean {
    return reservation.status === ReservationStatus.Pending || reservation.status === ReservationStatus.Approved;
  }

  hasInvoice(reservation: ReservationListItem): boolean {
    return reservation.status === ReservationStatus.Completed;
  }

  canReview(reservation: ReservationListItem): boolean {
    return reservation.status === ReservationStatus.Completed && !reservation.isReviewed;
  }

  startReview(reservation: ReservationListItem): void {
    this.reviewing = reservation;
    this.rating = 5;
    this.comment = '';
    this.reviewError = '';
  }

  cancelReview(): void {
    this.reviewing = undefined;
  }

  saveReview(): void {
    if (!this.reviewing) {
      return;
    }

    this.saving = true;

    this.reservationService.createReview(this.reviewing.id, {
      rating: this.rating,
      comment: this.comment || null
    }).subscribe({
      next: () => {
        this.saving = false;
        this.reviewing = undefined;
        this.loadReservations();
      },
      error: (err) => {
        this.saving = false;
        this.reviewError = err.error?.message || 'Greska pri spremanju ocjene.';
      }
    });
  }

  downloadInvoice(reservation: ReservationListItem): void {
    this.reservationService.downloadInvoicePdf(reservation.id).subscribe({
      error: (err) => alert('Greska: ' + (err.error?.message || err.message))
    });
  }

  statusText(reservation: ReservationListItem): string {
    return reservationStatusText(reservation);
  }

  cancel(reservation: ReservationListItem): void {
    const advance = reservation.advanceRefundableIfCancelledNow
      ? 'Avans ce vam biti vracen.'
      : 'Rok za povrat je prosao, pa avans nece biti vracen.';

    if (confirm(`Otkazati rezervaciju za ${reservation.carName}?\n\n${advance}`)) {
      this.reservationService.cancel(reservation.id).subscribe({
        next: () => this.loadReservations(),
        error: (err) => alert('Greska: ' + (err.error?.message || err.message))
      });
    }
  }
}
