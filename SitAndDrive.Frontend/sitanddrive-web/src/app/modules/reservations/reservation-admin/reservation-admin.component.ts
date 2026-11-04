import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Observable } from 'rxjs';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { ReservationService } from '../../../services/reservation.service';
import {
  RESERVATION_STATUS_LABELS,
  ReservationFilter,
  ReservationListItem,
  ReservationStatus
} from '../../../models/reservation.model';

@Component({
  selector: 'app-reservation-admin',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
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

  constructor(private reservationService: ReservationService) {}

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

  applyFilter(): void {
    this.page = 1;
    this.loadReservations();
  }

  resetFilter(): void {
    this.filter = { status: ReservationStatus.Pending };
    this.applyFilter();
  }

  isPending(reservation: ReservationListItem): boolean {
    return reservation.status === ReservationStatus.Pending;
  }

  statusLabel(status: ReservationStatus): string {
    return RESERVATION_STATUS_LABELS[status];
  }

  approve(reservation: ReservationListItem): void {
    if (confirm(`Odobriti rezervaciju #${reservation.id} za ${reservation.customerName}?`)) {
      this.decide(this.reservationService.approve(reservation.id));
    }
  }

  reject(reservation: ReservationListItem): void {
    if (confirm(`Odbiti rezervaciju #${reservation.id} za ${reservation.customerName}?`)) {
      this.decide(this.reservationService.reject(reservation.id));
    }
  }

  private decide(request: Observable<void>): void {
    request.subscribe({
      next: () => this.loadReservations(),
      error: (err) => alert('Greska: ' + (err.error?.message || err.message))
    });
  }
}
