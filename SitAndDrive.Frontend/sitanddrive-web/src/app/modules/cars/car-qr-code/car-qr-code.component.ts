import { Component, Input, OnChanges } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import QRCode from 'qrcode';
import { NotificationService } from '../../../services/notification.service';

/**
 * QR code with the link to a car's page, to share the car: scanned with a phone camera it opens the same page.
 * The link can also be copied, and the QR code downloaded as a PNG picture.
 */
@Component({
  selector: 'app-car-qr-code',
  standalone: true,
  imports: [MatButtonModule, MatCardModule, MatIconModule],
  templateUrl: './car-qr-code.component.html',
  styleUrl: './car-qr-code.component.scss',
})
export class CarQrCodeComponent implements OnChanges {
  @Input({ required: true }) carId!: number;
  @Input() carName = '';

  link = '';
  /** The QR code as a PNG data URL, used both by the <img> and by the download link. */
  qrDataUrl = '';

  constructor(private notify: NotificationService) {}

  async ngOnChanges(): Promise<void> {
    // The address the app runs on, so the code works on localhost and on a real server alike.
    this.link = `${window.location.origin}/cars/${this.carId}`;
    this.qrDataUrl = await QRCode.toDataURL(this.link, { width: 220, margin: 1 });
  }

  get fileName(): string {
    const name = this.carName.trim().toLowerCase().replace(/[^a-z0-9]+/g, '-') || 'auto';
    return `qr-${name}-${this.carId}.png`;
  }

  copyLink(): void {
    navigator.clipboard.writeText(this.link).then(
      () => this.notify.success('Link je kopiran.'),
      () => this.notify.error('Link se ne može kopirati.')
    );
  }
}
