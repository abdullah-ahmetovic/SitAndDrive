import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { adminGuard } from '../../guards/auth.guard';
import { CarDetailsComponent } from './car-details/car-details.component';
import { CarFormComponent } from './car-form/car-form.component';
import { CarListComponent } from './car-list/car-list.component';
import { CommonModule } from '@angular/common';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatPaginatorModule } from '@angular/material/paginator';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { MatSortModule } from '@angular/material/sort';
import { MatTableModule } from '@angular/material/table';
import { MatTooltipModule } from '@angular/material/tooltip';
import { SharedModule } from '../../shared/shared.module';
import { CarImagesComponent } from './car-images/car-images.component';
import { CarQrCodeComponent } from './car-qr-code/car-qr-code.component';

const routes: Routes = [
  { path: '', component: CarListComponent },
  { path: 'new', component: CarFormComponent, canActivate: [adminGuard] },
  { path: 'edit/:id', component: CarFormComponent, canActivate: [adminGuard] },
  { path: ':id', component: CarDetailsComponent },
];

/** Car management pages. */
@NgModule({
  declarations: [
    CarDetailsComponent,
    CarFormComponent,
    CarImagesComponent,
    CarListComponent,
    CarQrCodeComponent,
  ],
  imports: [
    CommonModule,
    FormsModule,
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatPaginatorModule,
    MatProgressBarModule,
    MatProgressSpinnerModule,
    MatSelectModule,
    MatSortModule,
    MatTableModule,
    MatTooltipModule,
    SharedModule,
    RouterModule.forChild(routes),
  ],
})
export class CarsModule {}
