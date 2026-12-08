import type {
  CourtStatus,
  DayType,
  PagedResult,
  SlotAvailabilityStatus,
  SportType,
} from '../../lib/types';

export type { CourtStatus, DayType, PagedResult, SlotAvailabilityStatus, SportType };

export interface VenueSummaryDto {
  id: string;
  name: string;
  address: string;
  district: string;
  description: string | null;
  phoneNumber: string | null;
  activeCourtCount: number;
}

export interface CourtSummaryDto {
  id: string;
  venueId: string;
  venueName: string;
  venueAddress: string;
  district: string;
  name: string;
  sportType: SportType;
  status: CourtStatus;
  slotMinutes: number;
  description: string | null;
  minPricePerHour: number;
  maxPricePerHour: number;
}

export interface OperatingScheduleDto {
  dayOfWeek: string | number;
  openTime: string;
  closeTime: string;
  isClosed: boolean;
}

export interface PricingRuleDto {
  dayType: DayType;
  startTime: string;
  endTime: string;
  pricePerHour: number;
}

export interface CourtDetailDto {
  id: string;
  venueId: string;
  venueName: string;
  venueAddress: string;
  district: string;
  venuePhoneNumber: string | null;
  name: string;
  sportType: SportType;
  status: CourtStatus;
  slotMinutes: number;
  description: string | null;
  operatingSchedules: OperatingScheduleDto[];
  pricingRules: PricingRuleDto[];
}

export interface CourtSlotDto {
  startTime: string;
  endTime: string;
  status: SlotAvailabilityStatus;
  price: number;
}

export interface CourtAvailabilityDto {
  courtId: string;
  courtName: string;
  venueName: string;
  sportType: SportType;
  courtStatus: CourtStatus;
  slotMinutes: number;
  date: string;
  isClosed: boolean;
  openTime: string | null;
  closeTime: string | null;
  slots: CourtSlotDto[];
}

export interface AddOnServiceDto {
  id: string;
  name: string;
  description: string | null;
  unitLabel: string;
  unitPrice: number;
}

export interface CourtSearchParams {
  venueId?: string;
  district?: string;
  sportType?: SportType;
  date?: string;
  fromTime?: string;
  toTime?: string;
  search?: string;
  page?: number;
  pageSize?: number;
}
