import type { StaffBookingsParams } from '../types';

export const staffKeys = {
  all: ['staff'] as const,
  bookings: (params: StaffBookingsParams) => [...staffKeys.all, 'bookings', params] as const,
  courts: () => [...staffKeys.all, 'courts'] as const,
};
