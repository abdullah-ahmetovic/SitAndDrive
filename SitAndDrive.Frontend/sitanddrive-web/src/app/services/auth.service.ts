import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Router } from '@angular/router';
import { Observable, finalize, shareReplay, tap } from 'rxjs';
import { environment } from '../../environments/environment';

export interface LoginRequest {
  email: string;
  password: string;
}

export interface LoginResponse {
  accessToken: string;
  refreshToken: string;
  accessTokenExpiresAtUtc: string;
  refreshTokenExpiresAtUtc: string;
  email: string;
  fullName: string;
  role: string;
}

export interface RefreshResponse {
  accessToken: string;
  refreshToken: string;
  accessTokenExpiresAtUtc: string;
  refreshTokenExpiresAtUtc: string;
}

export interface RegisterRequest {
  firstName: string;
  lastName: string;
  email: string;
  password: string;
  phoneNumber: string;
  dateOfBirth: string;
  driverLicenseNumber: string;
}

const TOKEN_KEY = 'sitdrive.token';
const REFRESH_TOKEN_KEY = 'sitdrive.refreshToken';
const FULL_NAME_KEY = 'sitdrive.fullName';
const ROLE_KEY = 'sitdrive.role';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly baseUrl = `${environment.apiUrl}/api/auth`;

  // Shared so that parallel requests with an expired token trigger only one refresh.
  private refreshInProgress$: Observable<RefreshResponse> | null = null;

  constructor(private http: HttpClient, private router: Router) {}

  login(request: LoginRequest): Observable<LoginResponse> {
    return this.http.post<LoginResponse>(`${this.baseUrl}/login`, request).pipe(
      tap((res) => {
        this.storeTokens(res);
        localStorage.setItem(FULL_NAME_KEY, res.fullName);
        localStorage.setItem(ROLE_KEY, res.role);
      })
    );
  }

  refresh(): Observable<RefreshResponse> {
    if (!this.refreshInProgress$) {
      this.refreshInProgress$ = this.http
        .post<RefreshResponse>(`${this.baseUrl}/refresh`, { refreshToken: this.getRefreshToken() })
        .pipe(
          tap((res) => this.storeTokens(res)),
          finalize(() => (this.refreshInProgress$ = null)),
          shareReplay(1)
        );
    }

    return this.refreshInProgress$;
  }

  logout(): void {
    const refreshToken = this.getRefreshToken();

    if (refreshToken) {
      // The session ends on this device even if the server cannot be reached.
      this.http.post(`${this.baseUrl}/logout`, { refreshToken }).subscribe({ error: () => undefined });
    }

    this.clearSession();
  }

  clearSession(): void {
    [TOKEN_KEY, REFRESH_TOKEN_KEY, FULL_NAME_KEY, ROLE_KEY].forEach((key) => localStorage.removeItem(key));
    this.router.navigate(['/auth/login']);
  }

  getToken(): string | null {
    return localStorage.getItem(TOKEN_KEY);
  }

  getRefreshToken(): string | null {
    return localStorage.getItem(REFRESH_TOKEN_KEY);
  }

  getUsername(): string | null {
    return localStorage.getItem(FULL_NAME_KEY);
  }

  isAdmin(): boolean {
    return localStorage.getItem(ROLE_KEY) === 'Admin';
  }

  isLoggedIn(): boolean {
    return !!this.getToken();
  }

  register(request: RegisterRequest): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/register`, request);
  }

  isEmailAvailable(email: string): Observable<boolean> {
    const params = new HttpParams().set('email', email);
    return this.http.get<boolean>(`${this.baseUrl}/email-available`, { params });
  }

  private storeTokens(tokens: RefreshResponse): void {
    localStorage.setItem(TOKEN_KEY, tokens.accessToken);
    localStorage.setItem(REFRESH_TOKEN_KEY, tokens.refreshToken);
  }
}
