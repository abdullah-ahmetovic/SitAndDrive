import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { CarDetailsComponent } from './car-details/car-details.component';
import { CarFormComponent } from './car-form/car-form.component';
import { CarListComponent } from './car-list/car-list.component';

const routes: Routes = [
  { path: '', component: CarListComponent },
  { path: 'new', component: CarFormComponent },
  { path: 'edit/:id', component: CarFormComponent },
  { path: ':id', component: CarDetailsComponent },
];

/** Car management pages. */
@NgModule({
  imports: [RouterModule.forChild(routes)],
})
export class CarsModule {}
