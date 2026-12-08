import { formatTimeShort, formatVnd, SLOT_STATUS_LABELS } from '../../../lib/format';
import { cn } from '../../../lib/cn';
import type { CourtSlotDto, SlotAvailabilityStatus } from '../types';

interface SlotAvailabilityGridProps {
  slots: CourtSlotDto[];
  slotMinutes: number;
  selectedStarts: string[];
  onToggleSlot: (slotStart: string) => void;
}

const STATUS_STYLE: Record<SlotAvailabilityStatus, string> = {
  Available:
    'border-slate-300 bg-white text-slate-900 hover:border-emerald-500 hover:bg-emerald-50 dark:border-slate-700 dark:bg-slate-950 dark:text-slate-100 dark:hover:bg-emerald-950/40',
  Held: 'cursor-not-allowed border-amber-300 bg-amber-50 text-amber-800 dark:border-amber-800 dark:bg-amber-950/40 dark:text-amber-300',
  Booked:
    'cursor-not-allowed border-slate-200 bg-slate-100 text-slate-400 line-through dark:border-slate-800 dark:bg-slate-900 dark:text-slate-600',
  Maintenance:
    'cursor-not-allowed border-rose-200 bg-rose-50 text-rose-700 dark:border-rose-900 dark:bg-rose-950/40 dark:text-rose-300',
};

export function SlotAvailabilityGrid({
  slots,
  slotMinutes,
  selectedStarts,
  onToggleSlot,
}: SlotAvailabilityGridProps) {
  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center gap-3 text-xs">
        <span className="inline-flex items-center gap-1.5">
          <span className="h-3 w-3 rounded border border-emerald-600 bg-emerald-600" />
          Đang chọn
        </span>
        <span className="inline-flex items-center gap-1.5">
          <span className="h-3 w-3 rounded border border-slate-300 bg-white dark:border-slate-700 dark:bg-slate-950" />
          Trống
        </span>
        <span className="inline-flex items-center gap-1.5">
          <span className="h-3 w-3 rounded border border-amber-300 bg-amber-50 dark:border-amber-800 dark:bg-amber-950/40" />
          Đang giữ chỗ
        </span>
        <span className="inline-flex items-center gap-1.5">
          <span className="h-3 w-3 rounded border border-slate-200 bg-slate-100 dark:border-slate-800 dark:bg-slate-900" />
          Đã đặt
        </span>
        <span className="inline-flex items-center gap-1.5">
          <span className="h-3 w-3 rounded border border-rose-200 bg-rose-50 dark:border-rose-900 dark:bg-rose-950/40" />
          Bảo trì
        </span>
      </div>

      <p className="text-xs text-slate-500 dark:text-slate-400">
        Bước slot {slotMinutes} phút · Chọn các slot liên tiếp với tổng thời lượng tối thiểu 60
        phút.
      </p>

      <div
        role="group"
        aria-label="Lưới khung giờ trống"
        className="grid grid-cols-2 gap-2.5 sm:grid-cols-4 md:grid-cols-6"
      >
        {slots.map((slot) => {
          const isAvailable = slot.status === 'Available';
          const isSelected = selectedStarts.includes(slot.startTime);
          const labelRange = `${formatTimeShort(slot.startTime)}–${formatTimeShort(slot.endTime)}`;

          return (
            <button
              key={slot.startTime}
              type="button"
              disabled={!isAvailable}
              aria-pressed={isSelected}
              aria-label={`${labelRange}, ${SLOT_STATUS_LABELS[slot.status]}, ${formatVnd(slot.price)}`}
              onClick={() => {
                onToggleSlot(slot.startTime);
              }}
              className={cn(
                'flex flex-col items-start rounded-xl border px-3 py-2.5 text-left transition focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-emerald-600',
                isSelected
                  ? 'border-emerald-600 bg-emerald-600 text-white shadow-sm'
                  : STATUS_STYLE[slot.status],
              )}
            >
              <span className="text-sm font-bold">{labelRange}</span>
              <span className={cn('mt-0.5 text-xs', isSelected ? 'text-emerald-50' : 'opacity-80')}>
                {isAvailable ? formatVnd(slot.price) : SLOT_STATUS_LABELS[slot.status]}
              </span>
            </button>
          );
        })}
      </div>
    </div>
  );
}
