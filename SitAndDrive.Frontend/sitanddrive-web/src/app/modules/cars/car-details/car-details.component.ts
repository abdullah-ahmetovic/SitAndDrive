import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { AuthService } from '../../../services/auth.service';
import { CarService } from '../../../services/car.service';
import { ReservationService } from '../../../services/reservation.service';
import { CarAvailability, CarDetails, CarTransmission, EntityStatus } from '../../../models/car.model';
import { RENTAL_MAX_DAYS_AHEAD, fieldError, localDay, pickupDay, returnAfter } from '../../../validators/form-validators';
import { CarQrCodeComponent } from '../car-qr-code/car-qr-code.component';
import { MoneyPipe } from '../../../pipes/money.pipe';

@Component({
  selector: 'app-car-details',
  standalone: true,
  imports: [
    MoneyPipe,
    CommonModule,
    ReactiveFormsModule,
    RouterLink,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressSpinnerModule,
    CarQrCodeComponent,
  ],
  templateUrl: './car-details.component.html',
  styleUrl: './car-details.component.scss'
})
export class CarDetailsComponent implements OnInit {
  car?: CarDetails;
  loading = true;
  loadError = '';

  private readonly fb = inject(FormBuilder);
  readonly fieldError = fieldError;

  // The same period rules as the backend (RentalPeriodRules): pickup from tomorrow up to a year ahead,
  // the return at least one day after the pickup.
  readonly tomorrow = localDay(1);
  readonly lastPickupDay = localDay(RENTAL_MAX_DAYS_AHEAD);
  readonly periodForm = this.fb.nonNullable.group({
    from: ['', [Validators.required, pickupDay()]],
    to: ['', [Validators.required, returnAfter('from')]]
  });
  checking = false;
  availability?: CarAvailability;
  availabilityError = '';
  reserving = false;
  reserved = false;
  /** The photo shown large in the gallery. */
  selectedImageId: number | null = null;

  constructor(
    private auth: AuthService,
    public carService: CarService,
    private reservationService: ReservationService,
    private route: ActivatedRoute,
    private router: Router
  ) {
    const { from, to } = this.periodForm.controls;
    // The return is checked against the pickup, so it is checked again when the pickup changes.
    from.valueChanges.pipe(takeUntilDestroyed()).subscribe(() => to.updateValueAndValidity({ emitEvent: false }));
    this.periodForm.valueChanges.pipe(takeUntilDestroyed()).subscribe(() => this.onDatesChange());
  }

  ngOnInit(): void {
    const id = Number(this.route.snapshot.paramMap.get('id'));

    this.carService.getCarById(id).subscribe({
      next: (car) => {
        this.car = car;
        this.selectedImageId = car.images[0]?.id ?? null;
        this.loading = false;
      },
      error: (err) => {
        this.loadError = err.status === 404 ? 'Auto nije pronađen.' : 'Greška pri učitavanju automobila.';
        this.loading = false;
      }
    });
  }

  get isActive(): boolean {
    return this.car?.status === EntityStatus.Active;
  }

  /** Admins manage cars, so only customers and visitors see the reserve button. */
  get canReserve(): boolean {
    return !this.auth.isAdmin();
  }

  get transmissionLabel(): string {
    return this.car?.transmission === CarTransmission.Automatic ? 'Automatik' : 'Manuelni';
  }

  /** The earlier answer no longer applies once the dates change. */
  onDatesChange(): void {
    this.availability = undefined;
    this.availabilityError = '';
    this.reserved = false;
  }

  checkAvailability(): void {
    // A typed date that breaks the rules is shown under its field and not sent.
    this.periodForm.markAllAsTouched();
    if (!this.car || this.periodForm.invalid) {
      return;
    }

    const { from, to } = this.periodForm.getRawValue();
    this.checking = true;
    this.onDatesChange();

    this.carService.checkAvailability(this.car.id, from, to).subscribe({
      next: (result) => {
        this.availability = result;
        this.checking = false;
      },
      error: (err) => {
        this.availabilityError = err.error?.message || 'Greška pri provjeri dostupnosti.';
        this.checking = false;
      }
    });
  }

  reserve(): void {
    if (!this.car || this.periodForm.invalid) {
      return;
    }

    if (!this.auth.isLoggedIn()) {
      this.router.navigate(['/auth/login']);
      return;
    }

    const { from, to } = this.periodForm.getRawValue();
    this.reserving = true;

    this.reservationService.createReservation({
      carId: this.car.id,
      pickupDate: from,
      returnDate: to
    }).subscribe({
      next: () => {
        this.availability = undefined;
        this.reserved = true;
        this.reserving = false;
      },
      error: (err) => {
        this.availability = undefined;
        this.availabilityError = err.error?.message || 'Greška pri kreiranju rezervacije.';
        this.reserving = false;
      }
    });
  }
}
