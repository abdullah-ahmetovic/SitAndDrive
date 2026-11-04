import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { MyReservationsComponent } from './my-reservations/my-reservations.component';

const routes: Routes = [{ path: '', component: MyReservationsComponent }];

/** The logged-in customer's own reservations. */
@NgModule({
  imports: [RouterModule.forChild(routes)],
})
export class MyReservationsModule {}
