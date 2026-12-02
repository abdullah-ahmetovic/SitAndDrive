import { Component, Input, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { HttpEventType } from '@angular/common/http';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatTooltipModule } from '@angular/material/tooltip';
import { CarImage } from '../../../models/car.model';
import { CarService } from '../../../services/car.service';
import { NotificationService } from '../../../services/notification.service';

/** The same limits as the backend validator. */
const ALLOWED_TYPES = ['image/jpeg', 'image/png', 'image/webp'];
const MAX_SIZE_MB = 5;
const MAX_IMAGES = 10;

/**
 * Admin management of a car's photos: upload with a progress bar, choose the main photo, delete.
 */
@Component({
  selector: 'app-car-images',
  standalone: true,
  imports: [CommonModule, MatButtonModule, MatCardModule, MatIconModule, MatProgressBarModule, MatTooltipModule],
  templateUrl: './car-images.component.html',
  styleUrl: './car-images.component.scss'
})
export class CarImagesComponent implements OnInit {
  @Input({ required: true }) carId!: number;

  images: CarImage[] = [];
  /** Upload progress in percent, null when nothing is uploading. */
  progress: number | null = null;
  uploadingName = '';
  error = '';
  readonly maxImages = MAX_IMAGES;

  constructor(private carService: CarService, private notify: NotificationService) {}

  ngOnInit(): void {
    this.load();
  }

  imageUrl(image: CarImage): string {
    return this.carService.imageUrl(this.carId, image.id);
  }

  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = ''; // the same file can be chosen again
    if (!file) {
      return;
    }

    this.error = '';
    if (!ALLOWED_TYPES.includes(file.type)) {
      this.error = 'Dozvoljene su samo slike JPG, PNG ili WEBP.';
      return;
    }
    if (file.size > MAX_SIZE_MB * 1024 * 1024) {
      this.error = `Slika može imati najviše ${MAX_SIZE_MB} MB.`;
      return;
    }

    this.upload(file);
  }

  setMain(image: CarImage): void {
    this.carService.setMainImage(this.carId, image.id).subscribe({
      next: () => {
        this.notify.success('Glavna slika je promijenjena.');
        this.load();
      },
      error: (err) => this.notify.errorFrom(err, 'Glavna slika nije promijenjena.')
    });
  }

  delete(image: CarImage): void {
    this.notify
      .confirm('Brisanje slike', 'Obrisati ovu sliku auta?', 'Obriši', true)
      .subscribe((ok) => {
        if (!ok) {
          return;
        }
        this.carService.deleteImage(this.carId, image.id).subscribe({
          next: () => {
            this.notify.success('Slika je obrisana.');
            this.load();
          },
          error: (err) => this.notify.errorFrom(err, 'Slika nije obrisana.')
        });
      });
  }

  private upload(file: File): void {
    this.progress = 0;
    this.uploadingName = file.name;

    this.carService.uploadImage(this.carId, file).subscribe({
      next: (event) => {
        if (event.type === HttpEventType.UploadProgress) {
          this.progress = event.total ? Math.round((100 * event.loaded) / event.total) : 0;
        } else if (event.type === HttpEventType.Response) {
          this.progress = null;
          this.notify.success('Slika je dodana.');
          this.load();
        }
      },
      error: (err) => {
        this.progress = null;
        this.error = err.error?.message || 'Slika nije dodana.';
      }
    });
  }

  private load(): void {
    this.carService.getCarById(this.carId).subscribe({
      next: (car) => (this.images = car.images),
      error: () => (this.error = 'Slike se ne mogu učitati.')
    });
  }
}
