import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { JobRun, JobRunStatus, JobsOverview } from '../models/job.model';

/** Background jobs: their runs and starting a job by hand. */
@Injectable({ providedIn: 'root' })
export class JobService {
  private readonly baseUrl = `${environment.apiUrl}/api/sitdrive/jobs`;

  constructor(private http: HttpClient) {}

  getOverview(page: number, pageSize: number, status: JobRunStatus | null): Observable<JobsOverview> {
    let params = new HttpParams().set('Paging.Page', page).set('Paging.PageSize', pageSize);
    if (status !== null) {
      params = params.set('Status', status);
    }
    return this.http.get<JobsOverview>(this.baseUrl, { params });
  }

  runExpiredReservations(): Observable<JobRun> {
    return this.http.post<JobRun>(`${this.baseUrl}/expired-reservations/run`, {});
  }
}
