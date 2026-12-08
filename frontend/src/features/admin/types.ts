import type { CourtStatus, DayType, DiscountType, SportType } from '../../lib/types';

export interface AdminVenueDto {
  id: string;
  name: string;
  address: string;
  district: string;
  description: string | null;
  phoneNumber: string | null;
  activeCourtCount: number;
}

export interface AdminCourtDto {
  id: string;
  venueId: string;
  venueName: string;
  name: string;
  sportType: SportType;
  status: CourtStatus;
  slotMinutes: number;
  description: string | null;
  minPricePerHour: number;
  maxPricePerHour: number;
}

export interface AdminAddOnServiceDto {
  id: string;
  name: string;
  description: string | null;
  unitLabel: string;
  unitPrice: number;
  isActive: boolean;
}

export interface PromotionDto {
  id: string;
  code: string;
  description: string | null;
  discountType: DiscountType;
  discountValue: number;
  minOrderAmount: number;
  applicableSportType: SportType | null;
  maxUses: number;
  usedCount: number;
  startAtUtc: string;
  endAtUtc: string;
  isActive: boolean;
}

export interface StaffAccountDto {
  id: string;
  fullName: string;
  email: string;
  phoneNumber: string;
  isLockedOut: boolean;
  createdAtUtc: string;
}

export interface CourtRevenueBreakdownDto {
  courtId: string;
  courtName: string;
  venueName: string;
  bookingCount: number;
  revenue: number;
}

export interface AdminReportSummaryDto {
  totalBookings: number;
  confirmedOrCompletedCount: number;
  cancelledCount: number;
  noShowCount: number;
  expiredCount: number;
  totalRevenue: number;
  codRevenue: number;
  onlineRevenue: number;
  totalBookedHours: number;
  topCourts: CourtRevenueBreakdownDto[];
}

export interface CreateVenuePayload {
  name: string;
  address: string;
  district: string;
  description?: string;
  phoneNumber?: string;
}

export interface CreateCourtPayload {
  venueId: string;
  name: string;
  sportType: SportType;
  slotMinutes: number;
  description?: string;
  defaultPricePerHour: number;
}

export interface AddPricingRulePayload {
  courtId: string;
  dayType: DayType;
  startTime: string;
  endTime: string;
  pricePerHour: number;
}
