import { Injectable } from '@angular/core';
import { HttpClient, HttpEvent, HttpParams } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { environment } from '../../environments/environment';
import {
  CarAvailability,
  CarListItem,
  CarDetails,
  CreateCarRequest,
  UpdateCarRequest,
  PageResult,
  CarFilter,
  ImportCarsResult
} from '../models/car.model';

@Injectable({ providedIn: 'root' })
export class CarService {
  private readonly baseUrl = `${environment.apiUrl}/api/sitdrive/cars`;

  constructor(private http: HttpClient) {}

  getCars(page = 1, pageSize = 10, filter?: CarFilter): Observable<PageResult<CarListItem>> {
    let params = new HttpParams()
      .set('page', page)
      .set('pageSize', pageSize)
      .set('includeTotal', 'true');

    if (filter) {
      if (filter.branchId) params = params.set('branchId', filter.branchId);
      if (filter.manufacturerId) params = params.set('manufacturerId', filter.manufacturerId);
      if (filter.carModelId) params = params.set('carModelId', filter.carModelId);
      if (filter.yearFrom) params = params.set('yearFrom', filter.yearFrom);
      if (filter.yearTo) params = params.set('yearTo', filter.yearTo);
      if (filter.priceFrom) params = params.set('priceFrom', filter.priceFrom);
      if (filter.priceTo) params = params.set('priceTo', filter.priceTo);
      // Active is 0, so a plain truthy check would drop it.
      if (filter.status != null) params = params.set('status', filter.status);
      if (filter.availableFrom && filter.availableTo) {
        params = params
          .set('availableFrom', filter.availableFrom)
          .set('availableTo', filter.availableTo);
      }
      if (filter.sortBy) {
        params = params.set('sortBy', filter.sortBy).set('sortDescending', !!filter.sortDescending);
      }
    }

    return this.http.get<PageResult<CarListItem>>(this.baseUrl, { params });
  }

  getCarById(id: number): Observable<CarDetails> {
    return this.http.get<CarDetails>(`${this.baseUrl}/${id}`);
  }

  checkAvailability(id: number, from: string, to: string): Observable<CarAvailability> {
    const params = new HttpParams().set('from', from).set('to', to);
    return this.http.get<CarAvailability>(`${this.baseUrl}/${id}/availability`, { params });
  }

  createCar(request: CreateCarRequest): Observable<number> {
    return this.http.post<number>(this.baseUrl, request);
  }

  updateCar(id: number, request: UpdateCarRequest): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/${id}`, request);
  }

  deleteCar(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }

  /** Downloads all cars as a CSV file; the request needs the admin token, so it is not a plain link. */
  exportCars(): Observable<void> {
    return this.http.get(`${this.baseUrl}/export`, { responseType: 'blob' }).pipe(
      map((csv) => {
        const url = URL.createObjectURL(csv);
        const link = document.createElement('a');
        link.href = url;
        link.download = 'automobili.csv';
        link.click();
        URL.revokeObjectURL(url);
      })
    );
  }

  importCars(file: File): Observable<ImportCarsResult> {
    const body = new FormData();
    body.append('file', file);
    return this.http.post<ImportCarsResult>(`${this.baseUrl}/import`, body);
  }

  /** Address of a photo file, usable directly in <img src>. */
  imageUrl(carId: number, imageId: number): string {
    return `${this.baseUrl}/${carId}/images/${imageId}`;
  }

  /** Uploads one photo and reports the upload progress as HTTP events. */
  uploadImage(carId: number, file: File): Observable<HttpEvent<number>> {
    const body = new FormData();
    body.append('file', file);
    return this.http.post<number>(`${this.baseUrl}/${carId}/images`, body, {
      reportProgress: true,
      observe: 'events'
    });
  }

  setMainImage(carId: number, imageId: number): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/${carId}/images/${imageId}/main`, {});
  }

  deleteImage(carId: number, imageId: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${carId}/images/${imageId}`);
  }
}
