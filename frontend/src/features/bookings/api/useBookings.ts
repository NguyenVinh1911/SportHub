import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import type { BookingStatus } from '../../../lib/types';
import { bookingsApi } from './bookingsApi';
import { bookingKeys } from './bookingKeys';
import type { CreateBookingPayload } from '../types';

export function useCheckoutContextQuery(courtId: string | undefined, date: string) {
  return useQuery({
    queryKey: bookingKeys.checkoutContext(courtId ?? '', date),
    queryFn: ({ signal }) => bookingsApi.getCheckoutContext(courtId ?? '', date, signal),
    enabled: Boolean(courtId && date),
  });
}

export function useMyBookingsQuery(params: {
  status?: BookingStatus | '';
  page?: number;
  pageSize?: number;
}) {
  return useQuery({
    queryKey: bookingKeys.myList(params),
    queryFn: ({ signal }) => bookingsApi.getMyBookings(params, signal),
  });
}

export function useBookingDetailQuery(bookingId: string | undefined) {
  return useQuery({
    queryKey: bookingKeys.detail(bookingId ?? ''),
    queryFn: ({ signal }) => bookingsApi.getBookingById(bookingId ?? '', signal),
    enabled: Boolean(bookingId),
  });
}

export function useCreateBookingMutation() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (payload: CreateBookingPayload) => bookingsApi.createBooking(payload),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: bookingKeys.all });
      void queryClient.invalidateQueries({ queryKey: ['courts'] });
    },
  });
}

export function useRequestCancelBookingMutation(bookingId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (reason: string) => bookingsApi.requestCancel(bookingId, reason),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: bookingKeys.detail(bookingId) });
      void queryClient.invalidateQueries({ queryKey: bookingKeys.all });
      void queryClient.invalidateQueries({ queryKey: ['courts'] });
    },
  });
}

export function useRequestRescheduleBookingMutation(bookingId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (payload: {
      targetDate: string;
      targetStartTime: string;
      targetEndTime: string;
      reason: string;
    }) => bookingsApi.requestReschedule(bookingId, payload),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: bookingKeys.detail(bookingId) });
      void queryClient.invalidateQueries({ queryKey: bookingKeys.all });
    },
  });
}

export function useInitOnlinePaymentMutation() {
  return useMutation({
    mutationFn: (bookingId: string) => bookingsApi.initOnlinePayment(bookingId),
  });
}

export function useSimulateMockGatewayMutation() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (payload: { gatewayRef: string; amount: number; status: 'SUCCEEDED' | 'FAILED' }) =>
      bookingsApi.simulateMockGateway(payload),
    onSuccess: (data) => {
      void queryClient.invalidateQueries({ queryKey: bookingKeys.detail(data.bookingId) });
      void queryClient.invalidateQueries({ queryKey: bookingKeys.all });
      void queryClient.invalidateQueries({ queryKey: ['courts'] });
    },
  });
}
