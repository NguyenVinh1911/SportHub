import { http } from '../../../lib/http';
import type { DayType, DiscountType, PagedResult, SportType } from '../../../lib/types';
import type {
  AddPricingRulePayload,
  AdminAddOnServiceDto,
  AdminCourtDto,
  AdminReportSummaryDto,
  AdminVenueDto,
  CreateCourtPayload,
  CreateVenuePayload,
  PromotionDto,
  StaffAccountDto,
} from '../types';

export const adminApi = {
  async getVenues(signal?: AbortSignal): Promise<AdminVenueDto[]> {
    const res = await http.get<PagedResult<AdminVenueDto>>('/api/v1/venues', {
      params: { page: 1, pageSize: 50 },
      signal,
    });
    return res.data.items;
  },

  async createVenue(payload: CreateVenuePayload): Promise<string> {
    const res = await http.post<string>('/api/v1/admin/venues', payload);
    return res.data;
  },

  async deleteVenue(id: string): Promise<void> {
    await http.delete(`/api/v1/admin/venues/${id}`);
  },

  async getCourts(signal?: AbortSignal): Promise<AdminCourtDto[]> {
    const res = await http.get<PagedResult<AdminCourtDto>>('/api/v1/courts', {
      params: { page: 1, pageSize: 50 },
      signal,
    });
    return res.data.items;
  },

  async createCourt(payload: CreateCourtPayload): Promise<string> {
    const res = await http.post<string>('/api/v1/admin/courts', payload);
    return res.data;
  },

  async deleteCourt(id: string): Promise<void> {
    await http.delete(`/api/v1/admin/courts/${id}`);
  },

  async upsertSchedule(
    courtId: string,
    payload: { dayOfWeek: number; openTime: string; closeTime: string; isClosed: boolean },
  ): Promise<void> {
    await http.put(`/api/v1/admin/courts/${courtId}/schedules`, payload);
  },

  async addPricingRule(payload: AddPricingRulePayload): Promise<string> {
    const res = await http.post<string>('/api/v1/admin/pricing-rules', payload);
    return res.data;
  },

  async getServices(signal?: AbortSignal): Promise<AdminAddOnServiceDto[]> {
    const res = await http.get<AdminAddOnServiceDto[]>('/api/v1/admin/services', { signal });
    return res.data;
  },

  async createService(payload: {
    name: string;
    unitLabel: string;
    unitPrice: number;
    description?: string;
  }): Promise<string> {
    const res = await http.post<string>('/api/v1/admin/services', payload);
    return res.data;
  },

  async deleteService(id: string): Promise<void> {
    await http.delete(`/api/v1/admin/services/${id}`);
  },

  async getPromotions(page: number, signal?: AbortSignal): Promise<PagedResult<PromotionDto>> {
    const res = await http.get<PagedResult<PromotionDto>>('/api/v1/admin/promotions', {
      params: { page, pageSize: 15 },
      signal,
    });
    return res.data;
  },

  async createPromotion(payload: {
    code: string;
    discountType: DiscountType;
    discountValue: number;
    maxUses: number;
    startAtUtc: string;
    endAtUtc: string;
    minOrderAmount: number;
    applicableSportType?: SportType | null;
    description?: string;
  }): Promise<string> {
    const res = await http.post<string>('/api/v1/admin/promotions', payload);
    return res.data;
  },

  async deletePromotion(id: string): Promise<void> {
    await http.delete(`/api/v1/admin/promotions/${id}`);
  },

  async getStaffAccounts(signal?: AbortSignal): Promise<StaffAccountDto[]> {
    const res = await http.get<StaffAccountDto[]>('/api/v1/admin/staff-accounts', { signal });
    return res.data;
  },

  async createStaffAccount(payload: {
    fullName: string;
    email: string;
    phoneNumber: string;
    password: string;
  }): Promise<StaffAccountDto> {
    const res = await http.post<StaffAccountDto>('/api/v1/admin/staff-accounts', payload);
    return res.data;
  },

  async setStaffLockout(id: string, isLockedOut: boolean): Promise<void> {
    await http.patch(`/api/v1/admin/staff-accounts/${id}/lockout`, { isLockedOut });
  },

  async getReportSummary(
    fromDate?: string,
    toDate?: string,
    signal?: AbortSignal,
  ): Promise<AdminReportSummaryDto> {
    const params = Object.fromEntries(
      Object.entries({ fromDate, toDate }).filter(([, v]) => Boolean(v)),
    );
    const res = await http.get<AdminReportSummaryDto>('/api/v1/admin/reports/summary', {
      params,
      signal,
    });
    return res.data;
  },
};

export type { DayType };
