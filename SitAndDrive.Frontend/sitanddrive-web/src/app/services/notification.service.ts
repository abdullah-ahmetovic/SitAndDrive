import { Injectable } from '@angular/core';
import { MatDialog } from '@angular/material/dialog';
import { MatSnackBar } from '@angular/material/snack-bar';
import { Observable, map } from 'rxjs';
import { ConfirmDialogComponent, ConfirmDialogData } from '../components/confirm-dialog/confirm-dialog.component';

/**
 * Confirmation dialogs and short messages, the same on every screen:
 * a Material dialog before an action that cannot be undone, and a snackbar after an action.
 */
@Injectable({ providedIn: 'root' })
export class NotificationService {
  constructor(private dialog: MatDialog, private snackBar: MatSnackBar) {}

  /** Emits true only when the user clicks the confirm button. */
  confirm(title: string, message: string, confirmText = 'Potvrdi', danger = false): Observable<boolean> {
    const data: ConfirmDialogData = { title, message, confirmText, danger };
    return this.dialog
      .open(ConfirmDialogComponent, { data, width: '420px' })
      .afterClosed()
      .pipe(map((result) => result === true));
  }

  success(message: string): void {
    this.snackBar.open(message, 'Zatvori', { duration: 3000, panelClass: 'snack-success' });
  }

  error(message: string): void {
    this.snackBar.open(message, 'Zatvori', { duration: 6000, panelClass: 'snack-error' });
  }

  /** The API's message when there is one, otherwise the given text. */
  errorFrom(err: { error?: { message?: string }; message?: string }, fallback: string): void {
    this.error(err?.error?.message || fallback);
  }
}
