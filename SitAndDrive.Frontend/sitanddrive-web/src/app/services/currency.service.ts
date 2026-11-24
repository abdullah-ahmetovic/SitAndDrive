import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import {
  CreateExchangeRate,
  Currency,
  ExchangeRatePage,
  RefreshExchangeRatesResult
} from '../models/currency.model';

/** Currencies and the exchange rate list (backend from the 2026/27 course starter). */
@Injectable({ providedIn: 'root' })
export class CurrencyService {
  private readonly baseUrl = `${environment.apiUrl}/Currencies`;

  constructor(private http: HttpClient) {}

  getCurrencies(): Observable<Currency[]> {
    return this.http.get<Currency[]>(this.baseUrl);
  }

  getRates(page: number, pageSize: number, currencyCode: string | null): Observable<ExchangeRatePage> {
    let params = new HttpParams().set('Paging.Page', page).set('Paging.PageSize', pageSize);
    if (currencyCode) {
      params = params.set('currencyCode', currencyCode);
    }
    return this.http.get<ExchangeRatePage>(`${this.baseUrl}/rates`, { params });
  }

  createRate(rate: CreateExchangeRate): Observable<{ id: number }> {
    return this.http.post<{ id: number }>(`${this.baseUrl}/rates`, rate);
  }

  deleteRate(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/rates/${id}`);
  }

  refreshRates(): Observable<RefreshExchangeRatesResult> {
    return this.http.post<RefreshExchangeRatesResult>(`${this.baseUrl}/rates/refresh`, {});
  }
}
