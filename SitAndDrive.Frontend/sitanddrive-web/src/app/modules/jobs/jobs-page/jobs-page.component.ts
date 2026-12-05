import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { finalize } from 'rxjs/operators';
import { JOB_RUN_STATUS_LABELS, JOB_TRIGGER_LABELS, JobRun, JobRunStatus } from '../../../models/job.model';
import { JobService } from '../../../services/job.service';
import { NotificationService } from '../../../services/notification.service';

/**
 * Status of the background job that rejects expired reservations:
 * when it runs next, every past run with its result, and a button to run it now.
 */
@Component({
  selector: 'app-jobs-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatIconModule,
    MatPaginatorModule,
    MatProgressSpinnerModule,
    MatSelectModule,
    MatTableModule,
  ],
  templateUrl: './jobs-page.component.html',
  styleUrl: './jobs-page.component.scss',
})
export class JobsPageComponent implements OnInit {
  displayedColumns = ['startedAtUtc', 'finishedAtUtc', 'trigger', 'status', 'processedCount', 'error'];
  statusLabels = JOB_RUN_STATUS_LABELS;
  triggerLabels = JOB_TRIGGER_LABELS;
  statuses = [JobRunStatus.Succeeded, JobRunStatus.Failed, JobRunStatus.Running];
  JobRunStatus = JobRunStatus;

  jobName = '';
  nextRunUtc: string | null = null;
  runs: JobRun[] = [];
  totalItems = 0;
  page = 1;
  pageSize = 10;
  statusFilter: JobRunStatus | null = null;
  loading = false;
  running = false;
  errorMessage = '';

  constructor(private jobService: JobService, private notify: NotificationService) {}

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading = true;
    this.errorMessage = '';
    this.jobService
      .getOverview(this.page, this.pageSize, this.statusFilter)
      .pipe(finalize(() => (this.loading = false)))
      .subscribe({
        next: (overview) => {
          this.jobName = overview.jobName;
          this.nextRunUtc = overview.nextRunUtc;
          this.runs = overview.runs.items;
          this.totalItems = overview.runs.totalItems;
        },
        error: (err) => (this.errorMessage = err.error?.message || 'Stanje pozadinskih procesa se ne može učitati.'),
      });
  }

  applyFilter(): void {
    this.page = 1;
    this.load();
  }

  onPageChange(event: PageEvent): void {
    this.page = event.pageIndex + 1;
    this.pageSize = event.pageSize;
    this.load();
  }

  runNow(): void {
    this.notify
      .confirm('Pokretanje procesa', 'Odmah odbiti sve rezervacije na čekanju kojima je prošao datum preuzimanja?', 'Pokreni')
      .subscribe((confirmed) => {
        if (!confirmed) {
          return;
        }
        this.running = true;
        this.jobService
          .runExpiredReservations()
          .pipe(finalize(() => (this.running = false)))
          .subscribe({
            next: (run) => {
              if (run.status === JobRunStatus.Succeeded) {
                this.notify.success(`Proces je završen. Odbijenih rezervacija: ${run.processedCount}.`);
              } else {
                this.notify.error(`Proces nije uspio: ${run.error}`);
              }
              this.page = 1;
              this.load();
            },
            error: (err) => this.notify.errorFrom(err, 'Proces nije pokrenut.'),
          });
      });
  }
}
