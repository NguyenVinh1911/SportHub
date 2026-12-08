import { http } from '../../../lib/http';
import type { CourtStatus, PagedResult } from '../../../lib/types';
import type {
  MaintenanceActionResponse,
  StaffBookingsParams,
  StaffBookingSummaryDto,
  StaffCourtOption,
} from '../types';

export const staffApi = {
  async getBookings(
    params: StaffBookingsParams,
    signal?: AbortSignal,
  ): Promise<PagedResult<StaffBookingSummaryDto>> {
    const cleanParams = Object.fromEntries(
      Object.entries(params).filter(
        ([, value]) => value !== undefined && value !== '' && value !== false,
      ),
    );
    const response = await http.get<PagedResult<StaffBookingSummaryDto>>('/api/v1/staff/bookings', {
      params: cleanParams,
      signal,
    });
    return response.data;
  },

  async getCourts(signal?: AbortSignal): Promise<StaffCourtOption[]> {
    const response = await http.get<PagedResult<StaffCourtOption>>('/api/v1/courts', {
      params: { page: 1, pageSize: 50 },
      signal,
    });
    return response.data.items;
  },

  async confirmBooking(bookingId: string, note?: string): Promise<void> {
    await http.post(`/api/v1/staff/bookings/${bookingId}/confirm`, { note: note ?? null });
  },

  async rejectBooking(bookingId: string, reason: string): Promise<void> {
    await http.post(`/api/v1/staff/bookings/${bookingId}/reject`, { reason });
  },

  async checkInBooking(bookingId: string): Promise<void> {
    await http.post(`/api/v1/staff/bookings/${bookingId}/check-in`);
  },

  async completeBooking(bookingId: string): Promise<void> {
    await http.post(`/api/v1/staff/bookings/${bookingId}/complete`);
  },

  async markNoShow(bookingId: string, note?: string): Promise<void> {
    await http.post(`/api/v1/staff/bookings/${bookingId}/no-show`, { note: note ?? null });
  },

  async handleBookingChange(
    bookingId: string,
    payload: {
      changeRequestId: string;
      approve: boolean;
      isExceptionRefund100: boolean;
      staffNote?: string;
    },
  ): Promise<void> {
    await http.post(`/api/v1/staff/bookings/${bookingId}/approve-change`, payload);
  },

  async createMaintenanceBlock(
    courtId: string,
    payload: {
      startAtUtc: string;
      endAtUtc: string;
      reason: string;
      autoCancelAffectedBookings: boolean;
    },
  ): Promise<MaintenanceActionResponse> {
    const response = await http.post<MaintenanceActionResponse>(
      `/api/v1/staff/courts/${courtId}/maintenance-blocks`,
      payload,
    );
    return response.data;
  },

  async updateCourtStatus(
    courtId: string,
    status: CourtStatus,
  ): Promise<MaintenanceActionResponse> {
    const response = await http.patch<MaintenanceActionResponse>(
      `/api/v1/staff/courts/${courtId}/status`,
      { status },
    );
    return response.data;
  },
};
