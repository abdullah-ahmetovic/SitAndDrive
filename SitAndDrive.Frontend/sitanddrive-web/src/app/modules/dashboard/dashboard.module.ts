import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { DashboardPageComponent } from './dashboard-page/dashboard-page.component';

const routes: Routes = [{ path: '', component: DashboardPageComponent }];

/** Dashboard with the main numbers and charts for administrators. */
@NgModule({
  imports: [RouterModule.forChild(routes)],
})
export class DashboardModule {}
