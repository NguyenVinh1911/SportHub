import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { http as mswHttp, HttpResponse } from 'msw';
import { MemoryRouter } from 'react-router-dom';
import { describe, expect, it } from 'vitest';
import { server } from '../../../test/setup';
import AdminDashboardPage from './AdminDashboardPage';

function renderAdminDashboard() {
  const client = new QueryClient({
    defaultOptions: { queries: { retry: false }, mutations: { retry: false } },
  });

  return render(
    <QueryClientProvider client={client}>
      <MemoryRouter>
        <AdminDashboardPage />
      </MemoryRouter>
    </QueryClientProvider>,
  );
}

describe('AdminDashboardPage', () => {
  it('renders revenue summary and creates a new venue in catalog tab', async () => {
    let createdVenueName = '';

    server.use(
      mswHttp.get('*/api/v1/admin/reports/summary', () =>
        HttpResponse.json({
          totalBookings: 12,
          confirmedOrCompletedCount: 10,
          cancelledCount: 1,
          noShowCount: 1,
          expiredCount: 0,
          totalRevenue: 4500000,
          codRevenue: 3000000,
          onlineRevenue: 1500000,
          totalBookedHours: 15,
          topCourts: [
            {
              courtId: 'c-1',
              courtName: 'Sân 7A',
              venueName: 'SportHub Quận 10',
              bookingCount: 6,
              revenue: 2700000,
            },
          ],
        }),
      ),
      mswHttp.get('*/api/v1/venues', () =>
        HttpResponse.json({ items: [], totalCount: 0, page: 1, pageSize: 50, totalPages: 0 }),
      ),
      mswHttp.get('*/api/v1/courts', () =>
        HttpResponse.json({ items: [], totalCount: 0, page: 1, pageSize: 50, totalPages: 0 }),
      ),
      mswHttp.post('*/api/v1/admin/venues', async ({ request }) => {
        const body = (await request.json()) as { name: string };
        createdVenueName = body.name;
        return HttpResponse.json('v-new-1', { status: 201 });
      }),
    );

    const user = userEvent.setup();
    renderAdminDashboard();

    expect(await screen.findByText('4.500.000đ')).toBeInTheDocument();
    expect(screen.getByText('Sân 7A')).toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: 'Cụm sân & Bảng giá' }));
    await user.type(await screen.findByLabelText('Tên cụm sân'), 'SportHub Tân Bình');
    await user.type(screen.getByLabelText('Khu vực / Quận'), 'Tân Bình');
    await user.type(screen.getByLabelText('Địa chỉ'), '99 Cộng Hòa, Tân Bình');
    await user.click(screen.getByRole('button', { name: 'Tạo cụm sân' }));

    expect(await screen.findByText('Đã thêm cụm sân mới.')).toBeInTheDocument();
    expect(createdVenueName).toBe('SportHub Tân Bình');
  });
});
