import type { BookingStatus } from '../../../lib/types';

export const bookingKeys = {
  all: ['bookings'] as const,
  myList: (filters: { status?: BookingStatus | ''; page?: number; pageSize?: number }) =>
    [...bookingKeys.all, 'me', filters] as const,
  detail: (bookingId: string) => [...bookingKeys.all, 'detail', bookingId] as const,
  checkoutContext: (courtId: string, date: string) =>
    [...bookingKeys.all, 'checkout-context', courtId, date] as const,
};
