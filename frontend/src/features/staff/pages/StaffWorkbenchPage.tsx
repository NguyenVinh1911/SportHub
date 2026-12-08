import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { Button } from '../../../components/Button';
import { InputField } from '../../../components/InputField';
import {
  BookingStatusBadge,
  CourtStatusBadge,
  PaymentStatusBadge,
} from '../../../components/StatusBadge';
import {
  CHANGE_TYPE_LABELS,
  formatTimeShort,
  formatVnd,
  PAYMENT_METHOD_LABELS,
  SPORT_TYPE_LABELS,
} from '../../../lib/format';
import { ApiError } from '../../../lib/http';
import type { BookingStatus, CourtStatus } from '../../../lib/types';
import {
  useStaffBookingActionMutation,
  useStaffBookingsQuery,
  useStaffCourtsQuery,
} from '../api/useStaff';
import { maintenanceBlockSchema, type MaintenanceBlockFormValues } from '../schemas/staffSchemas';
import type { AffectedBookingDto } from '../types';

type WorkbenchTab = 'pending' | 'confirmed' | 'changes' | 'all' | 'maintenance';

export default function StaffWorkbenchPage() {
  const [tab, setTab] = useState<WorkbenchTab>('pending');
  const [dateFilter, setDateFilter] = useState('');
  const [searchFilter, setSearchFilter] = useState('');
  const [page, setPage] = useState(1);

  const [rejectingId, setRejectingId] = useState<string | null>(null);
  const [rejectReason, setRejectReason] = useState('');
  const [changeNote, setChangeNote] = useState<Record<string, string>>({});
  const [exceptionRefundMap, setExceptionRefundMap] = useState<Record<string, boolean>>({});
  const [feedback, setFeedback] = useState<{ type: 'success' | 'error'; text: string } | null>(
    null,
  );
  const [affectedBookings, setAffectedBookings] = useState<AffectedBookingDto[]>([]);

  const queryParams = {
    status: (tab === 'pending' ? 'PendingConfirmation' : tab === 'confirmed' ? 'Confirmed' : '') as
      BookingStatus | '',
    date: dateFilter || undefined,
    search: searchFilter.trim() || undefined,
    onlyPendingChanges: tab === 'changes',
    page,
    pageSize: 15,
  };

  const bookingsQuery = useStaffBookingsQuery(queryParams);
  const courtsQuery = useStaffCourtsQuery();
  const actions = useStaffBookingActionMutation();

  const maintenanceForm = useForm<MaintenanceBlockFormValues>({
    resolver: zodResolver(maintenanceBlockSchema),
    defaultValues: {
      courtId: '',
      startLocal: '',
      endLocal: '',
      reason: '',
      autoCancelAffectedBookings: false,
    },
  });

  const runAction = async (fn: () => Promise<void>, successMessage: string) => {
    setFeedback(null);
    try {
      await fn();
      setFeedback({ type: 'success', text: successMessage });
    } catch (error) {
      setFeedback({
        type: 'error',
        text: error instanceof ApiError ? error.message : 'Thao tác thất bại.',
      });
    }
  };

  const onSubmitMaintenanceBlock = async (values: MaintenanceBlockFormValues) => {
    setFeedback(null);
    try {
      const res = await actions.maintenanceBlockMutation.mutateAsync({
        courtId: values.courtId,
        startAtUtc: new Date(values.startLocal).toISOString(),
        endAtUtc: new Date(values.endLocal).toISOString(),
        reason: values.reason,
        autoCancelAffectedBookings: values.autoCancelAffectedBookings,
      });
      setAffectedBookings(res.affectedBookings);
      maintenanceForm.reset({
        courtId: values.courtId,
        startLocal: '',
        endLocal: '',
        reason: '',
        autoCancelAffectedBookings: false,
      });
      setFeedback({
        type: 'success',
        text:
          res.affectedBookings.length > 0
            ? `Đã khóa bảo trì. Có ${String(res.affectedBookings.length)} đơn bị ảnh hưởng.`
            : 'Đã tạo lịch khóa bảo trì thành công.',
      });
    } catch (error) {
      setFeedback({
        type: 'error',
        text: error instanceof ApiError ? error.message : 'Không thể tạo lịch bảo trì.',
      });
    }
  };

  const handleToggleCourtStatus = async (courtId: string, nextStatus: CourtStatus) => {
    setFeedback(null);
    try {
      const res = await actions.courtStatusMutation.mutateAsync({ courtId, status: nextStatus });
      setAffectedBookings(res.affectedBookings);
      setFeedback({
        type: 'success',
        text:
          nextStatus === 'Maintenance'
            ? `Đã chuyển sân sang trạng thái Bảo trì (${String(res.affectedBookings.length)} đơn bị ảnh hưởng).`
            : 'Đã mở lại hoạt động cho sân.',
      });
    } catch (error) {
      setFeedback({
        type: 'error',
        text: error instanceof ApiError ? error.message : 'Không thể đổi trạng thái sân.',
      });
    }
  };

  const tabs: Array<{ key: WorkbenchTab; label: string }> = [
    { key: 'pending', label: 'Chờ duyệt COD' },
    { key: 'confirmed', label: 'Đã xác nhận' },
    { key: 'changes', label: 'Yêu cầu hủy / đổi' },
    { key: 'all', label: 'Tất cả đơn' },
    { key: 'maintenance', label: 'Trạng thái & Bảo trì sân' },
  ];

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-bold text-slate-900 dark:text-slate-100">
          Quầy vận hành Nhân viên
        </h1>
        <p className="mt-1 text-sm text-slate-600 dark:text-slate-400">
          Xử lý đơn COD, check-in, hoàn tất thu tiền, duyệt hủy/đổi lịch và khóa bảo trì sân.
        </p>
      </div>

      <div className="flex flex-wrap gap-2 border-b border-slate-200 pb-3 dark:border-slate-800">
        {tabs.map((item) => (
          <button
            key={item.key}
            type="button"
            onClick={() => {
              setTab(item.key);
              setPage(1);
            }}
            className={
              tab === item.key
                ? 'rounded-lg bg-emerald-600 px-3.5 py-2 text-sm font-semibold text-white'
                : 'rounded-lg bg-slate-100 px-3.5 py-2 text-sm font-medium text-slate-700 hover:bg-slate-200 dark:bg-slate-800 dark:text-slate-200 dark:hover:bg-slate-700'
            }
          >
            {item.label}
          </button>
        ))}
      </div>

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

      {tab === 'maintenance' ? (
        <div className="grid gap-6 lg:grid-cols-2">
          <section className="space-y-4 rounded-2xl border border-slate-200 bg-white p-6 shadow-sm dark:border-slate-800 dark:bg-slate-900">
            <h2 className="text-lg font-bold">Trạng thái hoạt động từng sân</h2>
            {courtsQuery.isLoading ? (
              <div className="h-32 animate-pulse rounded-xl bg-slate-100 dark:bg-slate-800" />
            ) : courtsQuery.isError ? (
              <p className="text-sm text-rose-600">Không tải được danh sách sân.</p>
            ) : !courtsQuery.data || courtsQuery.data.length === 0 ? (
              <p className="text-sm text-slate-500">Chưa có sân nào.</p>
            ) : (
              <ul className="divide-y divide-slate-100 dark:divide-slate-800">
                {courtsQuery.data.map((court) => (
                  <li
                    key={court.id}
                    className="flex flex-wrap items-center justify-between gap-3 py-3 first:pt-0 last:pb-0"
                  >
                    <div>
                      <p className="font-semibold">
                        {court.name} · {court.venueName}
                      </p>
                      <div className="mt-1 flex items-center gap-2">
                        <span className="text-xs text-slate-500">
                          {SPORT_TYPE_LABELS[court.sportType]}
                        </span>
                        <CourtStatusBadge status={court.status} />
                      </div>
                    </div>
                    <Button
                      variant={court.status === 'Available' ? 'secondary' : 'primary'}
                      isLoading={actions.courtStatusMutation.isPending}
                      onClick={() => {
                        void handleToggleCourtStatus(
                          court.id,
                          court.status === 'Available' ? 'Maintenance' : 'Available',
                        );
                      }}
                    >
                      {court.status === 'Available' ? 'Bật bảo trì' : 'Mở lại sân'}
                    </Button>
                  </li>
                ))}
              </ul>
            )}
          </section>

          <section className="space-y-4 rounded-2xl border border-slate-200 bg-white p-6 shadow-sm dark:border-slate-800 dark:bg-slate-900">
            <h2 className="text-lg font-bold">Khóa khung giờ bảo trì</h2>
            <form
              onSubmit={(e) => {
                void maintenanceForm.handleSubmit(onSubmitMaintenanceBlock)(e);
              }}
              className="space-y-4"
            >
              <div className="space-y-1.5">
                <label htmlFor="maint-court" className="block text-sm font-medium">
                  Chọn sân
                </label>
                <select
                  id="maint-court"
                  className="w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm dark:border-slate-700 dark:bg-slate-950"
                  {...maintenanceForm.register('courtId')}
                >
                  <option value="">-- Chọn sân thể thao --</option>
                  {(courtsQuery.data ?? []).map((c) => (
                    <option key={c.id} value={c.id}>
                      {c.name} ({c.venueName})
                    </option>
                  ))}
                </select>
                {maintenanceForm.formState.errors.courtId?.message && (
                  <p className="text-xs text-rose-600">
                    {maintenanceForm.formState.errors.courtId.message}
                  </p>
                )}
              </div>

              <div className="grid gap-3 sm:grid-cols-2">
                <InputField
                  id="maint-start"
                  label="Từ thời điểm"
                  type="datetime-local"
                  error={maintenanceForm.formState.errors.startLocal?.message}
                  {...maintenanceForm.register('startLocal')}
                />
                <InputField
                  id="maint-end"
                  label="Đến thời điểm"
                  type="datetime-local"
                  error={maintenanceForm.formState.errors.endLocal?.message}
                  {...maintenanceForm.register('endLocal')}
                />
              </div>

              <InputField
                id="maint-reason"
                label="Lý do bảo trì"
                placeholder="Ví dụ: Thay đèn LED / Sửa mặt cỏ / Mưa lớn"
                error={maintenanceForm.formState.errors.reason?.message}
                {...maintenanceForm.register('reason')}
              />

              <label className="flex items-center gap-2 text-sm">
                <input
                  type="checkbox"
                  className="accent-emerald-600"
                  {...maintenanceForm.register('autoCancelAffectedBookings')}
                />
                <span>Tự động hủy ngoại lệ &amp; hoàn 100% các đơn bị trùng giờ bảo trì</span>
              </label>

              <Button type="submit" isLoading={actions.maintenanceBlockMutation.isPending}>
                Khóa bảo trì &amp; Kiểm tra đơn ảnh hưởng
              </Button>
            </form>

            {affectedBookings.length > 0 && (
              <div className="rounded-xl border border-amber-200 bg-amber-50 p-4 dark:border-amber-900 dark:bg-amber-950/40">
                <h3 className="text-sm font-bold text-amber-900 dark:text-amber-200">
                  Đơn bị ảnh hưởng ({affectedBookings.length})
                </h3>
                <ul className="mt-2 space-y-1.5 text-xs text-amber-800 dark:text-amber-300">
                  {affectedBookings.map((b) => (
                    <li key={b.bookingId}>
                      <span className="font-mono font-semibold">{b.bookingCode}</span> ·{' '}
                      {b.customerName} ({b.customerPhoneMasked}) · {b.slotDate}{' '}
                      {formatTimeShort(b.startTime)}–{formatTimeShort(b.endTime)} · [{b.status}]
                    </li>
                  ))}
                </ul>
              </div>
            )}
          </section>
        </div>
      ) : (
        <div className="space-y-4">
          <div className="grid gap-3 rounded-2xl border border-slate-200 bg-white p-4 sm:grid-cols-3 dark:border-slate-800 dark:bg-slate-900">
            <InputField
              id="staff-search"
              label="Tìm mã đơn / khách hàng"
              placeholder="Ví dụ: SH-2026..."
              value={searchFilter}
              onChange={(e) => {
                setSearchFilter(e.target.value);
                setPage(1);
              }}
            />
            <InputField
              id="staff-date"
              label="Lọc theo ngày đặt"
              type="date"
              value={dateFilter}
              onChange={(e) => {
                setDateFilter(e.target.value);
                setPage(1);
              }}
            />
            <div className="flex items-end">
              <Button
                variant="secondary"
                onClick={() => {
                  setSearchFilter('');
                  setDateFilter('');
                  setPage(1);
                }}
              >
                Xóa bộ lọc
              </Button>
            </div>
          </div>

          {bookingsQuery.isLoading ? (
            <div className="space-y-3" aria-busy="true">
              {Array.from({ length: 4 }).map((_, idx) => (
                <div
                  key={idx}
                  className="h-28 animate-pulse rounded-2xl bg-slate-100 dark:bg-slate-900"
                />
              ))}
            </div>
          ) : bookingsQuery.isError ? (
            <div
              role="alert"
              className="rounded-2xl border border-rose-200 bg-rose-50 p-6 text-rose-800 dark:border-rose-900 dark:bg-rose-950/40 dark:text-rose-200"
            >
              <p className="font-semibold">Không thể tải danh sách đơn vận hành.</p>
              <Button
                variant="secondary"
                className="mt-3"
                onClick={() => void bookingsQuery.refetch()}
              >
                Thử lại
              </Button>
            </div>
          ) : !bookingsQuery.data || bookingsQuery.data.items.length === 0 ? (
            <div className="rounded-2xl border border-dashed border-slate-300 bg-white p-8 text-center text-sm text-slate-500 dark:border-slate-700 dark:bg-slate-900">
              Không có đơn nào phù hợp trong mục này.
            </div>
          ) : (
            <div className="space-y-4">
              {bookingsQuery.data.items.map((booking) => (
                <article
                  key={booking.id}
                  className="space-y-3 rounded-2xl border border-slate-200 bg-white p-5 shadow-sm dark:border-slate-800 dark:bg-slate-900"
                >
                  <div className="flex flex-wrap items-start justify-between gap-4">
                    <div className="space-y-1">
                      <div className="flex flex-wrap items-center gap-2">
                        <span className="font-mono text-sm font-bold">{booking.bookingCode}</span>
                        <BookingStatusBadge status={booking.status} />
                        {booking.paymentStatus && (
                          <PaymentStatusBadge status={booking.paymentStatus} />
                        )}
                      </div>
                      <p className="text-sm font-semibold">
                        {booking.customerName} ({booking.customerPhoneMasked}) · {booking.courtName}{' '}
                        ({booking.venueName})
                      </p>
                      <p className="text-xs text-slate-600 dark:text-slate-400">
                        {booking.slotDate} · {formatTimeShort(booking.startTime)}–
                        {formatTimeShort(booking.endTime)} ·{' '}
                        {PAYMENT_METHOD_LABELS[booking.paymentMethod]} ·{' '}
                        <strong className="text-emerald-600">
                          {formatVnd(booking.totalAmount)}
                        </strong>
                      </p>
                    </div>

                    <div className="flex flex-wrap gap-2">
                      {booking.status === 'PendingConfirmation' && (
                        <>
                          <Button
                            isLoading={actions.confirmMutation.isPending}
                            onClick={() => {
                              void runAction(
                                () =>
                                  actions.confirmMutation.mutateAsync({
                                    bookingId: booking.id,
                                    note: 'Nhân viên xác nhận đơn COD',
                                  }),
                                `Đã xác nhận đơn ${booking.bookingCode}.`,
                              );
                            }}
                          >
                            Xác nhận đơn
                          </Button>
                          <Button
                            variant="danger"
                            onClick={() => {
                              setRejectingId(rejectingId === booking.id ? null : booking.id);
                              setRejectReason('');
                            }}
                          >
                            Từ chối
                          </Button>
                        </>
                      )}

                      {booking.status === 'Confirmed' && (
                        <>
                          <Button
                            isLoading={actions.checkInMutation.isPending}
                            onClick={() => {
                              void runAction(
                                () => actions.checkInMutation.mutateAsync(booking.id),
                                `Đã check-in đơn ${booking.bookingCode}.`,
                              );
                            }}
                          >
                            Check-in
                          </Button>
                          <Button
                            variant="secondary"
                            isLoading={actions.noShowMutation.isPending}
                            onClick={() => {
                              void runAction(
                                () =>
                                  actions.noShowMutation.mutateAsync({
                                    bookingId: booking.id,
                                  }),
                                `Đã đánh dấu No-Show đơn ${booking.bookingCode}.`,
                              );
                            }}
                          >
                            No-Show
                          </Button>
                        </>
                      )}

                      {booking.status === 'CheckedIn' && (
                        <Button
                          isLoading={actions.completeMutation.isPending}
                          onClick={() => {
                            void runAction(
                              () => actions.completeMutation.mutateAsync(booking.id),
                              `Đã hoàn tất đơn ${booking.bookingCode}${booking.paymentMethod === 'Cod' ? ' & ghi nhận thu COD' : ''}.`,
                            );
                          }}
                        >
                          {booking.paymentMethod === 'Cod' ? 'Hoàn tất & Thu COD' : 'Hoàn tất'}
                        </Button>
                      )}
                    </div>
                  </div>

                  {rejectingId === booking.id && (
                    <div className="flex flex-wrap items-end gap-2 rounded-xl border border-rose-200 bg-rose-50/50 p-3 dark:border-rose-900 dark:bg-rose-950/30">
                      <div className="flex-1">
                        <InputField
                          id={`reject-${booking.id}`}
                          label="Lý do từ chối đơn"
                          placeholder="Ví dụ: Trùng lịch giải nội bộ..."
                          value={rejectReason}
                          onChange={(e) => {
                            setRejectReason(e.target.value);
                          }}
                        />
                      </div>
                      <Button
                        variant="danger"
                        disabled={!rejectReason.trim()}
                        isLoading={actions.rejectMutation.isPending}
                        onClick={() => {
                          void runAction(async () => {
                            await actions.rejectMutation.mutateAsync({
                              bookingId: booking.id,
                              reason: rejectReason.trim(),
                            });
                            setRejectingId(null);
                          }, `Đã từ chối đơn ${booking.bookingCode}.`);
                        }}
                      >
                        Xác nhận từ chối
                      </Button>
                    </div>
                  )}

                  {booking.pendingChangeRequest &&
                    (() => {
                      const pendingReq = booking.pendingChangeRequest;
                      return (
                        <div className="space-y-2 rounded-xl border border-amber-200 bg-amber-50/70 p-3.5 text-sm dark:border-amber-900 dark:bg-amber-950/40">
                          <p className="font-semibold text-amber-900 dark:text-amber-200">
                            {CHANGE_TYPE_LABELS[pendingReq.type]} · Lý do: {pendingReq.reason}
                          </p>
                          {pendingReq.type === 'Reschedule' && pendingReq.targetDate && (
                            <p className="text-xs text-amber-800 dark:text-amber-300">
                              Đề nghị đổi sang: {pendingReq.targetDate} (
                              {formatTimeShort(pendingReq.targetStartTime ?? '')}–
                              {formatTimeShort(pendingReq.targetEndTime ?? '')})
                            </p>
                          )}
                          {pendingReq.type === 'Cancel' && (
                            <label className="flex items-center gap-2 text-xs">
                              <input
                                type="checkbox"
                                className="accent-emerald-600"
                                checked={Boolean(exceptionRefundMap[pendingReq.id])}
                                onChange={(e) => {
                                  setExceptionRefundMap((prev) => ({
                                    ...prev,
                                    [pendingReq.id]: e.target.checked,
                                  }));
                                }}
                              />
                              <span>
                                Hủy ngoại lệ hoàn 100% (mức theo quy định hiện tại:{' '}
                                {String(pendingReq.refundPercent)}%)
                              </span>
                            </label>
                          )}

                          <div className="flex flex-wrap items-center gap-2">
                            <input
                              type="text"
                              placeholder="Ghi chú xử lý (tùy chọn)..."
                              value={changeNote[pendingReq.id] ?? ''}
                              onChange={(e) => {
                                setChangeNote((prev) => ({
                                  ...prev,
                                  [pendingReq.id]: e.target.value,
                                }));
                              }}
                              className="flex-1 rounded-lg border border-slate-300 bg-white px-3 py-1.5 text-xs dark:border-slate-700 dark:bg-slate-950"
                            />
                            <Button
                              isLoading={actions.changeMutation.isPending}
                              onClick={() => {
                                void runAction(
                                  () =>
                                    actions.changeMutation.mutateAsync({
                                      bookingId: booking.id,
                                      changeRequestId: pendingReq.id,
                                      approve: true,
                                      isExceptionRefund100: Boolean(
                                        exceptionRefundMap[pendingReq.id],
                                      ),
                                      staffNote: changeNote[pendingReq.id]?.trim() || undefined,
                                    }),
                                  `Đã chấp thuận yêu cầu cho đơn ${booking.bookingCode}.`,
                                );
                              }}
                            >
                              Chấp thuận
                            </Button>
                            <Button
                              variant="danger"
                              isLoading={actions.changeMutation.isPending}
                              onClick={() => {
                                void runAction(
                                  () =>
                                    actions.changeMutation.mutateAsync({
                                      bookingId: booking.id,
                                      changeRequestId: pendingReq.id,
                                      approve: false,
                                      isExceptionRefund100: false,
                                      staffNote: changeNote[pendingReq.id]?.trim() || undefined,
                                    }),
                                  `Đã từ chối yêu cầu của đơn ${booking.bookingCode}.`,
                                );
                              }}
                            >
                              Từ chối yêu cầu
                            </Button>
                          </div>
                        </div>
                      );
                    })()}
                </article>
              ))}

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
                  <span className="text-sm text-slate-500">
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
      )}
    </div>
  );
}
