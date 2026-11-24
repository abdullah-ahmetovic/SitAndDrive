import { ReservationStatus } from './reservation.model';

/** GET api/sitdrive/dashboard (admin). Amounts are in KM. */
export interface Dashboard {
  pendingReservations: number;
  activeRentals: number;
  activeCars: number;
  fleetUtilizationPercent: number;
  revenueThisMonth: number;
  averageRating: number | null;
  reviewCount: number;
  reservationsByStatus: { status: ReservationStatus; count: number }[];
  revenueByMonth: { year: number; month: number; amount: number }[];
  topCars: { carId: number; carName: string; licensePlate: string; rentals: number; revenue: number }[];
}
