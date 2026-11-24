import { Routes } from '@angular/router';
import { adminGuard, authGuard } from './guards/auth.guard';

export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    loadChildren: () => import('./modules/public/public.module').then((m) => m.PublicModule),
  },
  {
    path: 'auth',
    loadChildren: () => import('./modules/auth/auth.module').then((m) => m.AuthModule),
  },
  {
    path: 'cars',
    loadChildren: () => import('./modules/cars/cars.module').then((m) => m.CarsModule),
  },
  {
    path: 'settings',
    canActivate: [adminGuard],
    loadChildren: () => import('./modules/settings/settings.module').then((m) => m.SettingsModule),
  },
  {
    path: 'reservations',
    canActivate: [adminGuard],
    loadChildren: () => import('./modules/reservations/reservations.module').then((m) => m.ReservationsModule),
  },
  {
    path: 'dashboard',
    canActivate: [adminGuard],
    loadChildren: () => import('./modules/dashboard/dashboard.module').then((m) => m.DashboardModule),
  },
  {
    path: 'exchange-rates',
    canActivate: [adminGuard],
    loadChildren: () => import('./modules/exchange-rates/exchange-rates.module').then((m) => m.ExchangeRatesModule),
  },
  {
    path: 'my-reservations',
    canActivate: [authGuard],
    loadChildren: () => import('./modules/my-reservations/my-reservations.module').then((m) => m.MyReservationsModule),
  },
  { path: '**', redirectTo: '' },
];
