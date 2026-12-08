import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { Button } from '../../../components/Button';
import { InputField } from '../../../components/InputField';
import { formatVnd } from '../../../lib/format';
import { ApiError } from '../../../lib/http';
import { useAdminMutations, useAdminPromotionsQuery, useAdminServicesQuery } from '../api/useAdmin';
import {
  createPromotionSchema,
  createServiceSchema,
  type CreatePromotionFormValues,
  type CreateServiceFormValues,
} from '../schemas/adminSchemas';

interface AdminServicesPromosTabProps {
  onNotify: (type: 'success' | 'error', text: string) => void;
}

export function AdminServicesPromosTab({ onNotify }: AdminServicesPromosTabProps) {
  const [promoPage, setPromoPage] = useState(1);
  const servicesQuery = useAdminServicesQuery();
  const promosQuery = useAdminPromotionsQuery(promoPage);
  const mutations = useAdminMutations();

  const serviceForm = useForm<CreateServiceFormValues>({
    resolver: zodResolver(createServiceSchema),
    defaultValues: { name: '', unitLabel: 'Lần', unitPrice: 20000, description: '' },
  });

  const promoForm = useForm<CreatePromotionFormValues>({
    resolver: zodResolver(createPromotionSchema),
    defaultValues: {
      code: '',
      discountType: 'Percentage',
      discountValue: 10,
      maxUses: 100,
      minOrderAmount: 100000,
      startDate: '2026-12-01',
      endDate: '2026-12-31',
      description: '',
    },
  });

  const handleCreateService = async (values: CreateServiceFormValues) => {
    try {
      await mutations.createService.mutateAsync({
        name: values.name,
        unitLabel: values.unitLabel,
        unitPrice: values.unitPrice,
        description: values.description || undefined,
      });
      serviceForm.reset();
      onNotify('success', 'Đã thêm dịch vụ đi kèm mới.');
    } catch (error) {
      onNotify('error', error instanceof ApiError ? error.message : 'Thêm dịch vụ thất bại.');
    }
  };

  const handleCreatePromo = async (values: CreatePromotionFormValues) => {
    try {
      await mutations.createPromotion.mutateAsync({
        code: values.code.toUpperCase(),
        discountType: values.discountType,
        discountValue: values.discountValue,
        maxUses: values.maxUses,
        minOrderAmount: values.minOrderAmount,
        startAtUtc: new Date(`${values.startDate}T00:00:00Z`).toISOString(),
        endAtUtc: new Date(`${values.endDate}T23:59:59Z`).toISOString(),
        description: values.description || undefined,
      });
      promoForm.reset();
      onNotify('success', 'Đã tạo mã khuyến mãi mới.');
    } catch (error) {
      onNotify('error', error instanceof ApiError ? error.message : 'Tạo khuyến mãi thất bại.');
    }
  };

  return (
    <div className="grid gap-6 lg:grid-cols-2">
      <section className="space-y-5 rounded-2xl border border-slate-200 bg-white p-6 shadow-sm dark:border-slate-800 dark:bg-slate-900">
        <h2 className="text-lg font-bold">Dịch vụ đi kèm</h2>
        <form
          onSubmit={(e) => {
            void serviceForm.handleSubmit(handleCreateService)(e);
          }}
          className="space-y-3"
        >
          <InputField
            id="admin-svc-name"
            label="Tên dịch vụ"
            error={serviceForm.formState.errors.name?.message}
            {...serviceForm.register('name')}
          />
          <div className="grid gap-3 sm:grid-cols-2">
            <InputField
              id="admin-svc-unit"
              label="Đơn vị tính"
              error={serviceForm.formState.errors.unitLabel?.message}
              {...serviceForm.register('unitLabel')}
            />
            <InputField
              id="admin-svc-price"
              label="Đơn giá (VNĐ)"
              type="number"
              error={serviceForm.formState.errors.unitPrice?.message}
              {...serviceForm.register('unitPrice')}
            />
          </div>
          <Button type="submit" isLoading={mutations.createService.isPending}>
            Thêm dịch vụ
          </Button>
        </form>

        <ul className="divide-y divide-slate-100 dark:divide-slate-800">
          {(servicesQuery.data ?? []).map((svc) => (
            <li key={svc.id} className="flex items-center justify-between gap-2 py-2.5 text-sm">
              <div>
                <p className="font-semibold">
                  {svc.name} ({formatVnd(svc.unitPrice)} / {svc.unitLabel})
                </p>
                <p className="text-xs text-slate-500">
                  {svc.isActive ? 'Đang kích hoạt' : 'Tạm ngưng'}
                </p>
              </div>
              <Button
                variant="danger"
                onClick={() => {
                  if (window.confirm(`Xóa mềm dịch vụ "${svc.name}"?`)) {
                    void mutations.deleteService.mutateAsync(svc.id).then(() => {
                      onNotify('success', `Đã xóa mềm dịch vụ ${svc.name}.`);
                    });
                  }
                }}
              >
                Xóa
              </Button>
            </li>
          ))}
        </ul>
      </section>

      <section className="space-y-5 rounded-2xl border border-slate-200 bg-white p-6 shadow-sm dark:border-slate-800 dark:bg-slate-900">
        <h2 className="text-lg font-bold">Mã khuyến mãi</h2>
        <form
          onSubmit={(e) => {
            void promoForm.handleSubmit(handleCreatePromo)(e);
          }}
          className="space-y-3"
        >
          <div className="grid gap-3 sm:grid-cols-2">
            <InputField
              id="admin-promo-code"
              label="Mã khuyến mãi"
              placeholder="GIAM20"
              error={promoForm.formState.errors.code?.message}
              {...promoForm.register('code')}
            />
            <div className="space-y-1.5">
              <label htmlFor="admin-promo-type" className="block text-sm font-medium">
                Loại giảm
              </label>
              <select
                id="admin-promo-type"
                className="w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm dark:border-slate-700 dark:bg-slate-950"
                {...promoForm.register('discountType')}
              >
                <option value="Percentage">Phần trăm (%)</option>
                <option value="FixedAmount">Số tiền cố định (VNĐ)</option>
              </select>
            </div>
          </div>

          <div className="grid gap-3 sm:grid-cols-3">
            <InputField
              id="admin-promo-value"
              label="Giá trị giảm"
              type="number"
              error={promoForm.formState.errors.discountValue?.message}
              {...promoForm.register('discountValue')}
            />
            <InputField
              id="admin-promo-uses"
              label="Lượt tối đa"
              type="number"
              error={promoForm.formState.errors.maxUses?.message}
              {...promoForm.register('maxUses')}
            />
            <InputField
              id="admin-promo-min"
              label="Đơn tối thiểu"
              type="number"
              error={promoForm.formState.errors.minOrderAmount?.message}
              {...promoForm.register('minOrderAmount')}
            />
          </div>

          <div className="grid gap-3 sm:grid-cols-2">
            <InputField
              id="admin-promo-start"
              label="Từ ngày"
              type="date"
              error={promoForm.formState.errors.startDate?.message}
              {...promoForm.register('startDate')}
            />
            <InputField
              id="admin-promo-end"
              label="Đến ngày"
              type="date"
              error={promoForm.formState.errors.endDate?.message}
              {...promoForm.register('endDate')}
            />
          </div>

          <Button type="submit" isLoading={mutations.createPromotion.isPending}>
            Tạo khuyến mãi
          </Button>
        </form>

        <ul className="divide-y divide-slate-100 dark:divide-slate-800">
          {(promosQuery.data?.items ?? []).map((promo) => (
            <li key={promo.id} className="flex items-center justify-between gap-2 py-2.5 text-sm">
              <div>
                <p className="font-mono font-bold">
                  {promo.code} ·{' '}
                  {promo.discountType === 'Percentage'
                    ? `${String(promo.discountValue)}%`
                    : formatVnd(promo.discountValue)}
                </p>
                <p className="text-xs text-slate-500">
                  Đã dùng {promo.usedCount}/{promo.maxUses} · Đơn tối thiểu{' '}
                  {formatVnd(promo.minOrderAmount)}
                </p>
              </div>
              <Button
                variant="danger"
                onClick={() => {
                  if (window.confirm(`Xóa mềm mã khuyến mãi "${promo.code}"?`)) {
                    void mutations.deletePromotion.mutateAsync(promo.id).then(() => {
                      onNotify('success', `Đã xóa mềm mã ${promo.code}.`);
                    });
                  }
                }}
              >
                Xóa
              </Button>
            </li>
          ))}
        </ul>

        {promosQuery.data && promosQuery.data.totalPages > 1 && (
          <div className="flex justify-between pt-2">
            <Button
              variant="secondary"
              disabled={promoPage <= 1}
              onClick={() => {
                setPromoPage((p) => p - 1);
              }}
            >
              Trước
            </Button>
            <Button
              variant="secondary"
              disabled={promoPage >= promosQuery.data.totalPages}
              onClick={() => {
                setPromoPage((p) => p + 1);
              }}
            >
              Sau
            </Button>
          </div>
        )}
      </section>
    </div>
  );
}
