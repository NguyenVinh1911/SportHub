import { useId } from 'react';
import { Button } from '../../../components/Button';
import { SPORT_TYPE_LABELS } from '../../../lib/format';
import type { CourtSearchParams, SportType } from '../types';

const SPORT_OPTIONS: { value: SportType | ''; label: string }[] = [
  { value: '', label: 'Tất cả môn' },
  { value: 'Football5', label: SPORT_TYPE_LABELS.Football5 },
  { value: 'Football7', label: SPORT_TYPE_LABELS.Football7 },
  { value: 'Football11', label: SPORT_TYPE_LABELS.Football11 },
  { value: 'Badminton', label: SPORT_TYPE_LABELS.Badminton },
  { value: 'Volleyball', label: SPORT_TYPE_LABELS.Volleyball },
];

const TIME_OPTIONS = Array.from({ length: 33 }, (_, index) => {
  const totalMinutes = 6 * 60 + index * 30;
  const hours = String(Math.floor(totalMinutes / 60)).padStart(2, '0');
  const minutes = String(totalMinutes % 60).padStart(2, '0');
  return `${hours}:${minutes}`;
});

interface CourtFiltersProps {
  filters: CourtSearchParams;
  districts: string[];
  onChange: (next: CourtSearchParams) => void;
  onReset: () => void;
}

export function CourtFilters({ filters, districts, onChange, onReset }: CourtFiltersProps) {
  const searchId = useId();
  const districtId = useId();
  const dateId = useId();
  const fromTimeId = useId();
  const toTimeId = useId();

  const updateFilter = <K extends keyof CourtSearchParams>(key: K, value: CourtSearchParams[K]) => {
    onChange({
      ...filters,
      [key]: value,
      page: 1,
    });
  };

  return (
    <section
      aria-label="Bộ lọc tìm kiếm sân"
      className="rounded-2xl border border-slate-200 bg-white p-4 shadow-sm sm:p-5 dark:border-slate-800 dark:bg-slate-900"
    >
      <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-5">
        <div className="lg:col-span-2">
          <label
            htmlFor={searchId}
            className="mb-1.5 block text-xs font-semibold tracking-wide text-slate-700 uppercase dark:text-slate-300"
          >
            Tìm tên sân hoặc cụm sân
          </label>
          <input
            id={searchId}
            type="search"
            value={filters.search ?? ''}
            onChange={(e) => {
              updateFilter('search', e.target.value || undefined);
            }}
            placeholder="Ví dụ: Sân 7A, Thành Thái..."
            className="w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm text-slate-900 placeholder:text-slate-400 focus:border-emerald-600 focus:outline-none dark:border-slate-700 dark:bg-slate-950 dark:text-slate-100"
          />
        </div>

        <div>
          <label
            htmlFor={districtId}
            className="mb-1.5 block text-xs font-semibold tracking-wide text-slate-700 uppercase dark:text-slate-300"
          >
            Khu vực
          </label>
          <select
            id={districtId}
            value={filters.district ?? ''}
            onChange={(e) => {
              updateFilter('district', e.target.value || undefined);
            }}
            className="w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm text-slate-900 focus:border-emerald-600 focus:outline-none dark:border-slate-700 dark:bg-slate-950 dark:text-slate-100"
          >
            <option value="">Tất cả khu vực</option>
            {districts.map((district) => (
              <option key={district} value={district}>
                {district}
              </option>
            ))}
          </select>
        </div>

        <div>
          <label
            htmlFor={dateId}
            className="mb-1.5 block text-xs font-semibold tracking-wide text-slate-700 uppercase dark:text-slate-300"
          >
            Ngày chơi
          </label>
          <input
            id={dateId}
            type="date"
            value={filters.date ?? ''}
            onChange={(e) => {
              updateFilter('date', e.target.value || undefined);
            }}
            className="w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm text-slate-900 focus:border-emerald-600 focus:outline-none dark:border-slate-700 dark:bg-slate-950 dark:text-slate-100"
          />
        </div>

        <div className="grid grid-cols-2 gap-2">
          <div>
            <label
              htmlFor={fromTimeId}
              className="mb-1.5 block text-xs font-semibold tracking-wide text-slate-700 uppercase dark:text-slate-300"
            >
              Từ giờ
            </label>
            <select
              id={fromTimeId}
              value={filters.fromTime ?? ''}
              onChange={(e) => {
                updateFilter('fromTime', e.target.value || undefined);
              }}
              className="w-full rounded-lg border border-slate-300 bg-white px-2.5 py-2 text-sm text-slate-900 focus:border-emerald-600 focus:outline-none dark:border-slate-700 dark:bg-slate-950 dark:text-slate-100"
            >
              <option value="">Bất kỳ</option>
              {TIME_OPTIONS.slice(0, -1).map((t) => (
                <option key={t} value={t}>
                  {t}
                </option>
              ))}
            </select>
          </div>

          <div>
            <label
              htmlFor={toTimeId}
              className="mb-1.5 block text-xs font-semibold tracking-wide text-slate-700 uppercase dark:text-slate-300"
            >
              Đến giờ
            </label>
            <select
              id={toTimeId}
              value={filters.toTime ?? ''}
              onChange={(e) => {
                updateFilter('toTime', e.target.value || undefined);
              }}
              className="w-full rounded-lg border border-slate-300 bg-white px-2.5 py-2 text-sm text-slate-900 focus:border-emerald-600 focus:outline-none dark:border-slate-700 dark:bg-slate-950 dark:text-slate-100"
            >
              <option value="">Bất kỳ</option>
              {TIME_OPTIONS.slice(1).map((t) => (
                <option key={t} value={t}>
                  {t}
                </option>
              ))}
            </select>
          </div>
        </div>
      </div>

      <div className="mt-4 flex flex-wrap items-center justify-between gap-3 border-t border-slate-100 pt-4 dark:border-slate-800">
        <div className="flex flex-wrap gap-2" role="group" aria-label="Lọc theo môn thể thao">
          {SPORT_OPTIONS.map((option) => {
            const active = (filters.sportType ?? '') === option.value;
            return (
              <button
                key={option.value || 'all'}
                type="button"
                aria-pressed={active}
                onClick={() => {
                  updateFilter('sportType', option.value === '' ? undefined : option.value);
                }}
                className={
                  active
                    ? 'rounded-full bg-emerald-600 px-3.5 py-1.5 text-xs font-semibold text-white transition'
                    : 'rounded-full border border-slate-300 bg-white px-3.5 py-1.5 text-xs font-medium text-slate-700 transition hover:bg-slate-50 dark:border-slate-700 dark:bg-slate-950 dark:text-slate-300 dark:hover:bg-slate-800'
                }
              >
                {option.label}
              </button>
            );
          })}
        </div>

        <Button variant="ghost" onClick={onReset} className="px-3 py-1.5 text-xs">
          Xóa bộ lọc
        </Button>
      </div>
    </section>
  );
}
