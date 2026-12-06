import { LOCALE_ID, NgModule, provideZoneChangeDetection } from '@angular/core';
import { registerLocaleData } from '@angular/common';
import localeBs from '@angular/common/locales/bs';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { BrowserModule } from '@angular/platform-browser';
import { provideAnimationsAsync } from '@angular/platform-browser/animations/async';
import { RouterModule } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatPaginatorIntl } from '@angular/material/paginator';
import { MatToolbarModule } from '@angular/material/toolbar';
import { App } from './app';
import { routes } from './app.routes';
import { BsPaginatorIntl } from './i18n/bs-paginator-intl';
import { authInterceptor } from './interceptors/auth.interceptor';
import { SharedModule } from './shared/shared.module';

// Bosnian format for numbers and dates in every pipe: 1.234,56 and 24.11.2026.
registerLocaleData(localeBs);

/**
 * The root module: the app shell (toolbar and menu), the routes and the services for the whole app.
 * Every page is in its own feature module, loaded only when its route is opened (loadChildren).
 */
@NgModule({
  declarations: [App],
  imports: [
    BrowserModule,
    RouterModule.forRoot(routes),
    MatButtonModule,
    MatIconModule,
    MatToolbarModule,
    // The confirmation and session dialogs are opened by services of the whole app.
    SharedModule,
  ],
  providers: [
    provideZoneChangeDetection({ eventCoalescing: true }),
    provideHttpClient(withInterceptors([authInterceptor])),
    provideAnimationsAsync(),
    { provide: LOCALE_ID, useValue: 'bs' },
    { provide: MatPaginatorIntl, useClass: BsPaginatorIntl },
  ],
  bootstrap: [App],
})
export class AppModule {}
