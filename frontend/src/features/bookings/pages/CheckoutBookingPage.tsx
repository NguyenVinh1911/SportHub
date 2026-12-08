import { useMemo, useState } from 'react';
import { useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import { Button } from '../../../components/Button';
import { InputField } from '../../../components/InputField';
import { formatTimeShort, formatVnd, SPORT_TYPE_LABELS } from '../../../lib/format';
import { ApiError } from '../../../lib/http';
import { useCheckoutContextQuery, useCreateBookingMutation } from '../api/useBookings';
import { createBookingSchema, type CreateBookingFormValues } from '../schemas/bookingSchemas';

function timeToMinutes(value: string): number {
  const parts = value.split(':').map(Number);
  return (parts[0] ?? 0) * 60 + (parts[1] ?? 0);
}

export default function CheckoutBookingPage() {
  const [searchParams] = useSearchParams();
  const navigate = useNavigate();

  const courtId = searchParams.get('courtId') ?? '';
  const date = searchParams.get('date') ?? '';
  const startTimeParam = searchParams.get('startTime') ?? '';
  const durationMinutes = Number(searchParams.get('duration') ?? '0');

  const [quantities, setQuantities] = useState<Record<string, number>>({});
  const [idempotencyKey] = useState<string>(() => crypto.randomUUID());
  const [submitError, setSubmitError] = useState<string | null>(null);

  const contextQuery = useCheckoutContextQuery(courtId || undefined, date);
  const createBookingMutation = useCreateBookingMutation();

  const {
    register,
    handleSubmit,
    watch,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<CreateBookingFormValues>({
    resolver: zodResolver(createBookingSchema),
    defaultValues: {
      paymentMethod: 'Cod',
      promotionCode: '',
      note: '',
    },
  });

  const selectedMethod = watch('paymentMethod');

  const selectedSlotInfo = useMemo(() => {
    if (!contextQuery.data || !startTimeParam || durationMinutes < 60) {
      return null;
    }

    const startMin = timeToMinutes(startTimeParam);
    const endMin = startMin + durationMinutes;

    const matchedSlots = contextQuery.data.slots.filter((slot) => {
      const slotStartMin = timeToMinutes(slot.startTime);
      const slotEndMin = timeToMinutes(slot.endTime);
      return slotStartMin >= startMin && slotEndMin <= endMin;
    });

    const expectedCount = durationMinutes / contextQuery.data.slotMinutes;
    const allAvailable =
      matchedSlots.length === expectedCount && matchedSlots.every((s) => s.status === 'Available');

    const courtAmount = matchedSlots.reduce((sum, s) => sum + s.price, 0);
    const endTime = matchedSlots[matchedSlots.length - 1]?.endTime ?? '';

    return {
      matchedSlots,
      allAvailable,
      courtAmount,
      endTime,
    };
  }, [contextQuery.data, durationMinutes, startTimeParam]);

  const servicesSubtotal = useMemo(() => {
    if (!contextQuery.data) {
      return 0;
    }
    return contextQuery.data.addOnServices.reduce((sum, service) => {
      const qty = quantities[service.id] ?? 0;
      return sum + service.unitPrice * qty;
    }, 0);
  }, [contextQuery.data, quantities]);

  if (!courtId || !date || !startTimeParam || durationMinutes < 60) {
    return (
      <div className="mx-auto max-w-lg rounded-2xl border border-amber-200 bg-amber-50 p-6 text-center dark:border-amber-900 dark:bg-amber-950/40">
        <h1 className="text-lg font-bold text-amber-900 dark:text-amber-200">
          Thông tin khung giờ đặt sân chưa hợp lệ
        </h1>
        <p className="mt-2 text-sm text-amber-800 dark:text-amber-300">
          Vui lòng quay lại chọn sân và khung giờ tối thiểu 60 phút liên tiếp.
        </p>
        <Link
          to="/"
          className="mt-4 inline-block rounded-lg bg-emerald-600 px-4 py-2 text-sm font-semibold text-white hover:bg-emerald-700"
        >
          Tìm sân ngay
        </Link>
      </div>
    );
  }

  if (contextQuery.isLoading) {
    return (
      <div className="space-y-4" aria-busy="true">
        <div className="h-32 animate-pulse rounded-2xl bg-slate-100 dark:bg-slate-900" />
        <div className="h-72 animate-pulse rounded-2xl bg-slate-100 dark:bg-slate-900" />
      </div>
    );
  }

  if (contextQuery.isError || !contextQuery.data) {
    return (
      <div
        role="alert"
        className="rounded-2xl border border-rose-200 bg-rose-50 p-6 text-rose-800 dark:border-rose-900 dark:bg-rose-950/40 dark:text-rose-200"
      >
        <p className="font-semibold">Không thể tải thông tin đặt sân.</p>
        <div className="mt-4 flex gap-3">
          <Button variant="secondary" onClick={() => void contextQuery.refetch()}>
            Thử lại
          </Button>
          <Link to={`/courts/${courtId}`} className="px-3 py-2 text-sm font-medium underline">
            Quay lại sân
          </Link>
        </div>
      </div>
    );
  }

  const court = contextQuery.data;
  const totalPreview = (selectedSlotInfo?.courtAmount ?? 0) + servicesSubtotal;

  const updateQuantity = (serviceId: string, delta: number) => {
    setQuantities((prev) => {
      const current = prev[serviceId] ?? 0;
      const next = Math.max(0, Math.min(20, current + delta));
      return { ...prev, [serviceId]: next };
    });
  };

  const onSubmit = async (values: CreateBookingFormValues) => {
    setSubmitError(null);

    const services = Object.entries(quantities)
      .filter(([, qty]) => qty > 0)
      .map(([addOnServiceId, quantity]) => ({ addOnServiceId, quantity }));

    try {
      const created = await createBookingMutation.mutateAsync({
        courtId,
        slotDate: date,
        startTime: startTimeParam,
        durationMinutes,
        paymentMethod: values.paymentMethod,
        promotionCode: values.promotionCode?.trim() ? values.promotionCode.trim() : undefined,
        note: values.note?.trim() ? values.note.trim() : undefined,
        services: services.length > 0 ? services : undefined,
        idempotencyKey,
      });

      if (created.paymentMethod === 'Online' && created.paymentUrl) {
        await navigate(created.paymentUrl, { replace: true });
        return;
      }

      await navigate(`/bookings/${created.bookingId}?created=1`, { replace: true });
    } catch (error) {
      if (error instanceof ApiError) {
        const promoErr = error.fieldErrors['promotionCode'];
        if (promoErr?.[0]) {
          setError('promotionCode', { message: promoErr[0] });
        }
        setSubmitError(error.message);
        return;
      }
      setSubmitError('Không thể tạo đơn đặt sân. Vui lòng thử lại.');
    }
  };

  return (
    <div className="space-y-6">
      <div>
        <Link
          to={`/courts/${courtId}?date=${encodeURIComponent(date)}`}
          className="text-sm font-medium text-emerald-700 hover:underline dark:text-emerald-400"
        >
          ← Đổi khung giờ khác
        </Link>
        <h1 className="mt-2 text-2xl font-bold text-slate-900 dark:text-slate-100">
          Xác nhận đặt sân · {court.name}
        </h1>
        <p className="text-sm text-slate-600 dark:text-slate-400">
          {court.venueName} · {court.venueAddress} ({court.district})
        </p>
      </div>

      {selectedSlotInfo && !selectedSlotInfo.allAvailable && (
        <div
          role="alert"
          className="rounded-xl border border-amber-200 bg-amber-50 p-4 text-sm text-amber-900 dark:border-amber-900 dark:bg-amber-950/40 dark:text-amber-200"
        >
          Một hoặc nhiều khung giờ trong lựa chọn vừa thay đổi trạng thái (đã đặt hoặc bảo trì). Vui
          lòng quay lại chọn khung giờ còn trống.
        </div>
      )}

      {submitError && (
        <div
          role="alert"
          className="rounded-xl border border-rose-200 bg-rose-50 p-4 text-sm text-rose-800 dark:border-rose-900 dark:bg-rose-950/40 dark:text-rose-200"
        >
          {submitError}
        </div>
      )}

      <form
        onSubmit={(event) => {
          void handleSubmit(onSubmit)(event);
        }}
        className="grid gap-6 lg:grid-cols-3"
        noValidate
      >
        <div className="space-y-6 lg:col-span-2">
          <section className="rounded-2xl border border-slate-200 bg-white p-6 shadow-sm dark:border-slate-800 dark:bg-slate-900">
            <h2 className="text-lg font-bold text-slate-900 dark:text-slate-100">
              1. Dịch vụ đi kèm (tùy chọn)
            </h2>
            {court.addOnServices.length === 0 ? (
              <p className="mt-2 text-sm text-slate-500">Hiện chưa có dịch vụ đi kèm khả dụng.</p>
            ) : (
              <ul className="mt-4 divide-y divide-slate-100 dark:divide-slate-800">
                {court.addOnServices.map((service) => {
                  const qty = quantities[service.id] ?? 0;
                  return (
                    <li
                      key={service.id}
                      className="flex flex-wrap items-center justify-between gap-3 py-3 first:pt-0 last:pb-0"
                    >
                      <div>
                        <p className="font-semibold text-slate-900 dark:text-slate-100">
                          {service.name}
                        </p>
                        <p className="text-xs text-slate-500 dark:text-slate-400">
                          {formatVnd(service.unitPrice)} / {service.unitLabel}
                          {service.description ? ` · ${service.description}` : ''}
                        </p>
                      </div>
                      <div className="flex items-center gap-2">
                        <button
                          type="button"
                          aria-label={`Giảm số lượng ${service.name}`}
                          onClick={() => {
                            updateQuantity(service.id, -1);
                          }}
                          className="h-8 w-8 rounded-lg border border-slate-300 text-sm font-bold hover:bg-slate-100 dark:border-slate-700 dark:hover:bg-slate-800"
                        >
                          −
                        </button>
                        <span className="w-8 text-center text-sm font-semibold" aria-live="polite">
                          {qty}
                        </span>
                        <button
                          type="button"
                          aria-label={`Tăng số lượng ${service.name}`}
                          onClick={() => {
                            updateQuantity(service.id, 1);
                          }}
                          className="h-8 w-8 rounded-lg border border-slate-300 text-sm font-bold hover:bg-slate-100 dark:border-slate-700 dark:hover:bg-slate-800"
                        >
                          +
                        </button>
                      </div>
                    </li>
                  );
                })}
              </ul>
            )}
          </section>

          <section className="space-y-4 rounded-2xl border border-slate-200 bg-white p-6 shadow-sm dark:border-slate-800 dark:bg-slate-900">
            <h2 className="text-lg font-bold text-slate-900 dark:text-slate-100">
              2. Mã khuyến mãi &amp; Ghi chú
            </h2>
            <InputField
              id="booking-promo"
              label="Mã khuyến mãi (tối đa 1 mã)"
              placeholder="Ví dụ: GIAM10 hoặc CHAOBAN50K"
              error={errors.promotionCode?.message}
              {...register('promotionCode')}
            />
            <p className="text-xs text-slate-500">
              Số tiền giảm chính thức sẽ được máy chủ xác minh và tính lại khi tạo đơn.
            </p>

            <div className="space-y-1.5">
              <label
                htmlFor="booking-note"
                className="block text-sm font-medium text-slate-700 dark:text-slate-200"
              >
                Ghi chú cho sân (tùy chọn)
              </label>
              <textarea
                id="booking-note"
                rows={3}
                placeholder="Ví dụ: Cần mượn thêm 2 áo bib..."
                className="w-full rounded-lg border border-slate-300 bg-white px-3.5 py-2 text-sm text-slate-900 focus:border-emerald-600 focus:ring-2 focus:ring-emerald-600/20 focus:outline-none dark:border-slate-700 dark:bg-slate-950 dark:text-slate-100"
                {...register('note')}
              />
              {errors.note?.message && (
                <p className="text-xs font-medium text-rose-600">{errors.note.message}</p>
              )}
            </div>
          </section>

          <section className="space-y-3 rounded-2xl border border-slate-200 bg-white p-6 shadow-sm dark:border-slate-800 dark:bg-slate-900">
            <h2 className="text-lg font-bold text-slate-900 dark:text-slate-100">
              3. Phương thức thanh toán
            </h2>

            <label className="flex cursor-pointer items-start gap-3 rounded-xl border border-slate-200 p-4 transition has-[:checked]:border-emerald-600 has-[:checked]:bg-emerald-50/50 dark:border-slate-700 dark:has-[:checked]:bg-emerald-950/30">
              <input
                type="radio"
                value="Cod"
                className="mt-1 accent-emerald-600"
                {...register('paymentMethod')}
              />
              <div>
                <p className="font-semibold text-slate-900 dark:text-slate-100">
                  Thanh toán trực tiếp tại sân (COD) — Mặc định
                </p>
                <p className="text-xs text-slate-600 dark:text-slate-400">
                  Khóa slot ngay, nhân viên sân xác nhận và thu tiền khi bạn đến nhận sân.
                </p>
              </div>
            </label>

            <label className="flex cursor-pointer items-start gap-3 rounded-xl border border-slate-200 p-4 transition has-[:checked]:border-emerald-600 has-[:checked]:bg-emerald-50/50 dark:border-slate-700 dark:has-[:checked]:bg-emerald-950/30">
              <input
                type="radio"
                value="Online"
                className="mt-1 accent-emerald-600"
                {...register('paymentMethod')}
              />
              <div>
                <p className="font-semibold text-slate-900 dark:text-slate-100">
                  Thanh toán Online (Mock Gateway · giữ chỗ 15 phút)
                </p>
                <p className="text-xs text-slate-600 dark:text-slate-400">
                  Chuyển đến cổng thanh toán giả lập; đơn tự xác nhận ngay khi thanh toán thành
                  công.
                </p>
              </div>
            </label>
          </section>
        </div>

        <aside className="h-fit space-y-4 rounded-2xl border border-slate-200 bg-white p-6 shadow-sm dark:border-slate-800 dark:bg-slate-900">
          <h2 className="text-lg font-bold text-slate-900 dark:text-slate-100">Tóm tắt đơn</h2>
          <dl className="space-y-2.5 text-sm">
            <div className="flex justify-between gap-2">
              <dt className="text-slate-500">Môn</dt>
              <dd className="font-medium">{SPORT_TYPE_LABELS[court.sportType]}</dd>
            </div>
            <div className="flex justify-between gap-2">
              <dt className="text-slate-500">Ngày</dt>
              <dd className="font-medium">{date}</dd>
            </div>
            <div className="flex justify-between gap-2">
              <dt className="text-slate-500">Khung giờ</dt>
              <dd className="font-medium">
                {formatTimeShort(startTimeParam)} –{' '}
                {selectedSlotInfo?.endTime ? formatTimeShort(selectedSlotInfo.endTime) : '...'} (
                {durationMinutes}p)
              </dd>
            </div>
            <div className="flex justify-between gap-2">
              <dt className="text-slate-500">Tiền sân</dt>
              <dd className="font-semibold">{formatVnd(selectedSlotInfo?.courtAmount ?? 0)}</dd>
            </div>
            <div className="flex justify-between gap-2">
              <dt className="text-slate-500">Dịch vụ đi kèm</dt>
              <dd className="font-semibold">{formatVnd(servicesSubtotal)}</dd>
            </div>
            <div className="flex justify-between border-t border-slate-100 pt-3 text-base dark:border-slate-800">
              <dt className="font-semibold">Tạm tính trước giảm</dt>
              <dd className="font-bold text-emerald-600">{formatVnd(totalPreview)}</dd>
            </div>
          </dl>

          <Button
            type="submit"
            className="w-full"
            disabled={!selectedSlotInfo?.allAvailable}
            isLoading={isSubmitting || createBookingMutation.isPending}
          >
            {selectedMethod === 'Online'
              ? 'Xác nhận & Thanh toán Online'
              : 'Xác nhận đặt sân (COD)'}
          </Button>
        </aside>
      </form>
    </div>
  );
}
