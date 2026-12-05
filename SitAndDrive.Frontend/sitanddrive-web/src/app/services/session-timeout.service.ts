import { Injectable, signal } from '@angular/core';
import { MatDialog, MatDialogRef } from '@angular/material/dialog';
import { SessionTimeoutDialogComponent } from '../components/session-timeout-dialog/session-timeout-dialog.component';
import { AuthService } from './auth.service';
import { NotificationService } from './notification.service';

/** After this many minutes without a click, key press, scroll or mouse move the user is signed out. */
export const IDLE_MINUTES = 15;
/** The warning with the countdown appears this many seconds before that. */
export const WARNING_SECONDS = 60;

export type SessionState = 'active' | 'warning' | 'expired';

/** What the session should do after the given time without activity. */
export function sessionState(idleMs: number): SessionState {
  const limitMs = IDLE_MINUTES * 60 * 1000;
  if (idleMs >= limitMs) return 'expired';
  if (idleMs >= limitMs - WARNING_SECONDS * 1000) return 'warning';
  return 'active';
}

/**
 * Signs out a user who has been inactive for 15 minutes, with a warning and a countdown one minute before.
 * "Nastavi rad" in the warning continues the session and also gets a new token pair.
 */
@Injectable({ providedIn: 'root' })
export class SessionTimeoutService {
  /** Seconds until the sign-out, shown in the warning. */
  readonly secondsLeft = signal(WARNING_SECONDS);

  private lastActivity = Date.now();
  private dialogRef: MatDialogRef<SessionTimeoutDialogComponent> | null = null;
  private started = false;

  constructor(private auth: AuthService, private dialog: MatDialog, private notify: NotificationService) {}

  /** Called once from the root component. */
  start(): void {
    if (this.started) return;
    this.started = true;

    for (const event of ['click', 'keydown', 'scroll', 'mousemove']) {
      document.addEventListener(event, () => this.onActivity(), { passive: true });
    }
    setInterval(() => this.check(), 1000);
  }

  /** "Nastavi rad": the user is active again and gets fresh tokens. */
  continueSession(): void {
    this.closeWarning();
    this.lastActivity = Date.now();
    this.auth.refresh().subscribe({ error: () => undefined }); // a failed refresh is handled on the next request
  }

  signOut(): void {
    this.closeWarning();
    this.auth.logout();
  }

  private onActivity(): void {
    // While the warning is open only its buttons count, so a mouse move does not hide it.
    if (!this.dialogRef) {
      this.lastActivity = Date.now();
    }
  }

  private check(): void {
    if (!this.auth.isLoggedIn()) {
      this.closeWarning();
      this.lastActivity = Date.now(); // the next login starts with a full 15 minutes
      return;
    }

    const idleMs = Date.now() - this.lastActivity;
    const state = sessionState(idleMs);

    if (state === 'expired') {
      this.signOut();
      this.notify.error('Odjavljeni ste jer niste bili aktivni 15 minuta.');
    } else if (state === 'warning') {
      this.secondsLeft.set(Math.ceil((IDLE_MINUTES * 60 * 1000 - idleMs) / 1000));
      if (!this.dialogRef) {
        this.dialogRef = this.dialog.open(SessionTimeoutDialogComponent, { width: '420px', disableClose: true });
      }
    }
  }

  private closeWarning(): void {
    this.dialogRef?.close();
    this.dialogRef = null;
  }
}
