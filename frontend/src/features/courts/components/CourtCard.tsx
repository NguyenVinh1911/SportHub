import { Link } from 'react-router-dom';
import { formatVnd, SPORT_TYPE_LABELS } from '../../../lib/format';
import type { CourtSummaryDto } from '../types';

interface CourtCardProps {
  court: CourtSummaryDto;
  selectedDate?: string;
}

export function CourtCard({ court, selectedDate }: CourtCardProps) {
  const detailPath = selectedDate
    ? `/courts/${court.id}?date=${encodeURIComponent(selectedDate)}`
    : `/courts/${court.id}`;

  const priceDisplay =
    court.minPricePerHour === court.maxPricePerHour
      ? `${formatVnd(court.minPricePerHour)}/giờ`
      : `${formatVnd(court.minPricePerHour)} – ${formatVnd(court.maxPricePerHour)}/giờ`;

  const isAvailable = court.status === 'Available';

  return (
    <article className="flex flex-col justify-between rounded-2xl border border-slate-200 bg-white p-5 shadow-sm transition hover:border-emerald-400 dark:border-slate-800 dark:bg-slate-900">
      <div>
        <div className="flex flex-wrap items-center justify-between gap-2">
          <span className="inline-flex rounded-full bg-emerald-50 px-2.5 py-1 text-xs font-semibold text-emerald-700 dark:bg-emerald-950/60 dark:text-emerald-300">
            {SPORT_TYPE_LABELS[court.sportType]}
          </span>
          <span
            className={
              isAvailable
                ? 'inline-flex rounded-full bg-slate-100 px-2.5 py-1 text-xs font-medium text-slate-700 dark:bg-slate-800 dark:text-slate-300'
                : 'inline-flex rounded-full bg-amber-100 px-2.5 py-1 text-xs font-semibold text-amber-800 dark:bg-amber-950/60 dark:text-amber-300'
            }
          >
            {isAvailable ? `Bước ${String(court.slotMinutes)} phút` : 'Đang bảo trì'}
          </span>
        </div>

        <h3 className="mt-3 text-lg font-bold text-slate-900 dark:text-slate-100">{court.name}</h3>
        <p className="mt-0.5 text-sm font-medium text-emerald-700 dark:text-emerald-400">
          {court.venueName} · {court.district}
        </p>
        <p className="mt-1 text-xs text-slate-500 dark:text-slate-400">{court.venueAddress}</p>

        {court.description && (
          <p className="mt-3 line-clamp-2 text-sm text-slate-600 dark:text-slate-300">
            {court.description}
          </p>
        )}
      </div>

      <div className="mt-5 flex items-center justify-between gap-3 border-t border-slate-100 pt-4 dark:border-slate-800">
        <div>
          <span className="block text-[11px] font-medium text-slate-500 uppercase dark:text-slate-400">
            Đơn giá tham khảo
          </span>
          <span className="text-sm font-bold text-slate-900 dark:text-slate-100">
            {priceDisplay}
          </span>
        </div>

        <Link
          to={detailPath}
          className="rounded-lg bg-emerald-600 px-3.5 py-2 text-xs font-semibold text-white transition hover:bg-emerald-700 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-emerald-600"
        >
          Xem lịch &amp; Đặt sân
        </Link>
      </div>
    </article>
  );
}
