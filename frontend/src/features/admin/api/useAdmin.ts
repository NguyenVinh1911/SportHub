import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import type { DiscountType, SportType } from '../../../lib/types';
import { adminApi, type DayType } from './adminApi';
import { adminKeys } from './adminKeys';
import type { CreateCourtPayload, CreateVenuePayload } from '../types';

export function useAdminVenuesQuery() {
  return useQuery({
    queryKey: adminKeys.venues(),
    queryFn: ({ signal }) => adminApi.getVenues(signal),
  });
}

export function useAdminCourtsQuery() {
  return useQuery({
    queryKey: adminKeys.courts(),
    queryFn: ({ signal }) => adminApi.getCourts(signal),
  });
}

export function useAdminServicesQuery() {
  return useQuery({
    queryKey: adminKeys.services(),
    queryFn: ({ signal }) => adminApi.getServices(signal),
  });
}

export function useAdminPromotionsQuery(page: number) {
  return useQuery({
    queryKey: adminKeys.promotions(page),
    queryFn: ({ signal }) => adminApi.getPromotions(page, signal),
  });
}

export function useAdminStaffAccountsQuery() {
  return useQuery({
    queryKey: adminKeys.staffAccounts(),
    queryFn: ({ signal }) => adminApi.getStaffAccounts(signal),
  });
}

export function useAdminReportSummaryQuery(fromDate?: string, toDate?: string) {
  return useQuery({
    queryKey: adminKeys.reports(fromDate, toDate),
    queryFn: ({ signal }) => adminApi.getReportSummary(fromDate, toDate, signal),
  });
}

export function useAdminMutations() {
  const queryClient = useQueryClient();

  const invalidateCatalog = () => {
    void queryClient.invalidateQueries({ queryKey: adminKeys.all });
    void queryClient.invalidateQueries({ queryKey: ['courts'] });
  };

  return {
    createVenue: useMutation({
      mutationFn: (payload: CreateVenuePayload) => adminApi.createVenue(payload),
      onSuccess: invalidateCatalog,
    }),
    deleteVenue: useMutation({
      mutationFn: (id: string) => adminApi.deleteVenue(id),
      onSuccess: invalidateCatalog,
    }),
    createCourt: useMutation({
      mutationFn: (payload: CreateCourtPayload) => adminApi.createCourt(payload),
      onSuccess: invalidateCatalog,
    }),
    deleteCourt: useMutation({
      mutationFn: (id: string) => adminApi.deleteCourt(id),
      onSuccess: invalidateCatalog,
    }),
    upsertSchedule: useMutation({
      mutationFn: ({
        courtId,
        dayOfWeek,
        openTime,
        closeTime,
        isClosed,
      }: {
        courtId: string;
        dayOfWeek: number;
        openTime: string;
        closeTime: string;
        isClosed: boolean;
      }) => adminApi.upsertSchedule(courtId, { dayOfWeek, openTime, closeTime, isClosed }),
      onSuccess: invalidateCatalog,
    }),
    addPricingRule: useMutation({
      mutationFn: (payload: {
        courtId: string;
        dayType: DayType;
        startTime: string;
        endTime: string;
        pricePerHour: number;
      }) => adminApi.addPricingRule(payload),
      onSuccess: invalidateCatalog,
    }),
    createService: useMutation({
      mutationFn: (payload: {
        name: string;
        unitLabel: string;
        unitPrice: number;
        description?: string;
      }) => adminApi.createService(payload),
      onSuccess: invalidateCatalog,
    }),
    deleteService: useMutation({
      mutationFn: (id: string) => adminApi.deleteService(id),
      onSuccess: invalidateCatalog,
    }),
    createPromotion: useMutation({
      mutationFn: (payload: {
        code: string;
        discountType: DiscountType;
        discountValue: number;
        maxUses: number;
        startAtUtc: string;
        endAtUtc: string;
        minOrderAmount: number;
        applicableSportType?: SportType | null;
        description?: string;
      }) => adminApi.createPromotion(payload),
      onSuccess: invalidateCatalog,
    }),
    deletePromotion: useMutation({
      mutationFn: (id: string) => adminApi.deletePromotion(id),
      onSuccess: invalidateCatalog,
    }),
    createStaffAccount: useMutation({
      mutationFn: (payload: {
        fullName: string;
        email: string;
        phoneNumber: string;
        password: string;
      }) => adminApi.createStaffAccount(payload),
      onSuccess: () => {
        void queryClient.invalidateQueries({ queryKey: adminKeys.staffAccounts() });
      },
    }),
    setStaffLockout: useMutation({
      mutationFn: ({ id, isLockedOut }: { id: string; isLockedOut: boolean }) =>
        adminApi.setStaffLockout(id, isLockedOut),
      onSuccess: () => {
        void queryClient.invalidateQueries({ queryKey: adminKeys.staffAccounts() });
      },
    }),
  };
}
