import { Component, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { CarService } from '../../../services/car.service';
import { CarListItem, EntityStatus } from '../../../models/car.model';

@Component({
  selector: 'app-landing-page',
  standalone: false,
  templateUrl: './landing-page.component.html',
  styleUrl: './landing-page.component.scss'
})
export class LandingPageComponent implements OnInit {
  cars: CarListItem[] = [];
  loading = true;
  error = '';

  constructor(
    private carService: CarService,
    private router: Router
  ) {}

  ngOnInit(): void {
    this.loadCars();
  }

  loadCars(): void {
    this.loading = true;
    this.error = '';
    this.carService.getCars(1, 8, { status: EntityStatus.Active }).subscribe({
      next: (result) => {
        this.cars = result.items;
        this.loading = false;
      },
      error: () => {
        this.error = 'Greška pri učitavanju automobila. Pokušajte ponovo.';
        this.loading = false;
      }
    });
  }

  onRentNow(car: CarListItem): void {
    this.router.navigate(['/cars', car.id]);
  }
}
