import type {
  BookingChangeType,
  BookingStatus,
  ChangeRequestStatus,
  PaymentMethod,
  PaymentStatus,
  SlotAvailabilityStatus,
  SportType,
} from './types';

export const SPORT_TYPE_LABELS: Record<SportType, string> = {
  Football5: 'Bóng đá 5 người',
  Football7: 'Bóng đá 7 người',
  Football11: 'Bóng đá 11 người',
  Badminton: 'Cầu lông',
  Volleyball: 'Bóng chuyền',
};

export const SLOT_STATUS_LABELS: Record<SlotAvailabilityStatus, string> = {
  Available: 'Trống',
  Held: 'Đang giữ chỗ',
  Booked: 'Đã đặt',
  Maintenance: 'Bảo trì',
};

export const BOOKING_STATUS_LABELS: Record<BookingStatus, string> = {
  PendingConfirmation: 'Chờ xác nhận (COD)',
  PendingPayment: 'Chờ thanh toán Online',
  Confirmed: 'Đã xác nhận',
  CheckedIn: 'Đang nhận sân',
  Completed: 'Hoàn tất',
  Rejected: 'Đã từ chối',
  Expired: 'Hết hạn thanh toán',
  Cancelled: 'Đã hủy',
  NoShow: 'Không đến sân',
};

export const PAYMENT_METHOD_LABELS: Record<PaymentMethod, string> = {
  Cod: 'Thanh toán tại sân (COD)',
  Online: 'Thanh toán Online',
};

export const PAYMENT_STATUS_LABELS: Record<PaymentStatus, string> = {
  Pending: 'Chờ thanh toán',
  Succeeded: 'Đã thanh toán',
  Failed: 'Thất bại',
  Refunded: 'Đã hoàn tiền',
};

export const CHANGE_TYPE_LABELS: Record<BookingChangeType, string> = {
  Cancel: 'Yêu cầu hủy đơn',
  Reschedule: 'Yêu cầu đổi lịch',
};

export const CHANGE_STATUS_LABELS: Record<ChangeRequestStatus, string> = {
  Pending: 'Chờ duyệt',
  Approved: 'Đã duyệt',
  Rejected: 'Đã từ chối',
};

export const DAY_OF_WEEK_LABELS: Record<string, string> = {
  Monday: 'Thứ 2',
  Tuesday: 'Thứ 3',
  Wednesday: 'Thứ 4',
  Thursday: 'Thứ 5',
  Friday: 'Thứ 6',
  Saturday: 'Thứ 7',
  Sunday: 'Chủ nhật',
  '1': 'Thứ 2',
  '2': 'Thứ 3',
  '3': 'Thứ 4',
  '4': 'Thứ 5',
  '5': 'Thứ 6',
  '6': 'Thứ 7',
  '0': 'Chủ nhật',
};

export function formatVnd(amount: number): string {
  return `${new Intl.NumberFormat('vi-VN').format(amount)}đ`;
}

export function formatTimeShort(time: string): string {
  // Backend TimeOnly serializes as "HH:mm:ss"; display "HH:mm"
  return time.slice(0, 5);
}

export function getTodayDateInputValue(): string {
  const now = new Date();
  const year = String(now.getFullYear());
  const month = String(now.getMonth() + 1).padStart(2, '0');
  const day = String(now.getDate()).padStart(2, '0');
  return `${year}-${month}-${day}`;
}

export function formatDateTimeVi(isoString: string): string {
  const parsed = new Date(isoString);
  if (Number.isNaN(parsed.getTime())) {
    return isoString;
  }

  return new Intl.DateTimeFormat('vi-VN', {
    dateStyle: 'short',
    timeStyle: 'short',
  }).format(parsed);
}

export function formatTimeUntilExpiry(expiresAtUtc: string | null): string | null {
  if (!expiresAtUtc) {
    return null;
  }

  const diffMs = new Date(expiresAtUtc).getTime() - Date.now();
  if (diffMs <= 0) {
    return 'Đã hết hạn giữ chỗ';
  }

  const totalSeconds = Math.floor(diffMs / 1000);
  const minutes = Math.floor(totalSeconds / 60);
  const seconds = totalSeconds % 60;
  return `${String(minutes).padStart(2, '0')}:${String(seconds).padStart(2, '0')}`;
}
