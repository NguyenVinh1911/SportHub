import { useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { Button } from '../../../components/Button';
import { InputField } from '../../../components/InputField';
import { CourtStatusBadge } from '../../../components/StatusBadge';
import { formatVnd, SPORT_TYPE_LABELS } from '../../../lib/format';
import { ApiError } from '../../../lib/http';
import { useAdminCourtsQuery, useAdminMutations, useAdminVenuesQuery } from '../api/useAdmin';
import {
  addPricingRuleSchema,
  createCourtSchema,
  createVenueSchema,
  type AddPricingRuleFormValues,
  type CreateCourtFormValues,
  type CreateVenueFormValues,
} from '../schemas/adminSchemas';

interface AdminCatalogTabProps {
  onNotify: (type: 'success' | 'error', text: string) => void;
}

export function AdminCatalogTab({ onNotify }: AdminCatalogTabProps) {
  const venuesQuery = useAdminVenuesQuery();
  const courtsQuery = useAdminCourtsQuery();
  const mutations = useAdminMutations();

  const venueForm = useForm<CreateVenueFormValues>({
    resolver: zodResolver(createVenueSchema),
    defaultValues: { name: '', address: '', district: '', phoneNumber: '', description: '' },
  });

  const courtForm = useForm<CreateCourtFormValues>({
    resolver: zodResolver(createCourtSchema),
    defaultValues: {
      venueId: '',
      name: '',
      sportType: 'Football7',
      slotMinutes: '30',
      defaultPricePerHour: 350000,
      description: '',
    },
  });

  const pricingForm = useForm<AddPricingRuleFormValues>({
    resolver: zodResolver(addPricingRuleSchema),
    defaultValues: {
      courtId: '',
      dayType: 'Weekday',
      startTime: '17:00',
      endTime: '22:00',
      pricePerHour: 450000,
    },
  });

  const handleVenueSubmit = async (values: CreateVenueFormValues) => {
    try {
      await mutations.createVenue.mutateAsync({
        name: values.name,
        address: values.address,
        district: values.district,
        phoneNumber: values.phoneNumber || undefined,
        description: values.description || undefined,
      });
      venueForm.reset();
      onNotify('success', 'Đã thêm cụm sân mới.');
    } catch (error) {
      onNotify('error', error instanceof ApiError ? error.message : 'Thêm cụm sân thất bại.');
    }
  };

  const handleCourtSubmit = async (values: CreateCourtFormValues) => {
    try {
      await mutations.createCourt.mutateAsync({
        venueId: values.venueId,
        name: values.name,
        sportType: values.sportType,
        slotMinutes: Number(values.slotMinutes),
        defaultPricePerHour: values.defaultPricePerHour,
        description: values.description || undefined,
      });
      courtForm.reset({
        venueId: values.venueId,
        name: '',
        sportType: 'Football7',
        slotMinutes: '30',
        defaultPricePerHour: 350000,
        description: '',
      });
      onNotify('success', 'Đã thêm sân mới kèm khung giờ & giá mặc định.');
    } catch (error) {
      onNotify('error', error instanceof ApiError ? error.message : 'Thêm sân thất bại.');
    }
  };

  const handlePricingSubmit = async (values: AddPricingRuleFormValues) => {
    try {
      await mutations.addPricingRule.mutateAsync(values);
      onNotify('success', 'Đã bổ sung quy tắc giá theo khung giờ.');
    } catch (error) {
      onNotify('error', error instanceof ApiError ? error.message : 'Thêm bảng giá thất bại.');
    }
  };

  return (
    <div className="space-y-8">
      <div className="grid gap-6 lg:grid-cols-2">
        <section className="space-y-4 rounded-2xl border border-slate-200 bg-white p-6 shadow-sm dark:border-slate-800 dark:bg-slate-900">
          <h2 className="text-lg font-bold">Thêm cụm sân mới</h2>
          <form
            onSubmit={(e) => {
              void venueForm.handleSubmit(handleVenueSubmit)(e);
            }}
            className="space-y-3"
          >
            <InputField
              id="admin-venue-name"
              label="Tên cụm sân"
              error={venueForm.formState.errors.name?.message}
              {...venueForm.register('name')}
            />
            <div className="grid gap-3 sm:grid-cols-2">
              <InputField
                id="admin-venue-district"
                label="Khu vực / Quận"
                error={venueForm.formState.errors.district?.message}
                {...venueForm.register('district')}
              />
              <InputField
                id="admin-venue-phone"
                label="Hotline"
                error={venueForm.formState.errors.phoneNumber?.message}
                {...venueForm.register('phoneNumber')}
              />
            </div>
            <InputField
              id="admin-venue-address"
              label="Địa chỉ"
              error={venueForm.formState.errors.address?.message}
              {...venueForm.register('address')}
            />
            <Button type="submit" isLoading={mutations.createVenue.isPending}>
              Tạo cụm sân
            </Button>
          </form>
        </section>

        <section className="space-y-4 rounded-2xl border border-slate-200 bg-white p-6 shadow-sm dark:border-slate-800 dark:bg-slate-900">
          <h2 className="text-lg font-bold">Danh sách cụm sân</h2>
          {venuesQuery.isLoading ? (
            <div className="h-24 animate-pulse rounded-xl bg-slate-100 dark:bg-slate-800" />
          ) : !venuesQuery.data || venuesQuery.data.length === 0 ? (
            <p className="text-sm text-slate-500">Chưa có cụm sân.</p>
          ) : (
            <ul className="divide-y divide-slate-100 dark:divide-slate-800">
              {venuesQuery.data.map((venue) => (
                <li
                  key={venue.id}
                  className="flex items-center justify-between gap-3 py-2.5 first:pt-0 last:pb-0"
                >
                  <div>
                    <p className="font-semibold">{venue.name}</p>
                    <p className="text-xs text-slate-500">
                      {venue.district} · {venue.activeCourtCount} sân đang hoạt động
                    </p>
                  </div>
                  <Button
                    variant="danger"
                    isLoading={mutations.deleteVenue.isPending}
                    onClick={() => {
                      if (window.confirm(`Xác nhận ẩn cụm sân "${venue.name}"?`)) {
                        void mutations.deleteVenue
                          .mutateAsync(venue.id)
                          .then(() => {
                            onNotify('success', `Đã xóa mềm cụm sân ${venue.name}.`);
                          })
                          .catch((err: unknown) => {
                            onNotify(
                              'error',
                              err instanceof ApiError ? err.message : 'Xóa thất bại.',
                            );
                          });
                      }
                    }}
                  >
                    Xóa mềm
                  </Button>
                </li>
              ))}
            </ul>
          )}
        </section>
      </div>

      <div className="grid gap-6 lg:grid-cols-2">
        <section className="space-y-4 rounded-2xl border border-slate-200 bg-white p-6 shadow-sm dark:border-slate-800 dark:bg-slate-900">
          <h2 className="text-lg font-bold">Thêm sân thể thao mới</h2>
          <form
            onSubmit={(e) => {
              void courtForm.handleSubmit(handleCourtSubmit)(e);
            }}
            className="space-y-3"
          >
            <div className="space-y-1.5">
              <label htmlFor="admin-court-venue" className="block text-sm font-medium">
                Cụm sân
              </label>
              <select
                id="admin-court-venue"
                className="w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm dark:border-slate-700 dark:bg-slate-950"
                {...courtForm.register('venueId')}
              >
                <option value="">-- Chọn cụm sân --</option>
                {(venuesQuery.data ?? []).map((v) => (
                  <option key={v.id} value={v.id}>
                    {v.name} ({v.district})
                  </option>
                ))}
              </select>
              {courtForm.formState.errors.venueId?.message && (
                <p className="text-xs text-rose-600">
                  {courtForm.formState.errors.venueId.message}
                </p>
              )}
            </div>

            <div className="grid gap-3 sm:grid-cols-2">
              <InputField
                id="admin-court-name"
                label="Tên sân"
                error={courtForm.formState.errors.name?.message}
                {...courtForm.register('name')}
              />
              <div className="space-y-1.5">
                <label htmlFor="admin-court-sport" className="block text-sm font-medium">
                  Môn thể thao
                </label>
                <select
                  id="admin-court-sport"
                  className="w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm dark:border-slate-700 dark:bg-slate-950"
                  {...courtForm.register('sportType')}
                >
                  {Object.entries(SPORT_TYPE_LABELS).map(([k, label]) => (
                    <option key={k} value={k}>
                      {label}
                    </option>
                  ))}
                </select>
              </div>
            </div>

            <div className="grid gap-3 sm:grid-cols-2">
              <div className="space-y-1.5">
                <label htmlFor="admin-court-slot" className="block text-sm font-medium">
                  Bước slot (phút)
                </label>
                <select
                  id="admin-court-slot"
                  className="w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm dark:border-slate-700 dark:bg-slate-950"
                  {...courtForm.register('slotMinutes')}
                >
                  <option value="30">30 phút</option>
                  <option value="60">60 phút</option>
                </select>
              </div>
              <InputField
                id="admin-court-price"
                label="Giá mặc định (VNĐ/giờ)"
                type="number"
                error={courtForm.formState.errors.defaultPricePerHour?.message}
                {...courtForm.register('defaultPricePerHour')}
              />
            </div>

            <Button type="submit" isLoading={mutations.createCourt.isPending}>
              Tạo sân
            </Button>
          </form>
        </section>

        <section className="space-y-4 rounded-2xl border border-slate-200 bg-white p-6 shadow-sm dark:border-slate-800 dark:bg-slate-900">
          <h2 className="text-lg font-bold">Thêm khung giá cho sân</h2>
          <form
            onSubmit={(e) => {
              void pricingForm.handleSubmit(handlePricingSubmit)(e);
            }}
            className="space-y-3"
          >
            <div className="grid gap-3 sm:grid-cols-2">
              <div className="space-y-1.5">
                <label htmlFor="admin-price-court" className="block text-sm font-medium">
                  Chọn sân
                </label>
                <select
                  id="admin-price-court"
                  className="w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm dark:border-slate-700 dark:bg-slate-950"
                  {...pricingForm.register('courtId')}
                >
                  <option value="">-- Chọn sân --</option>
                  {(courtsQuery.data ?? []).map((c) => (
                    <option key={c.id} value={c.id}>
                      {c.name} · {c.venueName}
                    </option>
                  ))}
                </select>
              </div>
              <div className="space-y-1.5">
                <label htmlFor="admin-price-daytype" className="block text-sm font-medium">
                  Loại ngày
                </label>
                <select
                  id="admin-price-daytype"
                  className="w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm dark:border-slate-700 dark:bg-slate-950"
                  {...pricingForm.register('dayType')}
                >
                  <option value="Weekday">Ngày thường (T2–T6)</option>
                  <option value="Weekend">Cuối tuần (T7–CN)</option>
                </select>
              </div>
            </div>

            <div className="grid gap-3 sm:grid-cols-3">
              <InputField
                id="admin-price-start"
                label="Từ giờ"
                type="time"
                error={pricingForm.formState.errors.startTime?.message}
                {...pricingForm.register('startTime')}
              />
              <InputField
                id="admin-price-end"
                label="Đến giờ"
                type="time"
                error={pricingForm.formState.errors.endTime?.message}
                {...pricingForm.register('endTime')}
              />
              <InputField
                id="admin-price-val"
                label="Giá/giờ (VNĐ)"
                type="number"
                error={pricingForm.formState.errors.pricePerHour?.message}
                {...pricingForm.register('pricePerHour')}
              />
            </div>

            <Button type="submit" isLoading={mutations.addPricingRule.isPending}>
              Thêm quy tắc giá
            </Button>
          </form>

          <div className="border-t border-slate-100 pt-4 dark:border-slate-800">
            <h3 className="text-sm font-bold">Danh sách sân hiện có</h3>
            <ul className="mt-2 max-h-56 divide-y divide-slate-100 overflow-y-auto dark:divide-slate-800">
              {(courtsQuery.data ?? []).map((court) => (
                <li key={court.id} className="flex items-center justify-between gap-2 py-2 text-sm">
                  <div>
                    <span className="font-semibold">{court.name}</span> ·{' '}
                    <span className="text-xs text-slate-500">
                      {court.venueName} · {formatVnd(court.minPricePerHour)}–
                      {formatVnd(court.maxPricePerHour)}/h
                    </span>
                  </div>
                  <div className="flex items-center gap-2">
                    <CourtStatusBadge status={court.status} />
                    <Button
                      variant="danger"
                      isLoading={mutations.deleteCourt.isPending}
                      onClick={() => {
                        if (window.confirm(`Xác nhận ẩn sân "${court.name}"?`)) {
                          void mutations.deleteCourt
                            .mutateAsync(court.id)
                            .then(() => {
                              onNotify('success', `Đã xóa mềm sân ${court.name}.`);
                            })
                            .catch((err: unknown) => {
                              onNotify(
                                'error',
                                err instanceof ApiError ? err.message : 'Xóa sân thất bại.',
                              );
                            });
                        }
                      }}
                    >
                      Xóa
                    </Button>
                  </div>
                </li>
              ))}
            </ul>
          </div>
        </section>
      </div>
    </div>
  );
}
