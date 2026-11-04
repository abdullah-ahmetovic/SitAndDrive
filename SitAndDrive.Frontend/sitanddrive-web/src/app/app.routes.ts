import { Routes } from '@angular/router';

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
  { path: '**', redirectTo: '' },
];
