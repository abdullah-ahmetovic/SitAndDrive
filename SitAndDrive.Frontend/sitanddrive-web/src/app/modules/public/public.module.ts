import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { LandingPageComponent } from './landing-page/landing-page.component';

const routes: Routes = [{ path: '', component: LandingPageComponent }];

/** Public pages that are available without signing in. */
@NgModule({
  imports: [RouterModule.forChild(routes)],
})
export class PublicModule {}
