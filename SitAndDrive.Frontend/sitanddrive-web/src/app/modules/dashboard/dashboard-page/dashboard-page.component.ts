import { Component, ElementRef, OnDestroy, OnInit, ViewChild } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { Chart, ChartConfiguration, registerables } from 'chart.js';
import { finalize } from 'rxjs/operators';
import { Dashboard, RecentTransaction } from '../../../models/dashboard.model';
import { RESERVATION_STATUS_LABELS, TransactionType } from '../../../models/reservation.model';
import { DashboardService } from '../../../services/dashboard.service';
import { RevenueReportComponent } from '../revenue-report/revenue-report.component';
import { MoneyPipe } from '../../../pipes/money.pipe';

// Chart.js is split into parts; registering all of them once is enough for bar and doughnut charts.
Chart.register(...registerables);

const MONTHS = ['jan', 'feb', 'mar', 'apr', 'maj', 'jun', 'jul', 'avg', 'sep', 'okt', 'nov', 'dec'];

/** Same colors as the status chips on the reservation pages. */
const STATUS_COLORS = ['#f9a825', '#2e7d32', '#c62828', '#757575', '#3f51b5', '#8d6e63'];

/** Grey text and grid lines that can be read in both light and dark mode. */
const AXIS_COLOR = '#8a8f98';
const GRID_COLOR = 'rgba(128, 128, 128, 0.2)';

const KM = new Intl.NumberFormat('bs-BA', { minimumFractionDigits: 2, maximumFractionDigits: 2 });

/**
 * Admin dashboard: reservations waiting for a decision, rentals out today, fleet use, revenue in KM
 * and ratings, plus Chart.js charts for revenue by month, reservations by status and the most rented cars.
 */
@Component({
  selector: 'app-dashboard-page',
  standalone: true,
  imports: [MoneyPipe, CommonModule, RouterModule, MatCardModule, MatIconModule, MatProgressSpinnerModule, RevenueReportComponent],
  templateUrl: './dashboard-page.component.html',
  styleUrl: './dashboard-page.component.scss',
})
export class DashboardPageComponent implements OnInit, OnDestroy {
  dashboard?: Dashboard;
  loading = true;
  /** Blue shades of the Karent "Top 5 Car Rental" donut, darkest for the most rented car. */
  readonly donutColors = ['#0D3559', '#175D9C', '#2185DE', '#63A9E8', '#A6CEF2'];
  totalTopRentals = 0;
  errorMessage = '';

  /** The drawn charts by name, so a chart is destroyed before it is drawn again and when the page closes. */
  private charts = new Map<string, Chart>();

  // The canvases are inside @if (dashboard), so they exist only after the data arrives.
  // Angular calls these setters when a canvas appears, and the chart is drawn then.
  @ViewChild('revenueCanvas') set revenueCanvas(ref: ElementRef<HTMLCanvasElement> | undefined) {
    if (ref && this.dashboard) this.draw('revenue', ref, this.revenueChart(this.dashboard));
  }

  @ViewChild('statusCanvas') set statusCanvas(ref: ElementRef<HTMLCanvasElement> | undefined) {
    if (ref && this.dashboard) this.draw('status', ref, this.statusChart(this.dashboard));
  }

  @ViewChild('topCarsCanvas') set topCarsCanvas(ref: ElementRef<HTMLCanvasElement> | undefined) {
    if (ref && this.dashboard) this.draw('topCars', ref, this.topCarsChart(this.dashboard));
  }

  constructor(private dashboardService: DashboardService) {}

  ngOnInit(): void {
    this.dashboardService
      .get()
      .pipe(finalize(() => (this.loading = false)))
      .subscribe({
        next: (dashboard) => {
          this.dashboard = dashboard;
          this.totalTopRentals = dashboard.topCars.reduce((sum, car) => sum + car.rentals, 0);
        },
        error: (err) => (this.errorMessage = err.error?.message || 'Kontrolna tabla se ne može učitati.'),
      });
  }

  ngOnDestroy(): void {
    this.charts.forEach((chart) => chart.destroy());
  }

  private draw(name: string, canvas: ElementRef<HTMLCanvasElement>, config: ChartConfiguration<'bar' | 'doughnut'>): void {
    this.charts.get(name)?.destroy();
    this.charts.set(name, new Chart(canvas.nativeElement, config));
  }

  /** Columns: payments minus refunds in KM for each of the last six months. */
  private revenueChart(dashboard: Dashboard): ChartConfiguration<'bar'> {
    return {
      type: 'bar',
      data: {
        labels: dashboard.revenueByMonth.map((m) => `${MONTHS[m.month - 1]} ${m.year}`),
        datasets: [{ label: 'Prihod', data: dashboard.revenueByMonth.map((m) => m.amount), backgroundColor: '#3f51b5', borderRadius: 4 }],
      },
      options: {
        maintainAspectRatio: false,
        plugins: {
          legend: { display: false },
          tooltip: { callbacks: { label: (item) => `${KM.format(item.parsed.y ?? 0)} KM` } },
        },
        scales: {
          x: { ticks: { color: AXIS_COLOR }, grid: { display: false } },
          y: { beginAtZero: true, ticks: { color: AXIS_COLOR }, grid: { color: GRID_COLOR } },
        },
      },
    };
  }

  /** Horizontal bars: how many reservations are in each status, every status listed. */
  private statusChart(dashboard: Dashboard): ChartConfiguration<'bar'> {
    return {
      type: 'bar',
      data: {
        labels: dashboard.reservationsByStatus.map((s) => RESERVATION_STATUS_LABELS[s.status]),
        datasets: [
          {
            label: 'Rezervacija',
            data: dashboard.reservationsByStatus.map((s) => s.count),
            backgroundColor: dashboard.reservationsByStatus.map((s) => STATUS_COLORS[s.status]),
            borderRadius: 4,
          },
        ],
      },
      options: {
        indexAxis: 'y',
        maintainAspectRatio: false,
        plugins: { legend: { display: false } },
        scales: {
          x: { beginAtZero: true, ticks: { color: AXIS_COLOR, precision: 0 }, grid: { color: GRID_COLOR } },
          y: { ticks: { color: AXIS_COLOR }, grid: { display: false } },
        },
      },
    };
  }

  /** Doughnut: the share of each of the most rented cars; the legend next to it is plain HTML. */
  private topCarsChart(dashboard: Dashboard): ChartConfiguration<'doughnut'> {
    return {
      type: 'doughnut',
      data: {
        labels: dashboard.topCars.map((c) => c.carName),
        datasets: [{ data: dashboard.topCars.map((c) => c.rentals), backgroundColor: this.donutColors, borderWidth: 0 }],
      },
      options: {
        cutout: '65%',
        maintainAspectRatio: false,
        plugins: {
          legend: { display: false },
          tooltip: { callbacks: { label: (item) => ` ${item.parsed} ${this.rentalsWord(Number(item.parsed))}` } },
        },
      },
    };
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
}
