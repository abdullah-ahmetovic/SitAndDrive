import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { AuthService } from '../services/auth.service';
import { authInterceptor } from './auth.interceptor';

describe('authInterceptor', () => {
  let http: HttpClient;
  let backend: HttpTestingController;
  let auth: { getToken: () => string; getRefreshToken: () => string; refresh: ReturnType<typeof vi.fn>; clearSession: ReturnType<typeof vi.fn> };

  beforeEach(() => {
    auth = {
      getToken: () => 'old',
      getRefreshToken: () => 'refresh',
      refresh: vi.fn(() => of({ accessToken: 'new' })),
      clearSession: vi.fn()
    };

    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: auth }
      ]
    });
    http = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
  });

  it('repeats the request with the new token after a 401', () => {
    let body: unknown;
    http.get('/api/test').subscribe((result) => (body = result));

    backend.expectOne('/api/test').flush(null, { status: 401, statusText: 'Unauthorized' });
    const repeated = backend.expectOne('/api/test');
    expect(repeated.request.headers.get('Authorization')).toBe('Bearer new');
    repeated.flush({ ok: true });

    expect(body).toEqual({ ok: true });
    expect(auth.clearSession).not.toHaveBeenCalled();
  });

  it('an error of the repeated request does not log the user out', () => {
    let status = 0;
    http.get('/api/test').subscribe({ error: (err) => (status = err.status) });

    backend.expectOne('/api/test').flush(null, { status: 401, statusText: 'Unauthorized' });
    backend.expectOne('/api/test').flush(null, { status: 403, statusText: 'Forbidden' });

    expect(status).toBe(403);
    expect(auth.clearSession).not.toHaveBeenCalled();
  });

  it('a failed refresh ends the session', () => {
    auth.refresh.mockReturnValue(throwError(() => new Error('refresh failed')));
    let failed = false;
    http.get('/api/test').subscribe({ error: () => (failed = true) });

    backend.expectOne('/api/test').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(failed).toBe(true);
    expect(auth.clearSession).toHaveBeenCalledOnce();
  });
});
