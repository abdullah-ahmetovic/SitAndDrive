import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { finalize } from 'rxjs/operators';
import { Dashboard, RecentTransaction } from '../../../models/dashboard.model';
import { RESERVATION_STATUS_LABELS, ReservationStatus, TransactionType } from '../../../models/reservation.model';
import { DashboardService } from '../../../services/dashboard.service';
import { RevenueReportComponent } from '../revenue-report/revenue-report.component';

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
  imports: [CommonModule, RouterModule, MatCardModule, MatIconModule, MatProgressSpinnerModule, RevenueReportComponent],
  templateUrl: './dashboard-page.component.html',
  styleUrl: './dashboard-page.component.scss',
})
export class DashboardPageComponent implements OnInit {
  dashboard?: Dashboard;
  revenueBars: ChartBar[] = [];
  statusBars: (ChartBar & { status: ReservationStatus })[] = [];
  loading = true;
  /** Blue shades of the Karent "Top 5 Car Rental" donut, darkest for the most rented car. */
  readonly donutColors = ['#0D3559', '#175D9C', '#2185DE', '#63A9E8', '#A6CEF2'];
  donutBackground = '';
  totalTopRentals = 0;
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
          this.buildDonut(dashboard);
        },
        error: (err) => (this.errorMessage = err.error?.message || 'Kontrolna tabla se ne može učitati.'),
      });
  }

  /** A donut drawn with a CSS conic gradient: each car gets a slice the size of its share of the rentals. */
  private buildDonut(dashboard: Dashboard): void {
    this.totalTopRentals = dashboard.topCars.reduce((sum, car) => sum + car.rentals, 0);
    let start = 0;
    const slices = dashboard.topCars.map((car, i) => {
      const end = start + (this.totalTopRentals > 0 ? (car.rentals / this.totalTopRentals) * 100 : 0);
      const slice = `${this.donutColors[i]} ${start}% ${end}%`;
      start = end;
      return slice;
    });
    this.donutBackground = `conic-gradient(${slices.join(', ')})`;
  }

  /** Bosnian plural: 1 najam, 2-4 najma, 5 najmova (11-14 najmova). */
  rentalsWord(count: number): string {
    const lastTwo = count % 100;
    const last = count % 10;
    if (last === 1 && lastTwo !== 11) return 'najam';
    if (last >= 2 && last <= 4 && (lastTwo < 12 || lastTwo > 14)) return 'najma';
    return 'najmova';
  }

  isRefund(t: RecentTransaction): boolean {
    return t.type === TransactionType.Refund;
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
