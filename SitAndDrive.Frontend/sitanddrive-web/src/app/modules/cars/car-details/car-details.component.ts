import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { CarService } from '../../../services/car.service';
import { CarAvailability, CarDetails, CarTransmission, EntityStatus } from '../../../models/car.model';

@Component({
  selector: 'app-car-details',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    RouterLink,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressSpinnerModule,
  ],
  templateUrl: './car-details.component.html',
  styleUrl: './car-details.component.scss'
})
export class CarDetailsComponent implements OnInit {
  car?: CarDetails;
  loading = true;
  loadError = '';

  today = new Date().toISOString().slice(0, 10);
  from = '';
  to = '';
  checking = false;
  availability?: CarAvailability;
  availabilityError = '';

  constructor(
    private carService: CarService,
    private route: ActivatedRoute
  ) {}

  ngOnInit(): void {
    const id = Number(this.route.snapshot.paramMap.get('id'));

    this.carService.getCarById(id).subscribe({
      next: (car) => {
        this.car = car;
        this.loading = false;
      },
      error: (err) => {
        this.loadError = err.status === 404 ? 'Auto nije pronaden.' : 'Greska pri ucitavanju automobila.';
        this.loading = false;
      }
    });
  }

  get isActive(): boolean {
    return this.car?.status === EntityStatus.Active;
  }

  get transmissionLabel(): string {
    return this.car?.transmission === CarTransmission.Automatic ? 'Automatik' : 'Manual';
  }

  /** The earlier answer no longer applies once the dates change. */
  onDatesChange(): void {
    this.availability = undefined;
    this.availabilityError = '';
  }

  checkAvailability(): void {
    if (!this.car || !this.from || !this.to) {
      this.availabilityError = 'Odaberite oba datuma.';
      return;
    }

    this.checking = true;
    this.onDatesChange();

    this.carService.checkAvailability(this.car.id, this.from, this.to).subscribe({
      next: (result) => {
        this.availability = result;
        this.checking = false;
      },
      error: (err) => {
        this.availabilityError = err.error?.message || 'Greska pri provjeri dostupnosti.';
        this.checking = false;
      }
    });
  }
}
