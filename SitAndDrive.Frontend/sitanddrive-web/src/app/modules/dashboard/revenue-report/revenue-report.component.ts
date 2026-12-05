import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { finalize } from 'rxjs/operators';
import { DashboardService } from '../../../services/dashboard.service';
import { NotificationService } from '../../../services/notification.service';

/** A day as yyyy-MM-dd in the browser's time zone, the format of a date input. */
function toInputDate(day: Date): string {
  const month = String(day.getMonth() + 1).padStart(2, '0');
  const date = String(day.getDate()).padStart(2, '0');
  return `${day.getFullYear()}-${month}-${date}`;
}

/**
 * Revenue report for a chosen period: every payment and refund and the totals in KM, downloaded as a PDF.
 * By default it covers the current month up to today.
 */
@Component({
  selector: 'app-revenue-report',
  standalone: true,
  imports: [FormsModule, MatButtonModule, MatCardModule, MatFormFieldModule, MatIconModule, MatInputModule],
  templateUrl: './revenue-report.component.html',
  styleUrl: './revenue-report.component.scss',
})
export class RevenueReportComponent {
  readonly today = toInputDate(new Date());
  from = toInputDate(new Date(new Date().getFullYear(), new Date().getMonth(), 1));
  to = this.today;
  downloading = false;

  constructor(private dashboardService: DashboardService, private notify: NotificationService) {}

  /** The same rule as on the server: both days are needed and "to" is not before "from". */
  get periodError(): string {
    if (!this.from || !this.to) return 'Unesite oba datuma.';
    if (this.to < this.from) return 'Datum do ne može biti prije datuma od.';
    return '';
  }

  download(): void {
    if (this.periodError) return;
    this.downloading = true;
    this.dashboardService
      .downloadRevenueReport(this.from, this.to)
      .pipe(finalize(() => (this.downloading = false)))
      .subscribe({
        error: () => this.notify.error('Izvještaj se ne može preuzeti. Provjerite period (najviše 366 dana).'),
      });
  }
}
