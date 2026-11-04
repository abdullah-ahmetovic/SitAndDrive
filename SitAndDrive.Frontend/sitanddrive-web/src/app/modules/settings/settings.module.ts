import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { SettingsPageComponent } from './settings-page/settings-page.component';

const routes: Routes = [{ path: '', component: SettingsPageComponent }];

/** Application settings for administrators. */
@NgModule({
  imports: [RouterModule.forChild(routes)],
})
export class SettingsModule {}
