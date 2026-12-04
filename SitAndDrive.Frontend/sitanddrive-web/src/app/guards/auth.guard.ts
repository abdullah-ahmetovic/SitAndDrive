import { CanActivateFn, Router } from '@angular/router';
import { inject } from '@angular/core';
import { AuthService } from '../services/auth.service';

export const authGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  const router = inject(Router);

  if (auth.isLoggedIn()) {
    return true;
  }

  router.navigate(['/auth/login']);
  return false;
};

/** Login and registration are for visitors; a signed-in user goes to his own start page. */
export const guestGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  const router = inject(Router);

  if (!auth.isLoggedIn()) {
    return true;
  }

  router.navigate([auth.isAdmin() ? '/dashboard' : '/cars']);
  return false;
};

/** Customer screens ("Moje rezervacije"); the API allows them only to customers. */
export const customerGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  const router = inject(Router);

  if (auth.isLoggedIn() && !auth.isAdmin()) {
    return true;
  }

  router.navigate([auth.isLoggedIn() ? '/dashboard' : '/auth/login']);
  return false;
};

export const adminGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  const router = inject(Router);

  if (auth.isAdmin()) {
    return true;
  }

  router.navigate([auth.isLoggedIn() ? '/cars' : '/auth/login']);
  return false;
};
