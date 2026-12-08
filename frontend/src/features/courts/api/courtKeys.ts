import type { CourtSearchParams } from '../types';

export const courtKeys = {
  all: ['courts'] as const,
  districts: () => [...courtKeys.all, 'districts'] as const,
  venues: (params?: { district?: string; search?: string; page?: number; pageSize?: number }) =>
    [...courtKeys.all, 'venues', params ?? {}] as const,
  list: (params: CourtSearchParams) => [...courtKeys.all, 'list', params] as const,
  detail: (courtId: string) => [...courtKeys.all, 'detail', courtId] as const,
  availability: (courtId: string, date: string) =>
    [...courtKeys.all, 'availability', courtId, date] as const,
  addOnServices: () => [...courtKeys.all, 'addon-services'] as const,
};
