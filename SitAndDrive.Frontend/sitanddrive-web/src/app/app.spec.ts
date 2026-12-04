import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideHttpClient } from '@angular/common/http';
import { App } from './app';

describe('App', () => {
  beforeEach(async () => {
    localStorage.clear(); // a visitor, not signed in
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [provideRouter([]), provideHttpClient()],
    }).compileComponents();
  });

  it('shows the brand and the sign-in links to a visitor', () => {
    const fixture = TestBed.createComponent(App);
    fixture.detectChanges();
    const page = fixture.nativeElement as HTMLElement;

    expect(page.querySelector('.nav-brand')?.textContent).toContain('Sit & Drive');
    expect(page.textContent).toContain('Prijava');
    expect(page.querySelector('.admin-menu')).toBeNull();
  });
});
