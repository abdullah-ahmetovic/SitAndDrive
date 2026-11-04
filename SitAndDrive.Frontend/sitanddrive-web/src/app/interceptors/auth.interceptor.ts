import { HttpErrorResponse, HttpInterceptorFn, HttpRequest } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, switchMap, throwError } from 'rxjs';
import { AuthService } from '../services/auth.service';

const withToken = (req: HttpRequest<unknown>, token: string): HttpRequest<unknown> =>
  req.clone({ setHeaders: { Authorization: `Bearer ${token}` } });

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);

  // Login, refresh and logout do not use the access token.
  if (req.url.includes('/api/auth/')) {
    return next(req);
  }

  const token = auth.getToken();

  return next(token ? withToken(req, token) : req).pipe(
    catchError((err: unknown) => {
      const expired = err instanceof HttpErrorResponse && err.status === 401;

      if (!expired || !auth.getRefreshToken()) {
        return throwError(() => err);
      }

      // The access token expired: get a new pair and repeat the request once.
      return auth.refresh().pipe(
        switchMap((tokens) => next(withToken(req, tokens.accessToken))),
        catchError((refreshError: unknown) => {
          auth.clearSession();
          return throwError(() => refreshError);
        })
      );
    })
  );
};
