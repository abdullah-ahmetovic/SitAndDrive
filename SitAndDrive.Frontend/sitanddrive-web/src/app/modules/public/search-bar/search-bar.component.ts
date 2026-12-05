import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { LookupService } from '../../../services/lookup.service';
import { LookupItem } from '../../../models/car.model';
import { localDay, toDay } from '../../../validators/form-validators';

@Component({
  selector: 'app-search-bar',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatButtonModule,
    MatIconModule,
  ],
  templateUrl: './search-bar.component.html',
  styleUrl: './search-bar.component.scss'
})
export class SearchBarComponent implements OnInit {
  branches: LookupItem[] = [];
  branchId: number | null = null;
  pickupDate = '';
  returnDate = '';
  error = '';
  // The earliest pickup is tomorrow, like the backend rule.
  tomorrow = localDay(1);

  constructor(private lookupService: LookupService, private router: Router) {}

  ngOnInit(): void {
    this.lookupService.getBranches().subscribe(data => this.branches = data);
  }

  /** Opens the catalogue with the cars that are free for the chosen dates. */
  onSearch(): void {
    this.error = '';
    if (!this.pickupDate || !this.returnDate) {
      this.error = 'Odaberite datum preuzimanja i povratka.';
      return;
    }
    if (toDay(this.pickupDate) < toDay(this.tomorrow)) {
      this.error = 'Preuzimanje je moguće najranije sutra.';
      return;
    }
    if (toDay(this.returnDate) <= toDay(this.pickupDate)) {
      this.error = 'Datum povratka mora biti poslije datuma preuzimanja.';
      return;
    }

    this.router.navigate(['/cars'], {
      queryParams: {
        availableFrom: this.pickupDate,
        availableTo: this.returnDate,
        branchId: this.branchId ?? undefined
      }
    });
  }
}
