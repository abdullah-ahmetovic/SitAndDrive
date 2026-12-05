import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { MatTableModule } from '@angular/material/table';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatSortModule, Sort } from '@angular/material/sort';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { MatInputModule } from '@angular/material/input';
import { MatCardModule } from '@angular/material/card';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { AuthService } from '../../../services/auth.service';
import { CarService } from '../../../services/car.service';
import { LookupService } from '../../../services/lookup.service';
import {
  CarListItem,
  CarFilter,
  LookupItem,
  CarModelLookup,
  CarTransmission,
  EntityStatus,
  ImportCarsResult
} from '../../../models/car.model';
import { NotificationService } from '../../../services/notification.service';
import { localDay } from '../../../validators/form-validators';
import { MoneyPipe } from '../../../pipes/money.pipe';

@Component({
  selector: 'app-car-list',
  standalone: true,
  imports: [
    MoneyPipe,
    CommonModule,
    FormsModule,
    MatTableModule,
    MatPaginatorModule,
    MatSortModule,
    MatButtonModule,
    MatIconModule,
    MatFormFieldModule,
    MatSelectModule,
    MatInputModule,
    MatCardModule,
    MatProgressSpinnerModule,
  ],
  templateUrl: './car-list.component.html',
  styleUrl: './car-list.component.scss'
})
export class CarListComponent implements OnInit {
  displayedColumns = ['id', 'licensePlate', 'manufacturer', 'model', 'year', 'transmission', 'pricePerDay', 'branch', 'rating', 'actions'];
  cars: CarListItem[] = [];
  totalItems = 0;
  page = 1;
  pageSize = 10;
  loading = false;

  branches: LookupItem[] = [];
  manufacturers: LookupItem[] = [];
  carModels: CarModelLookup[] = [];

  filter: CarFilter = { status: EntityStatus.Active };
  errorMessage = '';
  // The earliest pickup is tomorrow, like the backend rule.
  tomorrow = localDay(1);
  readonly EntityStatus = EntityStatus;
  importing = false;
  importResult: ImportCarsResult | null = null;

  constructor(
    public auth: AuthService,
    private carService: CarService,
    private lookupService: LookupService,
    private router: Router,
    private route: ActivatedRoute,
    private notify: NotificationService
  ) {}

  ngOnInit(): void {
    // The search on the landing page opens this list with the dates (and branch) already set.
    const query = this.route.snapshot.queryParamMap;
    if (query.get('availableFrom') && query.get('availableTo')) {
      this.filter.availableFrom = query.get('availableFrom');
      this.filter.availableTo = query.get('availableTo');
    }
    if (query.get('branchId')) {
      this.filter.branchId = Number(query.get('branchId'));
    }

    this.loadLookups();
    this.loadCars();
  }

  loadLookups(): void {
    this.lookupService.getBranches().subscribe(data => this.branches = data);
    this.lookupService.getManufacturers().subscribe(data => this.manufacturers = data);
    this.lookupService.getCarModels().subscribe(data => this.carModels = data);
  }

  loadCars(): void {
    this.loading = true;
    this.errorMessage = '';
    this.carService.getCars(this.page, this.pageSize, this.filter).subscribe({
      next: (result) => {
        this.cars = result.items;
        this.totalItems = result.totalItems;
        this.loading = false;
      },
      error: (err) => {
        this.cars = [];
        this.totalItems = 0;
        this.errorMessage = err.error?.message || 'Greška pri učitavanju automobila.';
        this.loading = false;
      }
    });
  }

  exportCars(): void {
    this.carService.exportCars().subscribe({
      error: (err) => this.notify.errorFrom(err, 'Izvoz nije uspio.')
    });
  }

  /** Imports a CSV file in the export format; good rows become cars, the others are listed with the reason. */
  importCars(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = '';
    if (!file) {
      return;
    }
    if (file.size > 1024 * 1024) {
      this.notify.error('CSV fajl može imati najviše 1 MB.');
      return;
    }

    this.importing = true;
    this.importResult = null;
    this.carService.importCars(file).subscribe({
      next: (result) => {
        this.importing = false;
        this.importResult = result;
        if (result.imported > 0) {
          this.page = 1;
          this.loadCars();
        }
      },
      error: (err) => {
        this.importing = false;
        this.notify.errorFrom(err, 'Uvoz nije uspio.');
      }
    });
  }

  /** A click on a column header sorts on the server and starts again from the first page. */
  onSortChange(sort: Sort): void {
    this.filter.sortBy = sort.direction ? sort.active : null;
    this.filter.sortDescending = sort.direction === 'desc';
    this.page = 1;
    this.loadCars();
  }

  onPageChange(event: PageEvent): void {
    this.page = event.pageIndex + 1;
    this.pageSize = event.pageSize;
    this.loadCars();
  }

  onManufacturerFilterChange(): void {
    this.filter.carModelId = null;
    if (this.filter.manufacturerId) {
      this.lookupService.getCarModels(this.filter.manufacturerId).subscribe(data => this.carModels = data);
    } else {
      this.lookupService.getCarModels().subscribe(data => this.carModels = data);
    }
    this.applyFilter();
  }

  /** The availability filter needs both dates, so wait for the second one. */
  onDatesChange(): void {
    if (!!this.filter.availableFrom === !!this.filter.availableTo) {
      this.applyFilter();
    }
  }

  applyFilter(): void {
    this.page = 1;
    this.loadCars();
  }

  resetFilter(): void {
    // Reset clears the filters, the sorting chosen in the table stays.
    this.filter = { status: EntityStatus.Active, sortBy: this.filter.sortBy, sortDescending: this.filter.sortDescending };
    this.page = 1;
    this.lookupService.getCarModels().subscribe(data => this.carModels = data);
    this.loadCars();
  }

  openDetails(id: number): void {
    this.router.navigate(['/cars', id]);
  }

  addCar(): void {
    this.router.navigate(['/cars/new']);
  }

  editCar(id: number): void {
    this.router.navigate(['/cars/edit', id]);
  }

  deleteCar(car: CarListItem): void {
    this.notify
      .confirm('Brisanje auta', `Da li ste sigurni da želite obrisati auto ${car.licensePlate}?`, 'Obriši', true)
      .subscribe((confirmed) => {
        if (!confirmed) {
          return;
        }
        this.carService.deleteCar(car.id).subscribe({
          next: () => {
            this.notify.success(`Auto ${car.licensePlate} je obrisan.`);
            this.loadCars();
          },
          error: (err) => this.notify.errorFrom(err, 'Auto nije obrisan.')
        });
      });
  }

  getTransmissionLabel(t: CarTransmission): string {
    return t === CarTransmission.Automatic ? 'Automatik' : 'Manuelni';
  }
}
