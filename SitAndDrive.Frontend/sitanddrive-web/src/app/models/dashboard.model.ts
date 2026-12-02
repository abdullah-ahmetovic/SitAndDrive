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
  recentTransactions: RecentTransaction[];
}

/** A payment (type 0) or a refund (type 1); amount in the payment currency, amountInBase in KM. */
export interface RecentTransaction {
  id: number;
  reservationId: number;
  carName: string;
  type: number;
  amount: number;
  currencyCode: string;
  amountInBase: number;
  paidAt: string;
}
