import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { http as mswHttp, HttpResponse } from 'msw';
import { MemoryRouter } from 'react-router-dom';
import { describe, expect, it } from 'vitest';
import { server } from '../../../test/setup';
import StaffWorkbenchPage from './StaffWorkbenchPage';

function renderStaffWorkbench() {
  const client = new QueryClient({
    defaultOptions: { queries: { retry: false }, mutations: { retry: false } },
  });

  return render(
    <QueryClientProvider client={client}>
      <MemoryRouter>
        <StaffWorkbenchPage />
      </MemoryRouter>
    </QueryClientProvider>,
  );
}

describe('StaffWorkbenchPage', () => {
  it('renders pending COD bookings and confirms booking', async () => {
    let confirmedCalled = false;

    server.use(
      mswHttp.get('*/api/v1/staff/bookings', () =>
        HttpResponse.json({
          items: [
            {
              id: 'b-cod-1',
              bookingCode: 'SH-20261215-COD1',
              customerName: 'Trần Văn B',
              customerPhoneMasked: '090***789',
              courtId: 'c-1',
              courtName: 'Sân 7A',
              venueName: 'SportHub Quận 10',
              sportType: 'Football7',
              slotDate: '2026-12-15',
              startTime: '18:00:00',
              endTime: '19:00:00',
              status: 'PendingConfirmation',
              paymentMethod: 'Cod',
              paymentStatus: 'Pending',
              totalAmount: 450000,
              paymentExpiresAtUtc: null,
              pendingChangeRequest: null,
              createdAtUtc: '2026-12-08T06:00:00Z',
            },
          ],
          totalCount: 1,
          page: 1,
          pageSize: 15,
          totalPages: 1,
        }),
      ),
      mswHttp.get('*/api/v1/courts', () =>
        HttpResponse.json({ items: [], totalCount: 0, page: 1, pageSize: 50, totalPages: 0 }),
      ),
      mswHttp.post('*/api/v1/staff/bookings/b-cod-1/confirm', () => {
        confirmedCalled = true;
        return new HttpResponse(null, { status: 204 });
      }),
    );

    const user = userEvent.setup();
    renderStaffWorkbench();

    expect(await screen.findByText('SH-20261215-COD1')).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Xác nhận đơn' }));

    expect(await screen.findByText(/Đã xác nhận đơn SH-20261215-COD1\./i)).toBeInTheDocument();
    expect(confirmedCalled).toBe(true);
  });
});
