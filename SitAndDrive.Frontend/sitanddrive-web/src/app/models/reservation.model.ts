export interface CreateReservationRequest {
  carId: number;
  pickupDate: string;
  returnDate: string;
}

export enum ReservationStatus {
  Pending = 0,
  Approved = 1,
  Rejected = 2,
  Cancelled = 3,
  Completed = 4
}

export const RESERVATION_STATUS_LABELS: Record<ReservationStatus, string> = {
  [ReservationStatus.Pending]: 'Na cekanju',
  [ReservationStatus.Approved]: 'Odobrena',
  [ReservationStatus.Rejected]: 'Odbijena',
  [ReservationStatus.Cancelled]: 'Otkazana',
  [ReservationStatus.Completed]: 'Zavrsena'
};

export interface ReservationListItem {
  id: number;
  carId: number;
  carName: string;
  licensePlate: string;
  customerName: string;
  reservationDate: string;
  pickupDate: string;
  returnDate: string;
  daysCount: number;
  status: ReservationStatus;
  isReviewed: boolean;
  cancelledAtUtc: string | null;
  isLateCancellation: boolean;
}

export interface CreateReviewRequest {
  rating: number;
  comment: string | null;
}

export interface CloseReservationRequest {
  returnedDate: string;
  discount: number;
}

export interface Invoice {
  id: number;
  reservationId: number;
  carName: string;
  licensePlate: string;
  customerName: string;
  pickupDate: string;
  daysUsed: number;
  basePrice: number;
  discount: number;
  totalPrice: number;
  issuedAt: string;
}

export interface ReservationFilter {
  status?: ReservationStatus | null;
  search?: string | null;
  pickupFrom?: string | null;
  pickupTo?: string | null;
}
