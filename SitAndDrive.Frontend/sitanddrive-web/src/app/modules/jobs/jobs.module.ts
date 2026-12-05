import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { JobsPageComponent } from './jobs-page/jobs-page.component';

const routes: Routes = [{ path: '', component: JobsPageComponent }];

/** Background jobs and their runs, for administrators. */
@NgModule({
  imports: [RouterModule.forChild(routes)],
})
export class JobsModule {}
