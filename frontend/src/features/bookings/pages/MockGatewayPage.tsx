import { useState } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import { Button } from '../../../components/Button';
import { formatVnd } from '../../../lib/format';
import { ApiError } from '../../../lib/http';
import { useSimulateMockGatewayMutation } from '../api/useBookings';

export default function MockGatewayPage() {
  const [searchParams] = useSearchParams();
  const navigate = useNavigate();
  const simulateMutation = useSimulateMockGatewayMutation();
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  const bookingId = searchParams.get('bookingId') ?? '';
  const bookingCode = searchParams.get('bookingCode') ?? '';
  const gatewayRef = searchParams.get('gatewayRef') ?? '';
  const amount = Number(searchParams.get('amount') ?? '0');

  if (!bookingId || !gatewayRef || Number.isNaN(amount) || amount <= 0) {
    return (
      <div className="mx-auto max-w-lg rounded-2xl border border-amber-200 bg-amber-50 p-6 text-center dark:border-amber-900 dark:bg-amber-950/40">
        <h1 className="text-lg font-bold text-amber-900 dark:text-amber-200">
          Liên kết thanh toán giả lập không hợp lệ
        </h1>
        <Link
          to="/bookings"
          className="mt-4 inline-block rounded-lg bg-emerald-600 px-4 py-2 text-sm font-semibold text-white"
        >
          Về lịch sử đặt sân
        </Link>
      </div>
    );
  }

  const handleSimulate = async (status: 'SUCCEEDED' | 'FAILED') => {
    setErrorMessage(null);
    try {
      const res = await simulateMutation.mutateAsync({
        gatewayRef,
        amount,
        status,
      });

      const flag = status === 'SUCCEEDED' ? 'success' : 'failed';
      await navigate(`/bookings/${res.bookingId}?payment=${flag}`, { replace: true });
    } catch (error) {
      setErrorMessage(
        error instanceof ApiError ? error.message : 'Không thể xử lý kết quả thanh toán giả lập.',
      );
    }
  };

  return (
    <div className="mx-auto max-w-lg rounded-2xl border border-slate-200 bg-white p-6 shadow-sm sm:p-8 dark:border-slate-800 dark:bg-slate-900">
      <div className="border-b border-slate-100 pb-4 dark:border-slate-800">
        <span className="inline-block rounded-full bg-amber-100 px-3 py-1 text-xs font-semibold text-amber-800 dark:bg-amber-950/60 dark:text-amber-300">
          Sandbox / Mock Payment Gateway
        </span>
        <h1 className="mt-3 text-xl font-bold text-slate-900 dark:text-slate-100">
          Thanh toán trực tuyến đơn {bookingCode}
        </h1>
        <p className="mt-1 text-xs text-slate-500">Mã tham chiếu giao dịch: {gatewayRef}</p>
      </div>

      <div className="my-6 rounded-xl bg-slate-50 p-4 text-center dark:bg-slate-950">
        <p className="text-xs font-semibold tracking-wide text-slate-500 uppercase">
          Số tiền thanh toán
        </p>
        <p className="mt-1 text-3xl font-extrabold text-emerald-600">{formatVnd(amount)}</p>
        <p className="mt-2 text-xs text-slate-500">
          Slot đang được giữ chỗ tối đa 15 phút. Hệ thống sẽ gửi IPN có chữ ký HMAC về máy chủ.
        </p>
      </div>

      {errorMessage && (
        <div
          role="alert"
          className="mb-4 rounded-lg border border-rose-200 bg-rose-50 px-3.5 py-2.5 text-sm text-rose-800 dark:border-rose-900 dark:bg-rose-950/40 dark:text-rose-200"
        >
          {errorMessage}
        </div>
      )}

      <div className="space-y-3">
        <Button
          className="w-full"
          isLoading={simulateMutation.isPending}
          onClick={() => {
            void handleSimulate('SUCCEEDED');
          }}
        >
          Thanh toán thành công (Giả lập IPN SUCCEEDED)
        </Button>

        <Button
          variant="danger"
          className="w-full"
          isLoading={simulateMutation.isPending}
          onClick={() => {
            void handleSimulate('FAILED');
          }}
        >
          Hủy / Giả lập thất bại (FAILED)
        </Button>

        <Link
          to={`/bookings/${bookingId}`}
          className="block w-full rounded-lg border border-slate-300 py-2 text-center text-sm font-medium text-slate-700 hover:bg-slate-50 dark:border-slate-700 dark:text-slate-300 dark:hover:bg-slate-800"
        >
          Quay lại chi tiết đơn
        </Link>
      </div>
    </div>
  );
}
