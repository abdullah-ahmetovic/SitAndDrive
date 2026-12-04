import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import {
  AbstractControl,
  FormBuilder,
  FormGroup,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { finalize } from 'rxjs/operators';
import { fieldError, integer, maxDecimals, notBlank } from '../../../validators/form-validators';
import { SettingsService } from '../../../services/settings.service';
import { NotificationService } from '../../../services/notification.service';

@Component({
  selector: 'app-settings-page',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatProgressSpinnerModule,
  ],
  templateUrl: './settings-page.component.html',
  styleUrl: './settings-page.component.scss',
})
export class SettingsPageComponent implements OnInit {
  form: FormGroup;
  loading = true;
  saving = false;
  errorMessage = '';
  readonly fieldError = fieldError;

  constructor(private fb: FormBuilder, private settings: SettingsService, private notify: NotificationService) {
    this.form = this.fb.group(
      {
        companyName: ['', [Validators.required, notBlank(), Validators.maxLength(150)]],
        address: ['', [Validators.required, notBlank(), Validators.maxLength(200)]],
        email: ['', [Validators.required, Validators.email, Validators.maxLength(150)]],
        phoneNumber: ['', [Validators.required, notBlank(), Validators.maxLength(30)]],
        minRentalDays: [1, [Validators.required, integer(), Validators.min(1)]],
        maxRentalDays: [30, [Validators.required, integer(), Validators.min(1)]],
        cancellationHoursBeforePickup: [24, [Validators.required, integer(), Validators.min(0), Validators.max(720)]],
        depositAmount: [0, [Validators.required, Validators.min(0), maxDecimals(2)]],
      },
      { validators: this.rentalDaysValidator }
    );
  }

  ngOnInit(): void {
    this.settings
      .get()
      .pipe(finalize(() => (this.loading = false)))
      .subscribe({
        next: (data) => this.form.patchValue(data),
        error: () => (this.errorMessage = 'Postavke se ne mogu učitati.'),
      });
  }

  save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.saving = true;
    this.errorMessage = '';

    this.settings
      .update(this.form.getRawValue())
      .pipe(finalize(() => (this.saving = false)))
      .subscribe({
        next: () => this.notify.success('Postavke su sačuvane.'),
        error: (err: HttpErrorResponse) => {
          this.errorMessage = err.error?.message ?? 'Postavke se ne mogu sačuvati.';
        },
      });
  }

  private rentalDaysValidator(group: AbstractControl): ValidationErrors | null {
    const min = group.get('minRentalDays')?.value;
    const max = group.get('maxRentalDays')?.value;
    return min && max && max < min ? { rentalDays: true } : null;
  }
}
