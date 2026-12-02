import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { finalize } from 'rxjs/operators';
import { Dashboard } from '../../../models/dashboard.model';
import { RESERVATION_STATUS_LABELS, ReservationStatus } from '../../../models/reservation.model';
import { DashboardService } from '../../../services/dashboard.service';

const MONTHS = ['jan', 'feb', 'mar', 'apr', 'maj', 'jun', 'jul', 'avg', 'sep', 'okt', 'nov', 'dec'];

/** One bar of a chart: the label, the value and its size in percent of the largest value. */
interface ChartBar {
  label: string;
  value: number;
  percent: number;
}

/**
 * Admin dashboard: reservations waiting for a decision, rentals out today, fleet use, revenue in KM
 * and ratings, plus charts for revenue by month, reservations by status and the most rented cars.
 */
@Component({
  selector: 'app-dashboard-page',
  standalone: true,
  imports: [CommonModule, RouterModule, MatCardModule, MatIconModule, MatProgressSpinnerModule],
  templateUrl: './dashboard-page.component.html',
  styleUrl: './dashboard-page.component.scss',
})
export class DashboardPageComponent implements OnInit {
  dashboard?: Dashboard;
  revenueBars: ChartBar[] = [];
  statusBars: (ChartBar & { status: ReservationStatus })[] = [];
  loading = true;
  errorMessage = '';

  constructor(private dashboardService: DashboardService) {}

  ngOnInit(): void {
    this.dashboardService
      .get()
      .pipe(finalize(() => (this.loading = false)))
      .subscribe({
        next: (dashboard) => {
          this.dashboard = dashboard;
          this.revenueBars = this.toBars(
            dashboard.revenueByMonth.map((m) => ({ label: `${MONTHS[m.month - 1]} ${m.year}`, value: m.amount }))
          );
          this.statusBars = this.toBars(
            dashboard.reservationsByStatus.map((s) => ({ label: RESERVATION_STATUS_LABELS[s.status], value: s.count }))
          ).map((bar, i) => ({ ...bar, status: dashboard.reservationsByStatus[i].status }));
        },
        error: (err) => (this.errorMessage = err.error?.message || 'Dashboard se ne može učitati.'),
      });
  }

  statusClass(status: ReservationStatus): string {
    return `row-bar status-${status}`;
  }

  /** Bars are scaled to the largest value; a month with more refunds than payments shows as 0. */
  private toBars(items: { label: string; value: number }[]): ChartBar[] {
    const max = Math.max(...items.map((i) => i.value), 0);
    return items.map((i) => ({
      label: i.label,
      value: i.value,
      percent: max > 0 ? Math.max(0, (i.value / max) * 100) : 0,
    }));
  }
}
