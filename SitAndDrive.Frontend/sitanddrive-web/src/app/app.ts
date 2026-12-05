import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterOutlet, RouterLink, RouterLinkActive } from '@angular/router';
import { MatToolbarModule } from '@angular/material/toolbar';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { AuthService } from './services/auth.service';
import { NotificationService } from './services/notification.service';
import { SessionTimeoutService } from './services/session-timeout.service';
import { ThemeService } from './services/theme.service';

@Component({
  selector: 'app-root',
  imports: [
    CommonModule,
    RouterOutlet,
    RouterLink,
    RouterLinkActive,
    MatToolbarModule,
    MatButtonModule,
    MatIconModule,
  ],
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
