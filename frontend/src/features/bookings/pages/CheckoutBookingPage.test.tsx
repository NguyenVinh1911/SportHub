import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { http as mswHttp, HttpResponse } from 'msw';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { describe, expect, it } from 'vitest';
import { server } from '../../../test/setup';
import CheckoutBookingPage from './CheckoutBookingPage';

function renderCheckout(
  initialUrl = '/bookings/new?courtId=c1&date=2026-12-10&startTime=18:00&duration=60',
) {
  const client = new QueryClient({
    defaultOptions: { queries: { retry: false }, mutations: { retry: false } },
  });

  return render(
    <QueryClientProvider client={client}>
      <MemoryRouter initialEntries={[initialUrl]}>
        <Routes>
          <Route path="/bookings/new" element={<CheckoutBookingPage />} />
          <Route path="/bookings/:bookingId" element={<div>Chi tiết đơn đã tạo</div>} />
        </Routes>
      </MemoryRouter>
    </QueryClientProvider>,
  );
}

function setupCheckoutContextHandlers() {
  server.use(
    mswHttp.get('*/api/v1/courts/c1', () =>
      HttpResponse.json({
        id: 'c1',
        name: 'Sân 7A',
        venueName: 'SportHub Quận 10',
        venueAddress: '12 Thành Thái',
        district: 'Quận 10',
        sportType: 'Football7',
        slotMinutes: 30,
      }),
    ),
    mswHttp.get('*/api/v1/courts/c1/availability', () =>
      HttpResponse.json({
        slots: [
          { startTime: '18:00:00', endTime: '18:30:00', status: 'Available', price: 225000 },
          { startTime: '18:30:00', endTime: '19:00:00', status: 'Available', price: 225000 },
        ],
      }),
    ),
    mswHttp.get('*/api/v1/addon-services', () =>
      HttpResponse.json([
        {
          id: 'svc-1',
          name: 'Thuê áo bib',
          description: '10 áo/bộ',
          unitLabel: 'Bộ',
          unitPrice: 20000,
        },
      ]),
    ),
  );
}

describe('CheckoutBookingPage', () => {
  it('defaults to COD payment, adds service, sends Idempotency-Key, and navigates on 201', async () => {
    setupCheckoutContextHandlers();

    let capturedMethod = '';
    let capturedIdempotency = '';

    server.use(
      mswHttp.post('*/api/v1/bookings', async ({ request }) => {
        capturedIdempotency = request.headers.get('Idempotency-Key') ?? '';
        const body = (await request.json()) as { paymentMethod: string };
        capturedMethod = body.paymentMethod;
        return HttpResponse.json(
          {
            bookingId: 'b-123',
            bookingCode: 'SH-20261210-001',
            status: 'PendingConfirmation',
            paymentMethod: 'Cod',
            courtAmount: 450000,
            servicesAmount: 20000,
            discountAmount: 0,
            totalAmount: 470000,
            paymentExpiresAtUtc: null,
            paymentUrl: null,
          },
          { status: 201 },
        );
      }),
    );

    const user = userEvent.setup();
    renderCheckout();

    const codRadio = await screen.findByRole('radio', {
      name: /Thanh toán trực tiếp tại sân \(COD\)/i,
    });
    expect(codRadio).toBeChecked();

    await user.click(screen.getByRole('button', { name: 'Tăng số lượng Thuê áo bib' }));
    expect(screen.getByText('470.000đ')).toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: /Xác nhận đặt sân \(COD\)/i }));

    await waitFor(() => {
      expect(screen.getByText('Chi tiết đơn đã tạo')).toBeInTheDocument();
    });

    expect(capturedMethod).toBe('Cod');
    expect(capturedIdempotency.length).toBeGreaterThan(10);
  });

  it('displays 409 Conflict ProblemDetails when slot was already booked', async () => {
    setupCheckoutContextHandlers();

    server.use(
      mswHttp.post('*/api/v1/bookings', () =>
        HttpResponse.json(
          {
            status: 409,
            code: 'slot.already_booked',
            detail: 'Khung giờ vừa có người khác đặt trước.',
          },
          { status: 409 },
        ),
      ),
    );

    const user = userEvent.setup();
    renderCheckout();

    const submitBtn = await screen.findByRole('button', { name: /Xác nhận đặt sân \(COD\)/i });
    await user.click(submitBtn);

    expect(await screen.findByText('Khung giờ vừa có người khác đặt trước.')).toBeInTheDocument();
  });
});
