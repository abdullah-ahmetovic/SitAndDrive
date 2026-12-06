import { TestBed } from '@angular/core/testing';
import { App } from './app';
import { AppModule } from './app.module';

describe('App', () => {
  beforeEach(async () => {
    localStorage.clear(); // a visitor, not signed in
    // App is declared in AppModule, so the test uses the same module as the running app.
    await TestBed.configureTestingModule({
      imports: [AppModule],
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
