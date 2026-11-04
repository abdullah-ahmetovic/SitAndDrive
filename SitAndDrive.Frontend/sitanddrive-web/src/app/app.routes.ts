import { Routes } from '@angular/router';
import { authGuard } from './guards/auth.guard';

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
    canActivate: [authGuard],
    loadChildren: () => import('./modules/cars/cars.module').then((m) => m.CarsModule),
  },
  { path: '**', redirectTo: '' },
];
