import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { environment } from '../../environments/environment';
import { Dashboard } from '../models/dashboard.model';

@Injectable({ providedIn: 'root' })
export class DashboardService {
  private readonly baseUrl = `${environment.apiUrl}/api/sitdrive/dashboard`;

  constructor(private http: HttpClient) {}

  get(): Observable<Dashboard> {
    return this.http.get<Dashboard>(this.baseUrl);
  }

  /** Revenue report for two days (yyyy-MM-dd, both included) as a PDF; it needs the login token, so it is fetched here. */
  downloadRevenueReport(from: string, to: string): Observable<void> {
    const params = new HttpParams().set('from', from).set('to', to);
    return this.http.get(`${this.baseUrl}/revenue-report/pdf`, { params, responseType: 'blob' }).pipe(
      map((pdf) => {
        const url = URL.createObjectURL(pdf);
        const link = document.createElement('a');
        link.href = url;
        link.download = `prihod-${from}-${to}.pdf`;
        link.click();
        URL.revokeObjectURL(url);
      })
    );
  }
}
