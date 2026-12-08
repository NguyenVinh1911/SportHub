import { http } from '../../../lib/http';
import type {
  AddOnServiceDto,
  CourtAvailabilityDto,
  CourtDetailDto,
  CourtSearchParams,
  CourtSummaryDto,
  PagedResult,
  VenueSummaryDto,
} from '../types';

export const courtsApi = {
  async getDistricts(signal?: AbortSignal): Promise<string[]> {
    const response = await http.get<string[]>('/api/v1/venues/districts', { signal });
    return response.data;
  },

  async getVenues(
    params: { district?: string; search?: string; page?: number; pageSize?: number },
    signal?: AbortSignal,
  ): Promise<PagedResult<VenueSummaryDto>> {
    const response = await http.get<PagedResult<VenueSummaryDto>>('/api/v1/venues', {
      params,
      signal,
    });
    return response.data;
  },

  async getCourts(
    params: CourtSearchParams,
    signal?: AbortSignal,
  ): Promise<PagedResult<CourtSummaryDto>> {
    const cleanParams = Object.fromEntries(
      Object.entries(params).filter(([, value]) => value !== undefined && value !== ''),
    );

    const response = await http.get<PagedResult<CourtSummaryDto>>('/api/v1/courts', {
      params: cleanParams,
      signal,
    });
    return response.data;
  },

  async getCourtById(courtId: string, signal?: AbortSignal): Promise<CourtDetailDto> {
    const response = await http.get<CourtDetailDto>(`/api/v1/courts/${courtId}`, { signal });
    return response.data;
  },

  async getCourtAvailability(
    courtId: string,
    date: string,
    signal?: AbortSignal,
  ): Promise<CourtAvailabilityDto> {
    const response = await http.get<CourtAvailabilityDto>(
      `/api/v1/courts/${courtId}/availability`,
      {
        params: { date },
        signal,
      },
    );
    return response.data;
  },

  async getAddOnServices(signal?: AbortSignal): Promise<AddOnServiceDto[]> {
    const response = await http.get<AddOnServiceDto[]>('/api/v1/addon-services', { signal });
    return response.data;
  },
};
