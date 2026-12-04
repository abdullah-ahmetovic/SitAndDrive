import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule, FormBuilder, FormGroup, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { fieldError } from '../../../validators/form-validators';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { HttpErrorResponse } from '@angular/common/http';
import { timeout, finalize, catchError } from 'rxjs/operators';
import { EMPTY } from 'rxjs';
import { AuthService } from '../../../services/auth.service';

@Component({
  selector: 'app-login-page',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    RouterLink,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
    MatIconModule,
    MatProgressSpinnerModule,
  ],
  templateUrl: './login-page.component.html',
  styleUrl: './login-page.component.scss'
})
export class LoginPageComponent {
  form: FormGroup;
  loading = false;
  errorMessage = '';
  readonly fieldError = fieldError;
  hidePassword = true;

  constructor(
    private fb: FormBuilder,
    private auth: AuthService,
    private router: Router
  ) {
    this.form = this.fb.group({
      email: ['', [Validators.required, Validators.email]],
      // Same minimum as the backend login and registration rules.
      password: ['', [Validators.required, Validators.minLength(8)]]
    });
  }

  onSubmit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.loading = true;
    this.errorMessage = '';

    this.auth.login(this.form.value).pipe(
      timeout(5000),
      catchError((err: unknown) => {
        if (err instanceof HttpErrorResponse) {
          if (err.status === 401 || err.status === 409) {
            this.errorMessage = 'Pogrešan email ili lozinka.';
          } else if (err.status === 0) {
            this.errorMessage = 'Server nije dostupan. Provjerite vezu i pokušajte ponovo.';
          } else if (err.status >= 500) {
            this.errorMessage = 'Greška na serveru.';
          } else {
            this.errorMessage = err.error?.message ?? 'Prijava nije uspjela. Pokušajte ponovo.';
          }
        } else {
          // timeout error from rxjs
          this.errorMessage = 'Server ne odgovara. Pokušajte ponovo za nekoliko trenutaka.';
        }
        return EMPTY;
      }),
      finalize(() => {
        this.loading = false;
      })
    ).subscribe({
      next: () => {
        // The admin starts on the dashboard, a customer on the catalogue.
        this.router.navigate([this.auth.isAdmin() ? '/dashboard' : '/cars']);
      }
    });
  }
}
