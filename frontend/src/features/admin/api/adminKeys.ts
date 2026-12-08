export const adminKeys = {
  all: ['admin'] as const,
  venues: () => [...adminKeys.all, 'venues'] as const,
  courts: () => [...adminKeys.all, 'courts'] as const,
  services: () => [...adminKeys.all, 'services'] as const,
  promotions: (page: number) => [...adminKeys.all, 'promotions', page] as const,
  staffAccounts: () => [...adminKeys.all, 'staff-accounts'] as const,
  reports: (fromDate?: string, toDate?: string) =>
    [...adminKeys.all, 'reports', fromDate ?? '', toDate ?? ''] as const,
};
