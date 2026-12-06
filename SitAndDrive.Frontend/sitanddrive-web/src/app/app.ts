import { Component } from '@angular/core';
import { AuthService } from './services/auth.service';
import { NotificationService } from './services/notification.service';
import { SessionTimeoutService } from './services/session-timeout.service';
import { ThemeService } from './services/theme.service';

@Component({
  standalone: false,
  selector: 'app-root',
  templateUrl: './app.html',
  styleUrl: './app.scss'
})
export class App {
  constructor(
    public auth: AuthService,
    public theme: ThemeService,
    private notify: NotificationService,
    sessionTimeout: SessionTimeoutService
  ) {
    sessionTimeout.start(); // sign-out after 15 minutes without activity, with a warning one minute before
  }

  logout(): void {
    this.notify
      .confirm('Odjava', 'Da li se želite odjaviti?', 'Odjavi se')
      .subscribe((ok) => ok && this.auth.logout());
  }
}
