import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialogModule } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { ConfirmDialogComponent } from '../components/confirm-dialog/confirm-dialog.component';
import { InvoicePanelComponent } from '../components/invoice-panel/invoice-panel.component';
import { SessionTimeoutDialogComponent } from '../components/session-timeout-dialog/session-timeout-dialog.component';
import { MoneyPipe } from '../pipes/money.pipe';
import { ConfirmDirective } from '../directives/confirm.directive';

/**
 * Parts used on several pages: the confirmation and session dialogs, the invoice panel,
 * the money pipe and the confirm directive. Declared once here and exported to the feature modules.
 */
@NgModule({
  declarations: [
    ConfirmDialogComponent,
    InvoicePanelComponent,
    SessionTimeoutDialogComponent,
    MoneyPipe,
    ConfirmDirective,
  ],
  imports: [
    CommonModule,
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
  ],
  exports: [
    ConfirmDialogComponent,
    InvoicePanelComponent,
    SessionTimeoutDialogComponent,
    MoneyPipe,
    ConfirmDirective,
  ],
})
export class SharedModule {}
