import { Component } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDialogModule } from '@angular/material/dialog';
import { SessionTimeoutService } from '../../services/session-timeout.service';

/** The warning before the sign-out for inactivity, with the seconds that are left. */
@Component({
  selector: 'app-session-timeout-dialog',
  standalone: true,
  imports: [MatDialogModule, MatButtonModule],
  template: `
    <h2 mat-dialog-title>Sesija uskoro ističe</h2>
    <mat-dialog-content>
      Niste bili aktivni neko vrijeme. Bićete odjavljeni za <strong>{{ session.secondsLeft() }} s</strong>.
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button mat-button type="button" (click)="session.signOut()">Odjavi se</button>
      <button mat-flat-button type="button" (click)="session.continueSession()" cdkFocusInitial>Nastavi rad</button>
    </mat-dialog-actions>
  `,
})
export class SessionTimeoutDialogComponent {
  constructor(public session: SessionTimeoutService) {}
}
