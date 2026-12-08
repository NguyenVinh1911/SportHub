export type SportType = 'Football5' | 'Football7' | 'Football11' | 'Badminton' | 'Volleyball';

export type CourtStatus = 'Available' | 'Maintenance';

export type SlotAvailabilityStatus = 'Available' | 'Held' | 'Booked' | 'Maintenance';

export type DayType = 'Weekday' | 'Weekend';

export type BookingStatus =
  | 'PendingConfirmation'
  | 'PendingPayment'
  | 'Confirmed'
  | 'CheckedIn'
  | 'Completed'
  | 'Rejected'
  | 'Expired'
  | 'Cancelled'
  | 'NoShow';

export type PaymentMethod = 'Cod' | 'Online';

export type PaymentStatus = 'Pending' | 'Succeeded' | 'Failed' | 'Refunded';

export type BookingChangeType = 'Cancel' | 'Reschedule';

export type ChangeRequestStatus = 'Pending' | 'Approved' | 'Rejected';

export type DiscountType = 'Percentage' | 'FixedAmount';

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}
