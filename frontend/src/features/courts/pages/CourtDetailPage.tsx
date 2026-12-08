import { useId, useMemo, useState } from 'react';
import { Link, useParams, useSearchParams } from 'react-router-dom';
import { Button } from '../../../components/Button';
import {
  DAY_OF_WEEK_LABELS,
  formatTimeShort,
  formatVnd,
  getTodayDateInputValue,
  SPORT_TYPE_LABELS,
} from '../../../lib/format';
import { ApiError } from '../../../lib/http';
import { useCurrentUserQuery } from '../../auth/api/useAuth';
import {
  useAddOnServicesQuery,
  useCourtAvailabilityQuery,
  useCourtDetailQuery,
} from '../api/useCourts';
import { SlotAvailabilityGrid } from '../components/SlotAvailabilityGrid';

export default function CourtDetailPage() {
  const { courtId } = useParams<{ courtId: string }>();
  const [searchParams, setSearchParams] = useSearchParams();
  const initialDate = searchParams.get('date') || getTodayDateInputValue();
  const [selectedDate, setSelectedDate] = useState(initialDate);
  const [selectedStarts, setSelectedStarts] = useState<string[]>([]);
  const dateInputId = useId();

  const { data: user } = useCurrentUserQuery();
  const detailQuery = useCourtDetailQuery(courtId);
  const availabilityQuery = useCourtAvailabilityQuery(courtId, selectedDate);
  const servicesQuery = useAddOnServicesQuery();

  const slots = useMemo(() => availabilityQuery.data?.slots ?? [], [availabilityQuery.data?.slots]);

  const handleDateChange = (nextDate: string) => {
    setSelectedDate(nextDate);
    setSelectedStarts([]);
    setSearchParams({ date: nextDate }, { replace: true });
  };

  const handleToggleSlot = (slotStart: string) => {
    const clickedIndex = slots.findIndex((s) => s.startTime === slotStart);
    if (clickedIndex === -1 || slots[clickedIndex]?.status !== 'Available') {
      return;
    }

    setSelectedStarts((prev) => {
      if (prev.length === 0) {
        return [slotStart];
      }

      const selectedIndices = prev
        .map((start) => slots.findIndex((s) => s.startTime === start))
        .filter((idx) => idx !== -1)
        .sort((a, b) => a - b);

      const minIndex = selectedIndices[0];
      const maxIndex = selectedIndices[selectedIndices.length - 1];
      if (minIndex === undefined || maxIndex === undefined) {
        return [slotStart];
      }

      if (selectedIndices.includes(clickedIndex)) {
        if (clickedIndex === minIndex) {
          return selectedIndices
            .slice(1)
            .map((idx) => slots[idx]?.startTime)
            .filter((t): t is string => Boolean(t));
        }
        if (clickedIndex === maxIndex) {
          return selectedIndices
            .slice(0, -1)
            .map((idx) => slots[idx]?.startTime)
            .filter((t): t is string => Boolean(t));
        }
        return [slotStart];
      }

      if (clickedIndex === minIndex - 1 || clickedIndex === maxIndex + 1) {
        return [...selectedIndices, clickedIndex]
          .sort((a, b) => a - b)
          .map((idx) => slots[idx]?.startTime)
          .filter((t): t is string => Boolean(t));
      }

      return [slotStart];
    });
  };

  const selectedSlots = useMemo(
    () => slots.filter((s) => selectedStarts.includes(s.startTime)),
    [slots, selectedStarts],
  );

  const slotMinutes = availabilityQuery.data?.slotMinutes ?? detailQuery.data?.slotMinutes ?? 30;
  const totalMinutes = selectedSlots.length * slotMinutes;
  const totalCourtPrice = selectedSlots.reduce((sum, s) => sum + s.price, 0);
  const meetsMinimumDuration = totalMinutes >= 60;

  if (detailQuery.isLoading) {
    return (
      <div className="space-y-4" aria-busy="true">
        <div className="h-32 animate-pulse rounded-2xl bg-slate-100 dark:bg-slate-900" />
        <div className="h-64 animate-pulse rounded-2xl bg-slate-100 dark:bg-slate-900" />
      </div>
    );
  }

  if (detailQuery.isError || !detailQuery.data) {
    const message =
      detailQuery.error instanceof ApiError
        ? detailQuery.error.message
        : 'Không thể tải thông tin sân.';

    return (
      <div className="rounded-2xl border border-rose-200 bg-rose-50 p-6 text-rose-800 dark:border-rose-900 dark:bg-rose-950/40 dark:text-rose-200">
        <p className="font-semibold">{message}</p>
        <div className="mt-4 flex gap-3">
          <Button variant="secondary" onClick={() => void detailQuery.refetch()}>
            Thử lại
          </Button>
          <Link
            to="/"
            className="inline-flex items-center rounded-lg px-3 py-2 text-sm font-medium underline"
          >
            Quay lại danh sách sân
          </Link>
        </div>
      </div>
    );
  }

  const court = detailQuery.data;

  return (
    <div className="space-y-8">
      <div>
        <Link
          to="/"
          className="inline-flex items-center text-sm font-medium text-emerald-700 hover:underline dark:text-emerald-400"
        >
          ← Quay lại tìm sân
        </Link>
      </div>

      <section className="rounded-2xl border border-slate-200 bg-white p-6 shadow-sm dark:border-slate-800 dark:bg-slate-900">
        <div className="flex flex-wrap items-start justify-between gap-4">
          <div>
            <div className="flex flex-wrap items-center gap-2">
              <span className="rounded-full bg-emerald-50 px-3 py-1 text-xs font-semibold text-emerald-700 dark:bg-emerald-950/60 dark:text-emerald-300">
                {SPORT_TYPE_LABELS[court.sportType]}
              </span>
              <span className="rounded-full bg-slate-100 px-3 py-1 text-xs font-medium text-slate-700 dark:bg-slate-800 dark:text-slate-300">
                Bước slot {court.slotMinutes} phút
              </span>
              {court.status === 'Maintenance' && (
                <span className="rounded-full bg-amber-100 px-3 py-1 text-xs font-semibold text-amber-800 dark:bg-amber-950/60 dark:text-amber-300">
                  Sân đang bảo trì
                </span>
              )}
            </div>
            <h1 className="mt-3 text-2xl font-bold text-slate-900 sm:text-3xl dark:text-slate-100">
              {court.name} · {court.venueName}
            </h1>
            <p className="mt-1 text-sm text-slate-600 dark:text-slate-400">
              {court.venueAddress} ({court.district})
              {court.venuePhoneNumber ? ` · Hotline: ${court.venuePhoneNumber}` : ''}
            </p>
            {court.description && (
              <p className="mt-3 text-sm text-slate-700 dark:text-slate-300">{court.description}</p>
            )}
          </div>
        </div>
      </section>

      <div className="grid gap-6 lg:grid-cols-3">
        <section className="space-y-5 rounded-2xl border border-slate-200 bg-white p-6 shadow-sm lg:col-span-2 dark:border-slate-800 dark:bg-slate-900">
          <div className="flex flex-wrap items-center justify-between gap-3">
            <h2 className="text-lg font-bold text-slate-900 dark:text-slate-100">
              Lịch trống theo ngày
            </h2>
            <div className="flex items-center gap-2">
              <label
                htmlFor={dateInputId}
                className="text-xs font-semibold text-slate-600 uppercase dark:text-slate-400"
              >
                Chọn ngày
              </label>
              <input
                id={dateInputId}
                type="date"
                value={selectedDate}
                onChange={(e) => {
                  handleDateChange(e.target.value);
                }}
                className="rounded-lg border border-slate-300 bg-white px-3 py-1.5 text-sm text-slate-900 focus:border-emerald-600 focus:outline-none dark:border-slate-700 dark:bg-slate-950 dark:text-slate-100"
              />
            </div>
          </div>

          {availabilityQuery.isLoading ? (
            <div className="grid grid-cols-3 gap-2.5 sm:grid-cols-4" aria-busy="true">
              {Array.from({ length: 12 }).map((_, index) => (
                <div
                  key={index}
                  className="h-14 animate-pulse rounded-xl bg-slate-100 dark:bg-slate-800"
                />
              ))}
            </div>
          ) : availabilityQuery.isError ? (
            <div
              role="alert"
              className="rounded-xl border border-rose-200 bg-rose-50 p-4 text-sm text-rose-800 dark:border-rose-900 dark:bg-rose-950/40 dark:text-rose-200"
            >
              <p>Không tải được lịch trống cho ngày đã chọn.</p>
              <Button
                variant="secondary"
                className="mt-3"
                onClick={() => void availabilityQuery.refetch()}
              >
                Thử lại
              </Button>
            </div>
          ) : availabilityQuery.data?.isClosed ? (
            <div className="rounded-xl border border-slate-200 bg-slate-50 p-6 text-center text-sm text-slate-600 dark:border-slate-800 dark:bg-slate-950 dark:text-slate-400">
              Sân tạm nghỉ vào ngày này. Vui lòng chọn ngày khác.
            </div>
          ) : (
            <SlotAvailabilityGrid
              slots={slots}
              slotMinutes={slotMinutes}
              selectedStarts={selectedStarts}
              onToggleSlot={handleToggleSlot}
            />
          )}
        </section>

        <aside className="space-y-4">
          <div className="rounded-2xl border border-slate-200 bg-white p-6 shadow-sm dark:border-slate-800 dark:bg-slate-900">
            <h2 className="text-lg font-bold text-slate-900 dark:text-slate-100">
              Tạm tính khung giờ chọn
            </h2>

            {selectedSlots.length === 0 ? (
              <p className="mt-3 text-sm text-slate-600 dark:text-slate-400">
                Chọn các khung giờ còn trống trên lưới để xem tổng thời lượng và chi phí sân.
              </p>
            ) : (
              <div className="mt-4 space-y-3 text-sm">
                <div className="flex justify-between">
                  <span className="text-slate-600 dark:text-slate-400">Ngày chơi</span>
                  <span className="font-semibold">{selectedDate}</span>
                </div>
                <div className="flex justify-between">
                  <span className="text-slate-600 dark:text-slate-400">Khung giờ</span>
                  <span className="font-semibold">
                    {formatTimeShort(selectedSlots[0]?.startTime ?? '')} –{' '}
                    {formatTimeShort(selectedSlots[selectedSlots.length - 1]?.endTime ?? '')}
                  </span>
                </div>
                <div className="flex justify-between">
                  <span className="text-slate-600 dark:text-slate-400">Thời lượng</span>
                  <span className="font-semibold">{totalMinutes} phút</span>
                </div>
                <div className="flex justify-between border-t border-slate-100 pt-3 text-base dark:border-slate-800">
                  <span className="font-semibold">Tiền sân tạm tính</span>
                  <span className="font-bold text-emerald-600">{formatVnd(totalCourtPrice)}</span>
                </div>

                {!meetsMinimumDuration && (
                  <p className="rounded-lg bg-amber-50 p-2.5 text-xs text-amber-800 dark:bg-amber-950/40 dark:text-amber-300">
                    Mỗi đơn đặt sân cần tối thiểu <strong>60 phút</strong> liên tiếp. Vui lòng chọn
                    thêm slot liền kề.
                  </p>
                )}

                {!user ? (
                  <Link
                    to={`/login?redirect=${encodeURIComponent(`/courts/${court.id}?date=${selectedDate}`)}`}
                    className="mt-2 block w-full rounded-lg bg-emerald-600 px-4 py-2.5 text-center text-sm font-semibold text-white transition hover:bg-emerald-700"
                  >
                    Đăng nhập để đặt sân
                  </Link>
                ) : meetsMinimumDuration ? (
                  <Link
                    to={`/bookings/new?courtId=${encodeURIComponent(court.id)}&date=${encodeURIComponent(selectedDate)}&startTime=${encodeURIComponent(formatTimeShort(selectedSlots[0]?.startTime ?? ''))}&duration=${String(totalMinutes)}`}
                    className="mt-2 block w-full rounded-lg bg-emerald-600 px-4 py-2.5 text-center text-sm font-semibold text-white transition hover:bg-emerald-700"
                  >
                    Tiếp tục đặt sân ({totalMinutes} phút)
                  </Link>
                ) : (
                  <Button className="w-full" disabled>
                    Chọn tối thiểu 60 phút để đặt
                  </Button>
                )}
              </div>
            )}
          </div>

          <div className="rounded-2xl border border-slate-200 bg-white p-6 shadow-sm dark:border-slate-800 dark:bg-slate-900">
            <h2 className="text-base font-bold text-slate-900 dark:text-slate-100">
              Bảng giá theo khung giờ
            </h2>
            <ul className="mt-3 space-y-2 text-sm">
              {court.pricingRules.map((rule, index) => (
                <li
                  key={`${rule.dayType}-${rule.startTime}-${String(index)}`}
                  className="flex items-center justify-between border-b border-slate-100 pb-2 last:border-0 last:pb-0 dark:border-slate-800"
                >
                  <span className="text-slate-600 dark:text-slate-400">
                    {rule.dayType === 'Weekday' ? 'Thứ 2 – Thứ 6' : 'Cuối tuần'} (
                    {formatTimeShort(rule.startTime)}–{formatTimeShort(rule.endTime)})
                  </span>
                  <span className="font-semibold">{formatVnd(rule.pricePerHour)}/giờ</span>
                </li>
              ))}
            </ul>
          </div>

          <div className="rounded-2xl border border-slate-200 bg-white p-6 shadow-sm dark:border-slate-800 dark:bg-slate-900">
            <h2 className="text-base font-bold text-slate-900 dark:text-slate-100">
              Giờ mở cửa trong tuần
            </h2>
            <ul className="mt-3 space-y-1.5 text-sm">
              {court.operatingSchedules.map((schedule) => (
                <li
                  key={String(schedule.dayOfWeek)}
                  className="flex items-center justify-between text-slate-600 dark:text-slate-400"
                >
                  <span>
                    {DAY_OF_WEEK_LABELS[String(schedule.dayOfWeek)] ?? schedule.dayOfWeek}
                  </span>
                  <span className="font-medium text-slate-900 dark:text-slate-200">
                    {schedule.isClosed
                      ? 'Nghỉ'
                      : `${formatTimeShort(schedule.openTime)} – ${formatTimeShort(schedule.closeTime)}`}
                  </span>
                </li>
              ))}
            </ul>
          </div>

          {servicesQuery.data && servicesQuery.data.length > 0 && (
            <div className="rounded-2xl border border-slate-200 bg-white p-6 shadow-sm dark:border-slate-800 dark:bg-slate-900">
              <h2 className="text-base font-bold text-slate-900 dark:text-slate-100">
                Dịch vụ đi kèm tại sân
              </h2>
              <ul className="mt-3 space-y-2 text-sm">
                {servicesQuery.data.map((service) => (
                  <li key={service.id} className="flex items-center justify-between gap-2">
                    <span className="text-slate-700 dark:text-slate-300">
                      {service.name}{' '}
                      <span className="text-xs text-slate-500">({service.unitLabel})</span>
                    </span>
                    <span className="font-semibold">{formatVnd(service.unitPrice)}</span>
                  </li>
                ))}
              </ul>
            </div>
          )}
        </aside>
      </div>
    </div>
  );
}
