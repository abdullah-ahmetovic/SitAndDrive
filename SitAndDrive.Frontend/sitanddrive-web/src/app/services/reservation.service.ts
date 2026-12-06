import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { environment } from '../../environments/environment';
import { PageResult } from '../models/car.model';
import {
  CloseReservationRequest,
  CreateReservationRequest,
  CreateReviewRequest,
  Invoice,
  PayInvoiceRequest,
  RefundPaymentRequest,
  ReservationFilter,
  ReservationListItem,
  ReservationStatus
} from '../models/reservation.model';

@Injectable({ providedIn: 'root' })
export class ReservationService {
  private readonly baseUrl = `${environment.apiUrl}/api/sitdrive/reservations`;

  constructor(private http: HttpClient) {}

  getReservations(page: number, pageSize: number, filter: ReservationFilter): Observable<PageResult<ReservationListItem>> {
    let params = new HttpParams().set('page', page).set('pageSize', pageSize);

    // Pending is 0, so a plain truthy check would drop it.
    if (filter.status != null) params = params.set('status', filter.status);
    if (filter.search) params = params.set('search', filter.search);
    if (filter.pickupFrom) params = params.set('pickupFrom', filter.pickupFrom);
    if (filter.pickupTo) params = params.set('pickupTo', filter.pickupTo);
    if (filter.sortBy) params = params.set('sortBy', filter.sortBy).set('sortDescending', !!filter.sortDescending);

    return this.http.get<PageResult<ReservationListItem>>(this.baseUrl, { params });
  }

  getMyReservations(page: number, pageSize: number, status: ReservationStatus | null = null): Observable<PageResult<ReservationListItem>> {
    let params = new HttpParams().set('page', page).set('pageSize', pageSize);
    // Pending is 0, so a plain truthy check would drop it.
    if (status != null) params = params.set('status', status);
    return this.http.get<PageResult<ReservationListItem>>(`${this.baseUrl}/mine`, { params });
  }

  createReservation(request: CreateReservationRequest): Observable<number> {
    return this.http.post<number>(this.baseUrl, request);
  }

  cancel(id: number): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${id}/cancel`, null);
  }

  createReview(id: number, request: CreateReviewRequest): Observable<number> {
    return this.http.post<number>(`${this.baseUrl}/${id}/review`, request);
  }

  approve(id: number): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${id}/approve`, null);
  }

  close(id: number, request: CloseReservationRequest): Observable<number> {
    return this.http.post<number>(`${this.baseUrl}/${id}/close`, request);
  }

  getInvoice(id: number): Observable<Invoice> {
    return this.http.get<Invoice>(`${this.baseUrl}/${id}/invoice`);
  }

  /** Chooses the payment currency of an unpaid invoice (owner or admin). */
  changeInvoiceCurrency(id: number, currencyCode: string): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/${id}/invoice/currency`, { currencyCode });
  }

  /** The admin records the payment of the whole invoice at the counter. */
  payInvoice(id: number, request: PayInvoiceRequest): Observable<number> {
    return this.http.post<number>(`${this.baseUrl}/${id}/invoice/payments`, request);
  }

  /** The admin returns all or part of the payment, in the payment currency. */
  refundPayment(id: number, request: RefundPaymentRequest): Observable<number> {
    return this.http.post<number>(`${this.baseUrl}/${id}/invoice/refunds`, request);
  }

  /** The PDF needs the login token, so it is fetched here instead of through a plain link. */
  downloadInvoicePdf(id: number): Observable<void> {
    return this.http.get(`${this.baseUrl}/${id}/invoice/pdf`, { responseType: 'blob' }).pipe(
      map((pdf) => {
        const url = URL.createObjectURL(pdf);
        const link = document.createElement('a');
        link.href = url;
        link.download = `racun-${id}.pdf`;
        link.click();
        URL.revokeObjectURL(url);
      })
    );
  }

  /** The customer did not come for the approved car: closed without an invoice. */
  markNoShow(id: number): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${id}/no-show`, null);
  }

  reject(id: number): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${id}/reject`, null);
  }
}
