import { useState } from 'react';
import { Link } from 'react-router-dom';
import { Button } from '../../../components/Button';
import { ApiError } from '../../../lib/http';
import { useCurrentUserQuery } from '../../auth/api/useAuth';
import { useCourtsQuery, useDistrictsQuery } from '../api/useCourts';
import { CourtCard } from '../components/CourtCard';
import { CourtFilters } from '../components/CourtFilters';
import type { CourtSearchParams } from '../types';

const INITIAL_FILTERS: CourtSearchParams = {
  page: 1,
  pageSize: 9,
};

export default function HomePage() {
  const { data: user, isLoading: isAuthLoading } = useCurrentUserQuery();
  const [filters, setFilters] = useState<CourtSearchParams>(INITIAL_FILTERS);

  const districtsQuery = useDistrictsQuery();
  const courtsQuery = useCourtsQuery(filters);

  const courtsData = courtsQuery.data;
  const errorMessage =
    courtsQuery.error instanceof ApiError
      ? courtsQuery.error.message
      : 'Không thể tải danh sách sân lúc này.';

  return (
    <div className="space-y-8">
      <section className="rounded-2xl bg-gradient-to-br from-emerald-600 to-teal-700 p-6 text-white shadow-sm sm:p-8">
        <span className="inline-block rounded-full bg-white/15 px-3 py-1 text-xs font-semibold tracking-wide uppercase">
          SportHub · Đặt sân thể thao trực tuyến
        </span>
        <h1 className="mt-3 text-2xl font-bold tracking-tight sm:text-4xl">
          Tìm sân nhanh, đặt lịch chuẩn không trùng giờ
        </h1>
        <p className="mt-2 max-w-2xl text-sm text-emerald-50 sm:text-base">
          Hỗ trợ sân bóng đá, sân cầu lông và sân bóng chuyền. Thanh toán trực tiếp tại sân (COD)
          mặc định hoặc thanh toán online linh hoạt kèm dịch vụ đi kèm.
        </p>

        <div className="mt-5 flex flex-wrap gap-3">
          {isAuthLoading ? (
            <span className="rounded-lg bg-white/15 px-4 py-2 text-sm">Đang kiểm tra phiên...</span>
          ) : user ? (
            <div className="rounded-xl bg-white/15 px-4 py-2.5 text-sm">
              Xin chào <strong>{user.fullName}</strong> ({user.roles.join(', ')}) — Chọn sân và
              khung giờ trống bên dưới.
            </div>
          ) : (
            <>
              <Link
                to="/register"
                className="rounded-lg bg-white px-4 py-2 text-sm font-semibold text-emerald-700 transition hover:bg-emerald-50"
              >
                Tạo tài khoản đặt sân
              </Link>
              <Link
                to="/login"
                className="rounded-lg border border-white/40 px-4 py-2 text-sm font-semibold text-white transition hover:bg-white/10"
              >
                Đăng nhập
              </Link>
            </>
          )}
        </div>
      </section>

      <CourtFilters
        filters={filters}
        districts={districtsQuery.data ?? []}
        onChange={setFilters}
        onReset={() => {
          setFilters(INITIAL_FILTERS);
        }}
      />

      <section aria-label="Danh sách sân thể thao" className="space-y-4">
        <div className="flex flex-wrap items-center justify-between gap-2">
          <h2 className="text-xl font-bold text-slate-900 dark:text-slate-100">
            Danh sách sân đang mở đặt
          </h2>
          {courtsData && (
            <span className="text-sm text-slate-600 dark:text-slate-400">
              Tìm thấy <strong>{courtsData.totalCount}</strong> sân phù hợp
            </span>
          )}
        </div>

        {courtsQuery.isLoading ? (
          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3" aria-busy="true">
            {Array.from({ length: 6 }).map((_, index) => (
              <div
                key={index}
                className="h-56 animate-pulse rounded-2xl border border-slate-200 bg-slate-100 dark:border-slate-800 dark:bg-slate-900"
              />
            ))}
          </div>
        ) : courtsQuery.isError ? (
          <div
            role="alert"
            className="flex flex-col items-start gap-3 rounded-2xl border border-rose-200 bg-rose-50 p-6 text-rose-800 dark:border-rose-900 dark:bg-rose-950/40 dark:text-rose-200"
          >
            <p className="text-sm font-medium">{errorMessage}</p>
            <Button
              variant="secondary"
              onClick={() => {
                void courtsQuery.refetch();
              }}
            >
              Thử lại
            </Button>
          </div>
        ) : !courtsData || courtsData.items.length === 0 ? (
          <div className="rounded-2xl border border-dashed border-slate-300 bg-white p-8 text-center dark:border-slate-700 dark:bg-slate-900">
            <h3 className="text-base font-bold text-slate-900 dark:text-slate-100">
              Không tìm thấy sân phù hợp
            </h3>
            <p className="mt-1 text-sm text-slate-600 dark:text-slate-400">
              Thử đổi khu vực, chọn môn thể thao khác hoặc xóa bớt bộ lọc khung giờ.
            </p>
            <div className="mt-4">
              <Button
                variant="secondary"
                onClick={() => {
                  setFilters(INITIAL_FILTERS);
                }}
              >
                Xem tất cả sân
              </Button>
            </div>
          </div>
        ) : (
          <>
            <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
              {courtsData.items.map((court) => (
                <CourtCard key={court.id} court={court} selectedDate={filters.date} />
              ))}
            </div>

            {courtsData.totalPages > 1 && (
              <div className="flex items-center justify-between border-t border-slate-200 pt-4 dark:border-slate-800">
                <span className="text-sm text-slate-600 dark:text-slate-400">
                  Trang {courtsData.page} / {courtsData.totalPages}
                </span>
                <div className="flex gap-2">
                  <Button
                    variant="secondary"
                    disabled={courtsData.page <= 1}
                    onClick={() => {
                      setFilters((prev) => ({ ...prev, page: Math.max(1, (prev.page ?? 1) - 1) }));
                    }}
                  >
                    Trang trước
                  </Button>
                  <Button
                    variant="secondary"
                    disabled={courtsData.page >= courtsData.totalPages}
                    onClick={() => {
                      setFilters((prev) => ({ ...prev, page: (prev.page ?? 1) + 1 }));
                    }}
                  >
                    Trang sau
                  </Button>
                </div>
              </div>
            )}
          </>
        )}
      </section>
    </div>
  );
}
