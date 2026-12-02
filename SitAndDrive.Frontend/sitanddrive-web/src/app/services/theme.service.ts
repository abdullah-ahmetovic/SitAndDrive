import { Injectable } from '@angular/core';

const THEME_KEY = 'sitdrive.theme';

/**
 * Light or dark theme. The choice is remembered in the browser; without a saved choice the
 * operating system's setting is used. The class "dark" on <html> switches color-scheme in styles.scss.
 */
@Injectable({ providedIn: 'root' })
export class ThemeService {
  isDark = false;

  constructor() {
    const saved = this.read();
    this.isDark = saved ? saved === 'dark' : window.matchMedia?.('(prefers-color-scheme: dark)').matches ?? false;
    this.apply();
  }

  toggle(): void {
    this.isDark = !this.isDark;
    try {
      localStorage.setItem(THEME_KEY, this.isDark ? 'dark' : 'light');
    } catch {
      // Storage can be blocked (private window); the theme still changes for this visit.
    }
    this.apply();
  }

  private read(): string | null {
    try {
      return localStorage.getItem(THEME_KEY);
    } catch {
      return null;
    }
  }

  private apply(): void {
    document.documentElement.classList.toggle('dark', this.isDark);
  }
}
