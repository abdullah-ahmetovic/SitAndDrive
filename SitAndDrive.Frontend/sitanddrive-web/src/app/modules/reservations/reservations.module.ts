import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { ReservationAdminComponent } from './reservation-admin/reservation-admin.component';

const routes: Routes = [{ path: '', component: ReservationAdminComponent }];

/** Reservation management for administrators. */
@NgModule({
  imports: [RouterModule.forChild(routes)],
})
export class ReservationsModule {}
