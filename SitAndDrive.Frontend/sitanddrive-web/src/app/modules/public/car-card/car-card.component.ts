import { Component, Input, Output, EventEmitter } from '@angular/core';
import { CarService } from '../../../services/car.service';
import { CommonModule } from '@angular/common';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { CarListItem, CarTransmission } from '../../../models/car.model';

@Component({
  selector: 'app-car-card',
  standalone: true,
  imports: [CommonModule, MatButtonModule, MatIconModule],
  templateUrl: './car-card.component.html',
  styleUrl: './car-card.component.scss'
})
export class CarCardComponent {
  @Input() car!: CarListItem;
  @Output() rentNow = new EventEmitter<CarListItem>();

  constructor(private carService: CarService) {}

  /** The main photo, or null to show the car icon instead. */
  get imageUrl(): string | null {
    return this.car.mainImageId ? this.carService.imageUrl(this.car.id, this.car.mainImageId) : null;
  }

  get displayName(): string {
    return `${this.car.manufacturerName} ${this.car.carModelName}`;
  }

  get transmissionLabel(): string {
    return this.car.transmission === CarTransmission.Automatic ? 'Automatik' : 'Manuelni';
  }

  get powerLabel(): string {
    return `${this.car.powerKw} kW`;
  }

  onRent(): void {
    this.rentNow.emit(this.car);
  }

}
