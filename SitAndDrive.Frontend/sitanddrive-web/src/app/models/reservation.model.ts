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
  Completed = 4,
  /** Approved, but the customer did not come for the car; closed without an invoice. */
  NoShow = 5
}

export const RESERVATION_STATUS_LABELS: Record<ReservationStatus, string> = {
  [ReservationStatus.Pending]: 'Na čekanju',
  [ReservationStatus.Approved]: 'Odobrena',
  [ReservationStatus.Rejected]: 'Odbijena',
  [ReservationStatus.Cancelled]: 'Otkazana',
  [ReservationStatus.Completed]: 'Završena',
  [ReservationStatus.NoShow]: 'Nije preuzeta'
};

export interface ReservationListItem {
  id: number;
  carId: number;
  carName: string;
  licensePlate: string;
  customerName: string;
  reservationDate: string;
  pickupDate: string;
  /** The planned return day. */
  returnDate: string;
  /** The day the car really came back; null until the rental is closed. */
  actualReturnDate: string | null;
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
  /** Currency the customer pays in, e.g. "EUR". */
  currencyCode: string;
  currencySymbol: string;
  /** Before the payment: the total with today's rate. After it: the amount that was paid. */
  amountDue: number | null;
  /** KM for 1 unit of the currency: today's rate before the payment, the applied rate after it. */
  rateToBase: number | null;
  isPaid: boolean;
  /** Returned so far and still returnable, in the payment currency. */
  refundedAmount: number;
  refundableAmount: number;
  transactions: InvoiceTransaction[];
}

export enum TransactionType {
  Payment = 0,
  Refund = 1
}

/** Payment methods at the counter (values from the backend PaymentMethod enum). */
export enum PaymentMethod {
  Cash = 2,
  Card = 4
}

export const PAYMENT_METHOD_LABELS: Record<number, string> = {
  [PaymentMethod.Cash]: 'Gotovina',
  [PaymentMethod.Card]: 'Kartica'
};

export interface InvoiceTransaction {
  id: number;
  type: TransactionType;
  paymentMethod: number;
  approvalNumber: number | null;
  currencyCode: string;
  amount: number;
  exchangeRate: number;
  amountInBase: number;
  paidAt: string;
  reason: string | null;
}

export interface RefundPaymentRequest {
  /** In the payment currency. */
  amount: number;
  reason: string;
}

export interface PayInvoiceRequest {
  paymentMethod: PaymentMethod;
  approvalNumber: number | null;
  /** The amount and currency the admin saw and confirmed; the backend refuses the payment if they changed. */
  expectedAmount: number;
  expectedCurrencyCode: string;
}

export interface ReservationFilter {
  status?: ReservationStatus | null;
  search?: string | null;
  pickupFrom?: string | null;
  pickupTo?: string | null;
  sortBy?: string | null;
  sortDescending?: boolean;
}
