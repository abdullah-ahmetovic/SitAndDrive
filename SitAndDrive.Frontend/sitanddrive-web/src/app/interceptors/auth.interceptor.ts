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
        // Only a failed refresh ends the session. The catch is before switchMap, so an error of the
        // repeated request (e.g. 403, 404 or 409) goes to the page as usual and does not log the user out.
        catchError((refreshError: unknown) => {
          auth.clearSession();
          return throwError(() => refreshError);
        }),
        switchMap((tokens) => next(withToken(req, tokens.accessToken)))
      );
    })
  );
};
