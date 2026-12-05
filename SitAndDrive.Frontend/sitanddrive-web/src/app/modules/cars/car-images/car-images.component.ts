import { Component, Input, OnDestroy, OnInit } from '@angular/core';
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
 * Admin management of a car's photos: choose a photo with the button or drag it onto the drop zone,
 * see a preview, upload it with a progress bar, choose the main photo, delete.
 */
@Component({
  selector: 'app-car-images',
  standalone: true,
  imports: [CommonModule, MatButtonModule, MatCardModule, MatIconModule, MatProgressBarModule, MatTooltipModule],
  templateUrl: './car-images.component.html',
  styleUrl: './car-images.component.scss'
})
export class CarImagesComponent implements OnInit, OnDestroy {
  @Input({ required: true }) carId!: number;

  images: CarImage[] = [];
  /** Upload progress in percent, null when nothing is uploading. */
  progress: number | null = null;
  uploadingName = '';
  error = '';
  readonly maxImages = MAX_IMAGES;

  /** The photo chosen but not uploaded yet, and its preview made in the browser. */
  selectedFile: File | null = null;
  previewUrl: string | null = null;
  /** True while a file is dragged over the drop zone, to highlight it. */
  dragging = false;

  constructor(private carService: CarService, private notify: NotificationService) {}

  ngOnInit(): void {
    this.load();
  }

  ngOnDestroy(): void {
    this.clearSelection();
  }

  get canAdd(): boolean {
    return this.progress === null && this.images.length < MAX_IMAGES;
  }

  imageUrl(image: CarImage): string {
    return this.carService.imageUrl(this.carId, image.id);
  }

  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = ''; // the same file can be chosen again
    if (file) {
      this.choose(file);
    }
  }

  // The browser opens a dropped file itself unless dragover and drop call preventDefault.
  onDragOver(event: DragEvent): void {
    event.preventDefault();
    this.dragging = this.canAdd;
  }

  onDragLeave(): void {
    this.dragging = false;
  }

  onDrop(event: DragEvent): void {
    event.preventDefault();
    this.dragging = false;
    const file = event.dataTransfer?.files[0];
    if (file && this.canAdd) {
      this.choose(file);
    }
  }

  /** Uploads the chosen photo after the preview. */
  uploadSelected(): void {
    if (this.selectedFile) {
      this.upload(this.selectedFile);
    }
  }

  clearSelection(): void {
    if (this.previewUrl) {
      URL.revokeObjectURL(this.previewUrl); // frees the memory of the preview
    }
    this.selectedFile = null;
    this.previewUrl = null;
  }

  /** The same checks for a chosen and a dropped file; a valid file gets a preview. */
  private choose(file: File): void {
    this.error = '';
    if (!ALLOWED_TYPES.includes(file.type)) {
      this.error = 'Dozvoljene su samo slike JPG, PNG ili WEBP.';
      return;
    }
    if (file.size > MAX_SIZE_MB * 1024 * 1024) {
      this.error = `Slika može imati najviše ${MAX_SIZE_MB} MB.`;
      return;
    }

    this.clearSelection();
    this.selectedFile = file;
    this.previewUrl = URL.createObjectURL(file);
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
          this.clearSelection();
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
