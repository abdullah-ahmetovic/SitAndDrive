import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { MatButtonModule } from '@angular/material/button';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatTableModule } from '@angular/material/table';
import { ReservationService } from '../../../services/reservation.service';
import {
  RESERVATION_STATUS_LABELS,
  ReservationListItem,
  ReservationStatus
} from '../../../models/reservation.model';

@Component({
  selector: 'app-my-reservations',
  standalone: true,
  imports: [CommonModule, MatButtonModule, MatPaginatorModule, MatProgressSpinnerModule, MatTableModule],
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

  /** The server decides about the deadline, so a late attempt shows its message. */
  canCancel(reservation: ReservationListItem): boolean {
    return reservation.status === ReservationStatus.Pending || reservation.status === ReservationStatus.Approved;
  }

  hasInvoice(reservation: ReservationListItem): boolean {
    return reservation.status === ReservationStatus.Completed;
  }

  downloadInvoice(reservation: ReservationListItem): void {
    this.reservationService.downloadInvoicePdf(reservation.id).subscribe({
      error: (err) => alert('Greska: ' + (err.error?.message || err.message))
    });
  }

  statusLabel(status: ReservationStatus): string {
    return RESERVATION_STATUS_LABELS[status];
  }

  cancel(reservation: ReservationListItem): void {
    if (confirm(`Otkazati rezervaciju za ${reservation.carName}?`)) {
      this.reservationService.cancel(reservation.id).subscribe({
        next: () => this.loadReservations(),
        error: (err) => alert('Greska: ' + (err.error?.message || err.message))
      });
    }
  }
}
