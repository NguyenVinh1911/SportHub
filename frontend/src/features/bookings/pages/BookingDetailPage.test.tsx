import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { http as mswHttp, HttpResponse } from 'msw';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { describe, expect, it } from 'vitest';
import { server } from '../../../test/setup';
import BookingDetailPage from './BookingDetailPage';
import MockGatewayPage from './MockGatewayPage';

function renderWithRouter(ui: React.ReactElement, initialEntry: string) {
  const client = new QueryClient({
    defaultOptions: { queries: { retry: false }, mutations: { retry: false } },
  });

  return render(
    <QueryClientProvider client={client}>
      <MemoryRouter initialEntries={[initialEntry]}>
        <Routes>
          <Route path="/bookings/:bookingId" element={ui} />
          <Route path="/payments/mock-gateway" element={<MockGatewayPage />} />
        </Routes>
      </MemoryRouter>
    </QueryClientProvider>,
  );
}

describe('BookingDetailPage and MockGatewayPage', () => {
  it('submits cancel request with validation and shows success message', async () => {
    server.use(
      mswHttp.get('*/api/v1/bookings/b-1', () =>
        HttpResponse.json({
          id: 'b-1',
          bookingCode: 'SH-20261215-ABC123',
          customerId: 'u-1',
          customerName: 'Nguyễn Văn A',
          customerPhoneMasked: '090***456',
          courtId: 'c-1',
          courtName: 'Sân 7A',
          venueName: 'SportHub Quận 10',
          venueAddress: '12 Thành Thái',
          sportType: 'Football7',
          slotDate: '2026-12-15',
          startTime: '18:00:00',
          endTime: '19:00:00',
          status: 'PendingConfirmation',
          paymentMethod: 'Cod',
          paymentStatus: 'Pending',
          courtAmount: 450000,
          servicesAmount: 0,
          discountAmount: 0,
          totalAmount: 450000,
          promotionCodeSnapshot: null,
          paymentExpiresAtUtc: null,
          rescheduleCount: 0,
          note: null,
          createdAtUtc: '2026-12-08T05:00:00Z',
          slots: [{ startTime: '18:00:00', unitPrice: 225000, isActive: true }],
          serviceItems: [],
          changeRequests: [],
          statusHistories: [
            {
              fromStatus: null,
              toStatus: 'PendingConfirmation',
              note: 'Tạo đơn COD',
              changedAtUtc: '2026-12-08T05:00:00Z',
            },
          ],
        }),
      ),
      mswHttp.post('*/api/v1/bookings/b-1/cancel-request', () =>
        HttpResponse.json({
          bookingId: 'b-1',
          bookingStatus: 'Cancelled',
          immediatelyCancelled: true,
          refundPercent: 100,
        }),
      ),
    );

    const user = userEvent.setup();
    renderWithRouter(<BookingDetailPage />, '/bookings/b-1');

    expect(await screen.findByText('SH-20261215-ABC123')).toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: 'Yêu cầu hủy đơn' }));
    await user.type(screen.getByLabelText('Lý do hủy đơn'), 'Bận việc đột xuất');
    await user.click(screen.getByRole('button', { name: 'Xác nhận gửi yêu cầu hủy' }));

    expect(
      await screen.findByText(/Đơn đã được hủy ngay và giải phóng khung giờ/i),
    ).toBeInTheDocument();
  });

  it('simulates MockGateway SUCCEEDED IPN and redirects to booking detail', async () => {
    server.use(
      mswHttp.post('*/api/v1/payments/mock/simulate', () =>
        HttpResponse.json({
          bookingId: 'b-online',
          bookingCode: 'SH-20261216-999',
          bookingStatus: 'Confirmed',
          paymentStatus: 'Succeeded',
        }),
      ),
      mswHttp.get('*/api/v1/bookings/b-online', () =>
        HttpResponse.json({
          id: 'b-online',
          bookingCode: 'SH-20261216-999',
          customerId: 'u-1',
          customerName: 'Nguyễn Văn A',
          customerPhoneMasked: '090***456',
          courtId: 'c-1',
          courtName: 'Sân 7A',
          venueName: 'SportHub Quận 10',
          venueAddress: '12 Thành Thái',
          sportType: 'Football7',
          slotDate: '2026-12-16',
          startTime: '19:00:00',
          endTime: '20:00:00',
          status: 'Confirmed',
          paymentMethod: 'Online',
          paymentStatus: 'Succeeded',
          courtAmount: 450000,
          servicesAmount: 0,
          discountAmount: 0,
          totalAmount: 450000,
          promotionCodeSnapshot: null,
          paymentExpiresAtUtc: null,
          rescheduleCount: 0,
          note: null,
          createdAtUtc: '2026-12-08T05:00:00Z',
          slots: [],
          serviceItems: [],
          changeRequests: [],
          statusHistories: [],
        }),
      ),
    );

    const user = userEvent.setup();
    const client = new QueryClient({
      defaultOptions: { queries: { retry: false }, mutations: { retry: false } },
    });

    render(
      <QueryClientProvider client={client}>
        <MemoryRouter
          initialEntries={[
            '/payments/mock-gateway?bookingId=b-online&bookingCode=SH-20261216-999&gatewayRef=MOCK-1&amount=450000&sig=abc',
          ]}
        >
          <Routes>
            <Route path="/payments/mock-gateway" element={<MockGatewayPage />} />
            <Route path="/bookings/:bookingId" element={<BookingDetailPage />} />
          </Routes>
        </MemoryRouter>
      </QueryClientProvider>,
    );

    expect(await screen.findByText(/450\.000đ/)).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: /Thanh toán thành công/i }));

    await waitFor(() => {
      expect(screen.getByText(/Thanh toán Online thành công!/i)).toBeInTheDocument();
    });
  });
});
