import { useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { Button } from '../../../components/Button';
import { BookingStatusBadge, PaymentStatusBadge } from '../../../components/StatusBadge';
import {
  BOOKING_STATUS_LABELS,
  formatTimeShort,
  formatTimeUntilExpiry,
  formatVnd,
  PAYMENT_METHOD_LABELS,
  SPORT_TYPE_LABELS,
} from '../../../lib/format';
import { ApiError } from '../../../lib/http';
import type { BookingStatus } from '../../../lib/types';
import { useInitOnlinePaymentMutation, useMyBookingsQuery } from '../api/useBookings';

const STATUS_FILTER_OPTIONS: BookingStatus[] = [
  'PendingConfirmation',
  'PendingPayment',
  'Confirmed',
  'CheckedIn',
  'Completed',
  'Cancelled',
  'Expired',
  'NoShow',
  'Rejected',
];

export default function MyBookingsPage() {
  const navigate = useNavigate();
  const [statusFilter, setStatusFilter] = useState<BookingStatus | ''>('');
  const [page, setPage] = useState(1);
  const [actionError, setActionError] = useState<string | null>(null);

  const bookingsQuery = useMyBookingsQuery({ status: statusFilter, page, pageSize: 10 });
  const initPaymentMutation = useInitOnlinePaymentMutation();

  const handlePayNow = async (bookingId: string) => {
    setActionError(null);
    try {
      const init = await initPaymentMutation.mutateAsync(bookingId);
      await navigate(init.paymentUrl);
    } catch (error) {
      setActionError(
        error instanceof ApiError ? error.message : 'Không thể khởi tạo thanh toán online.',
      );
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-900 dark:text-slate-100">
            Lịch sử đặt sân của tôi
          </h1>
          <p className="mt-1 text-sm text-slate-600 dark:text-slate-400">
            Theo dõi trạng thái đơn, thanh toán online hoặc gửi yêu cầu hủy / đổi lịch.
          </p>
        </div>

        <div className="flex items-center gap-2">
          <label htmlFor="my-bookings-status" className="text-xs font-semibold text-slate-500">
            Trạng thái
          </label>
          <select
            id="my-bookings-status"
            value={statusFilter}
            onChange={(e) => {
              setStatusFilter(e.target.value as BookingStatus | '');
              setPage(1);
            }}
            className="rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm text-slate-900 dark:border-slate-700 dark:bg-slate-900 dark:text-slate-100"
          >
            <option value="">Tất cả trạng thái</option>
            {STATUS_FILTER_OPTIONS.map((status) => (
              <option key={status} value={status}>
                {BOOKING_STATUS_LABELS[status]}
              </option>
            ))}
          </select>
        </div>
      </div>

      {actionError && (
        <div
          role="alert"
          className="rounded-xl border border-rose-200 bg-rose-50 p-4 text-sm text-rose-800 dark:border-rose-900 dark:bg-rose-950/40 dark:text-rose-200"
        >
          {actionError}
        </div>
      )}

      {bookingsQuery.isLoading ? (
        <div className="space-y-3" aria-busy="true">
          {Array.from({ length: 4 }).map((_, index) => (
            <div
              key={index}
              className="h-28 animate-pulse rounded-2xl bg-slate-100 dark:bg-slate-900"
            />
          ))}
        </div>
      ) : bookingsQuery.isError ? (
        <div
          role="alert"
          className="rounded-2xl border border-rose-200 bg-rose-50 p-6 text-rose-800 dark:border-rose-900 dark:bg-rose-950/40 dark:text-rose-200"
        >
          <p className="font-semibold">Không thể tải lịch sử đặt sân.</p>
          <Button variant="secondary" className="mt-3" onClick={() => void bookingsQuery.refetch()}>
            Thử lại
          </Button>
        </div>
      ) : !bookingsQuery.data || bookingsQuery.data.items.length === 0 ? (
        <div className="rounded-2xl border border-dashed border-slate-300 bg-white p-10 text-center dark:border-slate-700 dark:bg-slate-900">
          <p className="text-base font-semibold text-slate-800 dark:text-slate-200">
            Bạn chưa có đơn đặt sân nào
          </p>
          <p className="mt-1 text-sm text-slate-500">
            Khám phá các cụm sân thể thao đang mở lịch trống và đặt ngay hôm nay.
          </p>
          <Link
            to="/"
            className="mt-4 inline-block rounded-lg bg-emerald-600 px-4 py-2 text-sm font-semibold text-white hover:bg-emerald-700"
          >
            Tìm sân ngay
          </Link>
        </div>
      ) : (
        <div className="space-y-4">
          {bookingsQuery.data.items.map((booking) => {
            const expiryText =
              booking.status === 'PendingPayment'
                ? formatTimeUntilExpiry(booking.paymentExpiresAtUtc)
                : null;

            return (
              <article
                key={booking.id}
                className="flex flex-col justify-between gap-4 rounded-2xl border border-slate-200 bg-white p-5 shadow-sm sm:flex-row sm:items-center dark:border-slate-800 dark:bg-slate-900"
              >
                <div className="space-y-1.5">
                  <div className="flex flex-wrap items-center gap-2">
                    <span className="font-mono text-sm font-bold text-slate-900 dark:text-slate-100">
                      {booking.bookingCode}
                    </span>
                    <BookingStatusBadge status={booking.status} />
                    {booking.paymentStatus && <PaymentStatusBadge status={booking.paymentStatus} />}
                    {booking.hasPendingChangeRequest && (
                      <span className="rounded-full bg-purple-50 px-2.5 py-0.5 text-xs font-semibold text-purple-700 dark:bg-purple-950/60 dark:text-purple-300">
                        Đang chờ duyệt hủy/đổi
                      </span>
                    )}
                  </div>

                  <p className="text-base font-semibold text-slate-900 dark:text-slate-100">
                    {booking.courtName} · {booking.venueName} (
                    {SPORT_TYPE_LABELS[booking.sportType]})
                  </p>
                  <p className="text-sm text-slate-600 dark:text-slate-400">
                    Ngày {booking.slotDate} · {formatTimeShort(booking.startTime)} –{' '}
                    {formatTimeShort(booking.endTime)} ·{' '}
                    {PAYMENT_METHOD_LABELS[booking.paymentMethod]}
                  </p>
                  {expiryText && (
                    <p className="text-xs font-semibold text-amber-700 dark:text-amber-300">
                      Thời gian giữ chỗ còn lại: {expiryText}
                    </p>
                  )}
                </div>

                <div className="flex flex-wrap items-center gap-3 sm:flex-col sm:items-end">
                  <span className="text-lg font-bold text-emerald-600">
                    {formatVnd(booking.totalAmount)}
                  </span>
                  <div className="flex flex-wrap gap-2">
                    {booking.status === 'PendingPayment' && (
                      <Button
                        isLoading={initPaymentMutation.isPending}
                        onClick={() => {
                          void handlePayNow(booking.id);
                        }}
                      >
                        Thanh toán ngay
                      </Button>
                    )}
                    <Link
                      to={`/bookings/${booking.id}`}
                      className="inline-flex items-center rounded-lg border border-slate-300 px-3.5 py-2 text-sm font-semibold text-slate-700 hover:bg-slate-50 dark:border-slate-700 dark:text-slate-200 dark:hover:bg-slate-800"
                    >
                      Chi tiết
                    </Link>
                  </div>
                </div>
              </article>
            );
          })}

          {bookingsQuery.data.totalPages > 1 && (
            <div className="flex items-center justify-between pt-2">
              <Button
                variant="secondary"
                disabled={page <= 1}
                onClick={() => {
                  setPage((p) => Math.max(1, p - 1));
                }}
              >
                Trang trước
              </Button>
              <span className="text-sm text-slate-600 dark:text-slate-400">
                Trang {bookingsQuery.data.page} / {bookingsQuery.data.totalPages}
              </span>
              <Button
                variant="secondary"
                disabled={page >= bookingsQuery.data.totalPages}
                onClick={() => {
                  setPage((p) => p + 1);
                }}
              >
                Trang sau
              </Button>
            </div>
          )}
        </div>
      )}
    </div>
  );
}
