import { http } from '../../../lib/http';
import type { BookingStatus, PagedResult, SportType } from '../../../lib/types';
import type {
  BookingChangeRequestDto,
  BookingDetailDto,
  BookingSummaryDto,
  CancelRequestResponse,
  CheckoutCourtContext,
  CreateBookingPayload,
  CreateBookingResponse,
  InitOnlinePaymentResponse,
  ProcessIpnResponse,
} from '../types';

interface CourtDetailRaw {
  id: string;
  name: string;
  venueName: string;
  venueAddress: string;
  district: string;
  sportType: SportType;
  slotMinutes: number;
}

interface CourtAvailabilityRaw {
  slots: Array<{
    startTime: string;
    endTime: string;
    status: string;
    price: number;
  }>;
}

interface AddOnServiceRaw {
  id: string;
  name: string;
  description: string | null;
  unitLabel: string;
  unitPrice: number;
}

export const bookingsApi = {
  async getCheckoutContext(
    courtId: string,
    date: string,
    signal?: AbortSignal,
  ): Promise<CheckoutCourtContext> {
    const [courtRes, availRes, servicesRes] = await Promise.all([
      http.get<CourtDetailRaw>(`/api/v1/courts/${courtId}`, { signal }),
      http.get<CourtAvailabilityRaw>(`/api/v1/courts/${courtId}/availability`, {
        params: { date },
        signal,
      }),
      http.get<AddOnServiceRaw[]>('/api/v1/addon-services', { signal }),
    ]);

    return {
      ...courtRes.data,
      slots: availRes.data.slots,
      addOnServices: servicesRes.data,
    };
  },

  async createBooking(payload: CreateBookingPayload): Promise<CreateBookingResponse> {
    const response = await http.post<CreateBookingResponse>('/api/v1/bookings', payload, {
      headers: payload.idempotencyKey ? { 'Idempotency-Key': payload.idempotencyKey } : undefined,
    });
    return response.data;
  },

  async getMyBookings(
    params: { status?: BookingStatus | ''; page?: number; pageSize?: number },
    signal?: AbortSignal,
  ): Promise<PagedResult<BookingSummaryDto>> {
    const response = await http.get<PagedResult<BookingSummaryDto>>('/api/v1/bookings/me', {
      params: {
        ...(params.status ? { status: params.status } : {}),
        ...(params.page !== undefined ? { page: params.page } : {}),
        ...(params.pageSize !== undefined ? { pageSize: params.pageSize } : {}),
      },
      signal,
    });
    return response.data;
  },

  async getBookingById(bookingId: string, signal?: AbortSignal): Promise<BookingDetailDto> {
    const response = await http.get<BookingDetailDto>(`/api/v1/bookings/${bookingId}`, {
      signal,
    });
    return response.data;
  },

  async requestCancel(bookingId: string, reason: string): Promise<CancelRequestResponse> {
    const response = await http.post<CancelRequestResponse>(
      `/api/v1/bookings/${bookingId}/cancel-request`,
      { reason },
    );
    return response.data;
  },

  async requestReschedule(
    bookingId: string,
    payload: {
      targetDate: string;
      targetStartTime: string;
      targetEndTime: string;
      reason: string;
    },
  ): Promise<BookingChangeRequestDto> {
    const response = await http.post<BookingChangeRequestDto>(
      `/api/v1/bookings/${bookingId}/reschedule-request`,
      payload,
    );
    return response.data;
  },

  async initOnlinePayment(bookingId: string): Promise<InitOnlinePaymentResponse> {
    const response = await http.post<InitOnlinePaymentResponse>('/api/v1/payments/online/init', {
      bookingId,
    });
    return response.data;
  },

  async simulateMockGateway(payload: {
    gatewayRef: string;
    amount: number;
    status: 'SUCCEEDED' | 'FAILED';
  }): Promise<ProcessIpnResponse> {
    const response = await http.post<ProcessIpnResponse>('/api/v1/payments/mock/simulate', payload);
    return response.data;
  },
};
