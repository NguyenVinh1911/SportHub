import type {
  BookingChangeType,
  BookingStatus,
  ChangeRequestStatus,
  PaymentMethod,
  PaymentStatus,
  SportType,
} from '../../lib/types';

export interface BookingServiceInput {
  addOnServiceId: string;
  quantity: number;
}

export interface CreateBookingPayload {
  courtId: string;
  slotDate: string;
  startTime: string;
  durationMinutes: number;
  paymentMethod: PaymentMethod;
  promotionCode?: string;
  note?: string;
  services?: BookingServiceInput[];
  idempotencyKey?: string;
}

export interface CreateBookingResponse {
  bookingId: string;
  bookingCode: string;
  status: BookingStatus;
  paymentMethod: PaymentMethod;
  courtAmount: number;
  servicesAmount: number;
  discountAmount: number;
  totalAmount: number;
  paymentExpiresAtUtc: string | null;
  paymentUrl: string | null;
}

export interface BookingSlotSummaryDto {
  startTime: string;
  unitPrice: number;
  isActive: boolean;
}

export interface BookingServiceItemDto {
  addOnServiceId: string;
  serviceName: string;
  unitLabel: string;
  unitPrice: number;
  quantity: number;
}

export interface BookingChangeRequestDto {
  id: string;
  type: BookingChangeType;
  targetDate: string | null;
  targetStartTime: string | null;
  targetEndTime: string | null;
  reason: string;
  refundPercent: number;
  status: ChangeRequestStatus;
  staffNote: string | null;
  createdAtUtc: string;
  handledAtUtc: string | null;
}

export interface BookingStatusHistoryDto {
  fromStatus: BookingStatus | null;
  toStatus: BookingStatus;
  note: string | null;
  changedAtUtc: string;
}

export interface BookingSummaryDto {
  id: string;
  bookingCode: string;
  courtId: string;
  courtName: string;
  venueName: string;
  district: string;
  sportType: SportType;
  slotDate: string;
  startTime: string;
  endTime: string;
  status: BookingStatus;
  paymentMethod: PaymentMethod;
  paymentStatus: PaymentStatus | null;
  totalAmount: number;
  paymentExpiresAtUtc: string | null;
  rescheduleCount: number;
  hasPendingChangeRequest: boolean;
  createdAtUtc: string;
}

export interface BookingDetailDto {
  id: string;
  bookingCode: string;
  customerId: string;
  customerName: string;
  customerPhoneMasked: string;
  courtId: string;
  courtName: string;
  venueName: string;
  venueAddress: string;
  sportType: SportType;
  slotDate: string;
  startTime: string;
  endTime: string;
  status: BookingStatus;
  paymentMethod: PaymentMethod;
  paymentStatus: PaymentStatus | null;
  courtAmount: number;
  servicesAmount: number;
  discountAmount: number;
  totalAmount: number;
  promotionCodeSnapshot: string | null;
  paymentExpiresAtUtc: string | null;
  rescheduleCount: number;
  note: string | null;
  createdAtUtc: string;
  slots: BookingSlotSummaryDto[];
  serviceItems: BookingServiceItemDto[];
  changeRequests: BookingChangeRequestDto[];
  statusHistories: BookingStatusHistoryDto[];
}

export interface CancelRequestResponse {
  bookingId: string;
  bookingStatus: BookingStatus;
  immediatelyCancelled: boolean;
  refundPercent: number;
}

export interface InitOnlinePaymentResponse {
  bookingId: string;
  bookingCode: string;
  gatewayRef: string;
  amount: number;
  paymentUrl: string;
}

export interface ProcessIpnResponse {
  bookingId: string;
  bookingCode: string;
  bookingStatus: BookingStatus;
  paymentStatus: PaymentStatus;
}

export interface CheckoutCourtContext {
  id: string;
  name: string;
  venueName: string;
  venueAddress: string;
  district: string;
  sportType: SportType;
  slotMinutes: number;
  slots: Array<{
    startTime: string;
    endTime: string;
    status: string;
    price: number;
  }>;
  addOnServices: Array<{
    id: string;
    name: string;
    description: string | null;
    unitLabel: string;
    unitPrice: number;
  }>;
}
