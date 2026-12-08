import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import type { CourtStatus } from '../../../lib/types';
import { staffApi } from './staffApi';
import { staffKeys } from './staffKeys';
import type { StaffBookingsParams } from '../types';

export function useStaffBookingsQuery(params: StaffBookingsParams) {
  return useQuery({
    queryKey: staffKeys.bookings(params),
    queryFn: ({ signal }) => staffApi.getBookings(params, signal),
  });
}

export function useStaffCourtsQuery() {
  return useQuery({
    queryKey: staffKeys.courts(),
    queryFn: ({ signal }) => staffApi.getCourts(signal),
  });
}

export function useStaffBookingActionMutation() {
  const queryClient = useQueryClient();

  const invalidateAll = () => {
    void queryClient.invalidateQueries({ queryKey: staffKeys.all });
    void queryClient.invalidateQueries({ queryKey: ['bookings'] });
    void queryClient.invalidateQueries({ queryKey: ['courts'] });
  };

  const confirmMutation = useMutation({
    mutationFn: ({ bookingId, note }: { bookingId: string; note?: string }) =>
      staffApi.confirmBooking(bookingId, note),
    onSuccess: invalidateAll,
  });

  const rejectMutation = useMutation({
    mutationFn: ({ bookingId, reason }: { bookingId: string; reason: string }) =>
      staffApi.rejectBooking(bookingId, reason),
    onSuccess: invalidateAll,
  });

  const checkInMutation = useMutation({
    mutationFn: (bookingId: string) => staffApi.checkInBooking(bookingId),
    onSuccess: invalidateAll,
  });

  const completeMutation = useMutation({
    mutationFn: (bookingId: string) => staffApi.completeBooking(bookingId),
    onSuccess: invalidateAll,
  });

  const noShowMutation = useMutation({
    mutationFn: ({ bookingId, note }: { bookingId: string; note?: string }) =>
      staffApi.markNoShow(bookingId, note),
    onSuccess: invalidateAll,
  });

  const changeMutation = useMutation({
    mutationFn: ({
      bookingId,
      changeRequestId,
      approve,
      isExceptionRefund100,
      staffNote,
    }: {
      bookingId: string;
      changeRequestId: string;
      approve: boolean;
      isExceptionRefund100: boolean;
      staffNote?: string;
    }) =>
      staffApi.handleBookingChange(bookingId, {
        changeRequestId,
        approve,
        isExceptionRefund100,
        staffNote,
      }),
    onSuccess: invalidateAll,
  });

  const maintenanceBlockMutation = useMutation({
    mutationFn: ({
      courtId,
      startAtUtc,
      endAtUtc,
      reason,
      autoCancelAffectedBookings,
    }: {
      courtId: string;
      startAtUtc: string;
      endAtUtc: string;
      reason: string;
      autoCancelAffectedBookings: boolean;
    }) =>
      staffApi.createMaintenanceBlock(courtId, {
        startAtUtc,
        endAtUtc,
        reason,
        autoCancelAffectedBookings,
      }),
    onSuccess: invalidateAll,
  });

  const courtStatusMutation = useMutation({
    mutationFn: ({ courtId, status }: { courtId: string; status: CourtStatus }) =>
      staffApi.updateCourtStatus(courtId, status),
    onSuccess: invalidateAll,
  });

  return {
    confirmMutation,
    rejectMutation,
    checkInMutation,
    completeMutation,
    noShowMutation,
    changeMutation,
    maintenanceBlockMutation,
    courtStatusMutation,
  };
}
