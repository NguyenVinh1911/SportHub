import type {
  BookingChangeType,
  BookingStatus,
  ChangeRequestStatus,
  CourtStatus,
  PaymentMethod,
  PaymentStatus,
  SportType,
} from '../../lib/types';

export interface StaffChangeRequestDto {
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

export interface StaffBookingSummaryDto {
  id: string;
  bookingCode: string;
  customerName: string;
  customerPhoneMasked: string;
  courtId: string;
  courtName: string;
  venueName: string;
  sportType: SportType;
  slotDate: string;
  startTime: string;
  endTime: string;
  status: BookingStatus;
  paymentMethod: PaymentMethod;
  paymentStatus: PaymentStatus | null;
  totalAmount: number;
  paymentExpiresAtUtc: string | null;
  pendingChangeRequest: StaffChangeRequestDto | null;
  createdAtUtc: string;
}

export interface AffectedBookingDto {
  bookingId: string;
  bookingCode: string;
  customerName: string;
  customerPhoneMasked: string;
  slotDate: string;
  startTime: string;
  endTime: string;
  status: BookingStatus;
}

export interface MaintenanceActionResponse {
  courtId: string;
  maintenanceBlockId: string | null;
  affectedBookings: AffectedBookingDto[];
}

export interface StaffCourtOption {
  id: string;
  name: string;
  venueName: string;
  sportType: SportType;
  status: CourtStatus;
}

export interface StaffBookingsParams {
  status?: BookingStatus | '';
  date?: string;
  search?: string;
  onlyPendingChanges?: boolean;
  page?: number;
  pageSize?: number;
}
