import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { Link, useNavigate, useParams, useSearchParams } from 'react-router-dom';
import { Button } from '../../../components/Button';
import { InputField } from '../../../components/InputField';
import {
  BookingStatusBadge,
  ChangeRequestStatusBadge,
  PaymentStatusBadge,
} from '../../../components/StatusBadge';
import {
  BOOKING_STATUS_LABELS,
  CHANGE_TYPE_LABELS,
  formatDateTimeVi,
  formatTimeShort,
  formatVnd,
  getTodayDateInputValue,
  PAYMENT_METHOD_LABELS,
  SPORT_TYPE_LABELS,
} from '../../../lib/format';
import { ApiError } from '../../../lib/http';
import {
  useBookingDetailQuery,
  useInitOnlinePaymentMutation,
  useRequestCancelBookingMutation,
  useRequestRescheduleBookingMutation,
} from '../api/useBookings';
import {
  cancelBookingSchema,
  rescheduleBookingSchema,
  type CancelBookingFormValues,
  type RescheduleBookingFormValues,
} from '../schemas/bookingSchemas';

export default function BookingDetailPage() {
  const { bookingId } = useParams<{ bookingId: string }>();
  const [searchParams] = useSearchParams();
  const navigate = useNavigate();

  const detailQuery = useBookingDetailQuery(bookingId);
  const initPaymentMutation = useInitOnlinePaymentMutation();
  const cancelMutation = useRequestCancelBookingMutation(bookingId ?? '');
  const rescheduleMutation = useRequestRescheduleBookingMutation(bookingId ?? '');

  const [activeAction, setActiveAction] = useState<'none' | 'cancel' | 'reschedule'>('none');
  const [feedback, setFeedback] = useState<{ type: 'success' | 'error'; text: string } | null>(
    null,
  );

  const cancelForm = useForm<CancelBookingFormValues>({
    resolver: zodResolver(cancelBookingSchema),
    defaultValues: { reason: '' },
  });

  const rescheduleForm = useForm<RescheduleBookingFormValues>({
    resolver: zodResolver(rescheduleBookingSchema),
    defaultValues: {
      targetDate: getTodayDateInputValue(),
      targetStartTime: '18:00',
      targetEndTime: '19:00',
      reason: '',
    },
  });

  const createdFlag = searchParams.get('created') === '1';
  const paymentFlag = searchParams.get('payment');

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
        : 'Không thể tải chi tiết đơn đặt sân.';

    return (
      <div
        role="alert"
        className="rounded-2xl border border-rose-200 bg-rose-50 p-6 text-rose-800 dark:border-rose-900 dark:bg-rose-950/40 dark:text-rose-200"
      >
        <p className="font-semibold">{message}</p>
        <div className="mt-4 flex gap-3">
          <Button variant="secondary" onClick={() => void detailQuery.refetch()}>
            Thử lại
          </Button>
          <Link to="/bookings" className="px-3 py-2 text-sm font-medium underline">
            Về lịch sử đặt sân
          </Link>
        </div>
      </div>
    );
  }

  const booking = detailQuery.data;
  const hasPendingChange = booking.changeRequests.some((r) => r.status === 'Pending');
  const canCancel =
    (booking.status === 'PendingConfirmation' ||
      booking.status === 'PendingPayment' ||
      booking.status === 'Confirmed') &&
    !hasPendingChange;
  const canReschedule =
    booking.status === 'Confirmed' && booking.rescheduleCount < 1 && !hasPendingChange;

  const handlePayNow = async () => {
    setFeedback(null);
    try {
      const res = await initPaymentMutation.mutateAsync(booking.id);
      await navigate(res.paymentUrl);
    } catch (error) {
      setFeedback({
        type: 'error',
        text: error instanceof ApiError ? error.message : 'Không thể mở cổng thanh toán.',
      });
    }
  };

  const onSubmitCancel = async (values: CancelBookingFormValues) => {
    setFeedback(null);
    try {
      const res = await cancelMutation.mutateAsync(values.reason);
      setActiveAction('none');
      cancelForm.reset();
      setFeedback({
        type: 'success',
        text: res.immediatelyCancelled
          ? 'Đơn đã được hủy ngay và giải phóng khung giờ.'
          : `Đã gửi yêu cầu hủy đơn (mức hoàn dự kiến ${String(res.refundPercent)}%). Nhân viên sẽ duyệt sớm.`,
      });
    } catch (error) {
      setFeedback({
        type: 'error',
        text: error instanceof ApiError ? error.message : 'Gửi yêu cầu hủy thất bại.',
      });
    }
  };

  const onSubmitReschedule = async (values: RescheduleBookingFormValues) => {
    setFeedback(null);
    try {
      await rescheduleMutation.mutateAsync(values);
      setActiveAction('none');
      rescheduleForm.reset();
      setFeedback({
        type: 'success',
        text: 'Đã gửi yêu cầu đổi lịch. Nhân viên sẽ kiểm tra và duyệt yêu cầu của bạn.',
      });
    } catch (error) {
      setFeedback({
        type: 'error',
        text: error instanceof ApiError ? error.message : 'Gửi yêu cầu đổi lịch thất bại.',
      });
    }
  };

  return (
    <div className="space-y-6">
      <div>
        <Link
          to="/bookings"
          className="text-sm font-medium text-emerald-700 hover:underline dark:text-emerald-400"
        >
          ← Quay lại lịch sử đặt sân
        </Link>
      </div>

      {createdFlag && (
        <div
          role="status"
          className="rounded-xl border border-emerald-200 bg-emerald-50 p-4 text-sm text-emerald-800 dark:border-emerald-900 dark:bg-emerald-950/40 dark:text-emerald-200"
        >
          Đặt sân thành công! Mã đơn của bạn là <strong>{booking.bookingCode}</strong>.
        </div>
      )}

      {paymentFlag === 'success' && (
        <div
          role="status"
          className="rounded-xl border border-emerald-200 bg-emerald-50 p-4 text-sm text-emerald-800 dark:border-emerald-900 dark:bg-emerald-950/40 dark:text-emerald-200"
        >
          Thanh toán Online thành công! Đơn <strong>{booking.bookingCode}</strong> đã được xác nhận.
        </div>
      )}

      {paymentFlag === 'failed' && (
        <div
          role="alert"
          className="rounded-xl border border-amber-200 bg-amber-50 p-4 text-sm text-amber-800 dark:border-amber-900 dark:bg-amber-950/40 dark:text-amber-200"
        >
          Giao dịch thanh toán chưa hoàn tất. Bạn vẫn có thể thanh toán lại trước khi hết hạn giữ
          chỗ 15 phút.
        </div>
      )}

      {feedback && (
        <div
          role={feedback.type === 'error' ? 'alert' : 'status'}
          className={
            feedback.type === 'error'
              ? 'rounded-xl border border-rose-200 bg-rose-50 p-4 text-sm text-rose-800 dark:border-rose-900 dark:bg-rose-950/40 dark:text-rose-200'
              : 'rounded-xl border border-emerald-200 bg-emerald-50 p-4 text-sm text-emerald-800 dark:border-emerald-900 dark:bg-emerald-950/40 dark:text-emerald-200'
          }
        >
          {feedback.text}
        </div>
      )}

      <section className="rounded-2xl border border-slate-200 bg-white p-6 shadow-sm dark:border-slate-800 dark:bg-slate-900">
        <div className="flex flex-wrap items-start justify-between gap-4">
          <div>
            <div className="flex flex-wrap items-center gap-2">
              <h1 className="font-mono text-2xl font-bold text-slate-900 dark:text-slate-100">
                {booking.bookingCode}
              </h1>
              <BookingStatusBadge status={booking.status} />
              {booking.paymentStatus && <PaymentStatusBadge status={booking.paymentStatus} />}
            </div>
            <p className="mt-2 text-base font-semibold text-slate-900 dark:text-slate-100">
              {booking.courtName} · {booking.venueName} ({SPORT_TYPE_LABELS[booking.sportType]})
            </p>
            <p className="text-sm text-slate-600 dark:text-slate-400">
              {booking.venueAddress} · Ngày {booking.slotDate} ({formatTimeShort(booking.startTime)}{' '}
              – {formatTimeShort(booking.endTime)})
            </p>
          </div>

          <div className="flex flex-wrap gap-2">
            {booking.status === 'PendingPayment' && (
              <Button isLoading={initPaymentMutation.isPending} onClick={() => void handlePayNow()}>
                Thanh toán Online ngay
              </Button>
            )}
            {canReschedule && (
              <Button
                variant="secondary"
                onClick={() => {
                  setActiveAction(activeAction === 'reschedule' ? 'none' : 'reschedule');
                }}
              >
                Đổi lịch (còn {1 - booking.rescheduleCount} lần)
              </Button>
            )}
            {canCancel && (
              <Button
                variant="danger"
                onClick={() => {
                  setActiveAction(activeAction === 'cancel' ? 'none' : 'cancel');
                }}
              >
                Yêu cầu hủy đơn
              </Button>
            )}
          </div>
        </div>

        {activeAction === 'cancel' && (
          <form
            onSubmit={(e) => {
              void cancelForm.handleSubmit(onSubmitCancel)(e);
            }}
            className="mt-6 space-y-4 rounded-xl border border-rose-200 bg-rose-50/50 p-4 dark:border-rose-900 dark:bg-rose-950/30"
          >
            <div className="text-xs text-slate-700 dark:text-slate-300">
              <strong>Chính sách hoàn tiền:</strong> Trước ≥ 24h: hoàn 100% · Từ 4–24h: hoàn 50% ·
              Dưới 4h: không hoàn tiền. Đơn chưa xác nhận sẽ được hủy ngay lập tức.
            </div>
            <InputField
              id="cancel-reason"
              label="Lý do hủy đơn"
              placeholder="Nhập lý do hủy sân..."
              error={cancelForm.formState.errors.reason?.message}
              {...cancelForm.register('reason')}
            />
            <div className="flex gap-2">
              <Button type="submit" variant="danger" isLoading={cancelMutation.isPending}>
                Xác nhận gửi yêu cầu hủy
              </Button>
              <Button
                type="button"
                variant="secondary"
                onClick={() => {
                  setActiveAction('none');
                }}
              >
                Đóng
              </Button>
            </div>
          </form>
        )}

        {activeAction === 'reschedule' && (
          <form
            onSubmit={(e) => {
              void rescheduleForm.handleSubmit(onSubmitReschedule)(e);
            }}
            className="mt-6 space-y-4 rounded-xl border border-slate-200 bg-slate-50 p-4 dark:border-slate-700 dark:bg-slate-950"
          >
            <p className="text-xs text-slate-600 dark:text-slate-400">
              Mỗi đơn đã xác nhận chỉ được đổi lịch miễn phí tối đa 1 lần trước giờ bắt đầu ≥ 24
              giờ.
            </p>
            <div className="grid gap-3 sm:grid-cols-3">
              <InputField
                id="resched-date"
                label="Ngày mới"
                type="date"
                error={rescheduleForm.formState.errors.targetDate?.message}
                {...rescheduleForm.register('targetDate')}
              />
              <InputField
                id="resched-start"
                label="Giờ bắt đầu"
                type="time"
                error={rescheduleForm.formState.errors.targetStartTime?.message}
                {...rescheduleForm.register('targetStartTime')}
              />
              <InputField
                id="resched-end"
                label="Giờ kết thúc"
                type="time"
                error={rescheduleForm.formState.errors.targetEndTime?.message}
                {...rescheduleForm.register('targetEndTime')}
              />
            </div>
            <InputField
              id="resched-reason"
              label="Lý do đổi lịch"
              placeholder="Ví dụ: Đội bận đột xuất..."
              error={rescheduleForm.formState.errors.reason?.message}
              {...rescheduleForm.register('reason')}
            />
            <div className="flex gap-2">
              <Button type="submit" isLoading={rescheduleMutation.isPending}>
                Gửi yêu cầu đổi lịch
              </Button>
              <Button
                type="button"
                variant="secondary"
                onClick={() => {
                  setActiveAction('none');
                }}
              >
                Đóng
              </Button>
            </div>
          </form>
        )}
      </section>

      <div className="grid gap-6 lg:grid-cols-2">
        <section className="rounded-2xl border border-slate-200 bg-white p-6 shadow-sm dark:border-slate-800 dark:bg-slate-900">
          <h2 className="text-lg font-bold text-slate-900 dark:text-slate-100">
            Chi tiết thanh toán &amp; Slot
          </h2>
          <dl className="mt-4 space-y-2 text-sm">
            <div className="flex justify-between">
              <dt className="text-slate-500">Phương thức</dt>
              <dd className="font-medium">{PAYMENT_METHOD_LABELS[booking.paymentMethod]}</dd>
            </div>
            <div className="flex justify-between">
              <dt className="text-slate-500">Tiền sân</dt>
              <dd>{formatVnd(booking.courtAmount)}</dd>
            </div>
            <div className="flex justify-between">
              <dt className="text-slate-500">Dịch vụ đi kèm</dt>
              <dd>{formatVnd(booking.servicesAmount)}</dd>
            </div>
            <div className="flex justify-between">
              <dt className="text-slate-500">
                Giảm giá {booking.promotionCodeSnapshot ? `(${booking.promotionCodeSnapshot})` : ''}
              </dt>
              <dd className="text-emerald-600">−{formatVnd(booking.discountAmount)}</dd>
            </div>
            <div className="flex justify-between border-t border-slate-100 pt-2 text-base font-bold dark:border-slate-800">
              <dt>Tổng cộng</dt>
              <dd className="text-emerald-600">{formatVnd(booking.totalAmount)}</dd>
            </div>
          </dl>

          {booking.serviceItems.length > 0 && (
            <div className="mt-5 border-t border-slate-100 pt-4 dark:border-slate-800">
              <h3 className="text-sm font-semibold">Dịch vụ đã chọn</h3>
              <ul className="mt-2 space-y-1 text-sm text-slate-600 dark:text-slate-400">
                {booking.serviceItems.map((item) => (
                  <li key={item.addOnServiceId} className="flex justify-between">
                    <span>
                      {item.serviceName} × {item.quantity} ({item.unitLabel})
                    </span>
                    <span>{formatVnd(item.unitPrice * item.quantity)}</span>
                  </li>
                ))}
              </ul>
            </div>
          )}

          {booking.note && (
            <p className="mt-4 rounded-lg bg-slate-50 p-3 text-sm text-slate-700 dark:bg-slate-950 dark:text-slate-300">
              <strong>Ghi chú:</strong> {booking.note}
            </p>
          )}
        </section>

        <section className="space-y-5 rounded-2xl border border-slate-200 bg-white p-6 shadow-sm dark:border-slate-800 dark:bg-slate-900">
          {booking.changeRequests.length > 0 && (
            <div>
              <h2 className="text-lg font-bold text-slate-900 dark:text-slate-100">
                Yêu cầu hủy / đổi lịch
              </h2>
              <ul className="mt-3 space-y-2.5">
                {booking.changeRequests.map((req) => (
                  <li
                    key={req.id}
                    className="rounded-xl border border-slate-200 p-3 text-sm dark:border-slate-700"
                  >
                    <div className="flex items-center justify-between gap-2">
                      <span className="font-semibold">{CHANGE_TYPE_LABELS[req.type]}</span>
                      <ChangeRequestStatusBadge status={req.status} />
                    </div>
                    {req.targetDate && req.targetStartTime && req.targetEndTime && (
                      <p className="mt-1 text-xs text-slate-600 dark:text-slate-400">
                        Đổi sang: {req.targetDate} ({formatTimeShort(req.targetStartTime)}–
                        {formatTimeShort(req.targetEndTime)})
                      </p>
                    )}
                    <p className="mt-1 text-xs text-slate-600 dark:text-slate-400">
                      Lý do: {req.reason}
                    </p>
                    {req.staffNote && (
                      <p className="mt-1 text-xs text-slate-500">
                        Ghi chú nhân viên: {req.staffNote}
                      </p>
                    )}
                  </li>
                ))}
              </ul>
            </div>
          )}

          <div>
            <h2 className="text-lg font-bold text-slate-900 dark:text-slate-100">
              Lịch sử trạng thái đơn
            </h2>
            <ol className="mt-3 space-y-2.5 border-l-2 border-slate-200 pl-4 dark:border-slate-700">
              {booking.statusHistories.map((history, idx) => (
                <li key={`${history.changedAtUtc}-${String(idx)}`} className="text-sm">
                  <p className="font-semibold text-slate-900 dark:text-slate-100">
                    {history.fromStatus
                      ? `${BOOKING_STATUS_LABELS[history.fromStatus]} → ${BOOKING_STATUS_LABELS[history.toStatus]}`
                      : BOOKING_STATUS_LABELS[history.toStatus]}
                  </p>
                  {history.note && (
                    <p className="text-xs text-slate-600 dark:text-slate-400">{history.note}</p>
                  )}
                  <p className="text-xs text-slate-400">{formatDateTimeVi(history.changedAtUtc)}</p>
                </li>
              ))}
            </ol>
          </div>
        </section>
      </div>
    </div>
  );
}
