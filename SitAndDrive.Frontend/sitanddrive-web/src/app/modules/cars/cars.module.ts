import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { CarDetailsComponent } from './car-details/car-details.component';
import { adminGuard } from '../../guards/auth.guard';
import { CarFormComponent } from './car-form/car-form.component';
import { CarListComponent } from './car-list/car-list.component';

const routes: Routes = [
  { path: '', component: CarListComponent },
  { path: 'new', component: CarFormComponent, canActivate: [adminGuard] },
  { path: 'edit/:id', component: CarFormComponent, canActivate: [adminGuard] },
  { path: ':id', component: CarDetailsComponent },
];

/** Car management pages. */
@NgModule({
  imports: [RouterModule.forChild(routes)],
})
export class CarsModule {}
