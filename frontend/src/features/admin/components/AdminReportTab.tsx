import { useState } from 'react';
import { Button } from '../../../components/Button';
import { InputField } from '../../../components/InputField';
import { formatVnd } from '../../../lib/format';
import { useAdminReportSummaryQuery } from '../api/useAdmin';

export function AdminReportTab() {
  const [fromDate, setFromDate] = useState('');
  const [toDate, setToDate] = useState('');
  const reportQuery = useAdminReportSummaryQuery(fromDate || undefined, toDate || undefined);

  if (reportQuery.isLoading) {
    return (
      <div className="grid gap-4 sm:grid-cols-4" aria-busy="true">
        {Array.from({ length: 4 }).map((_, i) => (
          <div key={i} className="h-24 animate-pulse rounded-2xl bg-slate-100 dark:bg-slate-900" />
        ))}
      </div>
    );
  }

  if (reportQuery.isError || !reportQuery.data) {
    return (
      <div
        role="alert"
        className="rounded-2xl border border-rose-200 bg-rose-50 p-6 text-rose-800 dark:border-rose-900 dark:bg-rose-950/40 dark:text-rose-200"
      >
        <p className="font-semibold">Không thể tải báo cáo doanh thu.</p>
        <Button variant="secondary" className="mt-3" onClick={() => void reportQuery.refetch()}>
          Thử lại
        </Button>
      </div>
    );
  }

  const report = reportQuery.data;

  return (
    <div className="space-y-6">
      <div className="grid gap-3 rounded-2xl border border-slate-200 bg-white p-4 sm:grid-cols-3 dark:border-slate-800 dark:bg-slate-900">
        <InputField
          id="report-from"
          label="Từ ngày"
          type="date"
          value={fromDate}
          onChange={(e) => {
            setFromDate(e.target.value);
          }}
        />
        <InputField
          id="report-to"
          label="Đến ngày"
          type="date"
          value={toDate}
          onChange={(e) => {
            setToDate(e.target.value);
          }}
        />
        <div className="flex items-end">
          <Button
            variant="secondary"
            onClick={() => {
              setFromDate('');
              setToDate('');
            }}
          >
            Xem toàn kỳ
          </Button>
        </div>
      </div>

      <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <div className="rounded-2xl border border-slate-200 bg-white p-5 shadow-sm dark:border-slate-800 dark:bg-slate-900">
          <p className="text-xs font-semibold text-slate-500 uppercase">Tổng doanh thu</p>
          <p className="mt-2 text-2xl font-extrabold text-emerald-600">
            {formatVnd(report.totalRevenue)}
          </p>
          <p className="mt-1 text-xs text-slate-500">
            COD: {formatVnd(report.codRevenue)} · Online: {formatVnd(report.onlineRevenue)}
          </p>
        </div>

        <div className="rounded-2xl border border-slate-200 bg-white p-5 shadow-sm dark:border-slate-800 dark:bg-slate-900">
          <p className="text-xs font-semibold text-slate-500 uppercase">Tổng lượt đặt</p>
          <p className="mt-2 text-2xl font-extrabold">{report.totalBookings}</p>
          <p className="mt-1 text-xs text-slate-500">
            Xác nhận/Hoàn tất: {report.confirmedOrCompletedCount}
          </p>
        </div>

        <div className="rounded-2xl border border-slate-200 bg-white p-5 shadow-sm dark:border-slate-800 dark:bg-slate-900">
          <p className="text-xs font-semibold text-slate-500 uppercase">Tổng giờ sử dụng sân</p>
          <p className="mt-2 text-2xl font-extrabold">{report.totalBookedHours} giờ</p>
          <p className="mt-1 text-xs text-slate-500">Tính trên các đơn hợp lệ</p>
        </div>

        <div className="rounded-2xl border border-slate-200 bg-white p-5 shadow-sm dark:border-slate-800 dark:bg-slate-900">
          <p className="text-xs font-semibold text-slate-500 uppercase">Hủy / No-Show / Hết hạn</p>
          <p className="mt-2 text-2xl font-extrabold">
            {report.cancelledCount} / {report.noShowCount} / {report.expiredCount}
          </p>
          <p className="mt-1 text-xs text-slate-500">Theo dõi tỷ lệ lấp đầy</p>
        </div>
      </div>

      <section className="rounded-2xl border border-slate-200 bg-white p-6 shadow-sm dark:border-slate-800 dark:bg-slate-900">
        <h2 className="text-lg font-bold">Top sân doanh thu cao</h2>
        {report.topCourts.length === 0 ? (
          <p className="mt-3 text-sm text-slate-500">Chưa có dữ liệu doanh thu trong khoảng này.</p>
        ) : (
          <div className="mt-4 overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead>
                <tr className="border-b border-slate-200 text-xs text-slate-500 uppercase dark:border-slate-800">
                  <th className="py-2 pr-4">Sân</th>
                  <th className="py-2 pr-4">Cụm sân</th>
                  <th className="py-2 pr-4">Số lượt đặt</th>
                  <th className="py-2 text-right">Doanh thu</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100 dark:divide-slate-800">
                {report.topCourts.map((item) => (
                  <tr key={item.courtId}>
                    <td className="py-2.5 pr-4 font-semibold">{item.courtName}</td>
                    <td className="py-2.5 pr-4 text-slate-600 dark:text-slate-400">
                      {item.venueName}
                    </td>
                    <td className="py-2.5 pr-4">{item.bookingCount}</td>
                    <td className="py-2.5 text-right font-bold text-emerald-600">
                      {formatVnd(item.revenue)}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>
    </div>
  );
}
