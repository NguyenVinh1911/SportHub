import { keepPreviousData, useQuery } from '@tanstack/react-query';
import type { CourtSearchParams } from '../types';
import { courtKeys } from './courtKeys';
import { courtsApi } from './courtsApi';

export function useDistrictsQuery() {
  return useQuery({
    queryKey: courtKeys.districts(),
    queryFn: ({ signal }) => courtsApi.getDistricts(signal),
    staleTime: 5 * 60_000,
  });
}

export function useCourtsQuery(params: CourtSearchParams) {
  return useQuery({
    queryKey: courtKeys.list(params),
    queryFn: ({ signal }) => courtsApi.getCourts(params, signal),
    placeholderData: keepPreviousData,
  });
}

export function useCourtDetailQuery(courtId: string | undefined) {
  return useQuery({
    queryKey: courtKeys.detail(courtId ?? ''),
    queryFn: ({ signal }) => {
      if (!courtId) {
        return Promise.reject(new Error('Court ID is required.'));
      }
      return courtsApi.getCourtById(courtId, signal);
    },
    enabled: Boolean(courtId),
  });
}

export function useCourtAvailabilityQuery(courtId: string | undefined, date: string) {
  return useQuery({
    queryKey: courtKeys.availability(courtId ?? '', date),
    queryFn: ({ signal }) => {
      if (!courtId) {
        return Promise.reject(new Error('Court ID is required.'));
      }
      return courtsApi.getCourtAvailability(courtId, date, signal);
    },
    enabled: Boolean(courtId) && Boolean(date),
  });
}

export function useAddOnServicesQuery() {
  return useQuery({
    queryKey: courtKeys.addOnServices(),
    queryFn: ({ signal }) => courtsApi.getAddOnServices(signal),
    staleTime: 5 * 60_000,
  });
}
