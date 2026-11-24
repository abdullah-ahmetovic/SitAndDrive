import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { ExchangeRatesPageComponent } from './exchange-rates-page/exchange-rates-page.component';

const routes: Routes = [{ path: '', component: ExchangeRatesPageComponent }];

/** Exchange rate list for administrators. */
@NgModule({
  imports: [RouterModule.forChild(routes)],
})
export class ExchangeRatesModule {}
