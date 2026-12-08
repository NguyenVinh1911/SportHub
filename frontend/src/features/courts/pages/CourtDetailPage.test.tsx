import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { http as mswHttp, HttpResponse } from 'msw';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { describe, expect, it } from 'vitest';
import { server } from '../../../test/setup';
import CourtDetailPage from './CourtDetailPage';
import HomePage from './HomePage';

function renderWithQuery(ui: React.ReactElement, initialEntries: string[] = ['/']) {
  const testQueryClient = new QueryClient({
    defaultOptions: { queries: { retry: false }, mutations: { retry: false } },
  });

  return render(
    <QueryClientProvider client={testQueryClient}>
      <MemoryRouter initialEntries={initialEntries}>
        <Routes>
          <Route path="/" element={ui} />
          <Route path="/courts/:courtId" element={ui} />
          <Route path="/login" element={<div>Trang đăng nhập</div>} />
        </Routes>
      </MemoryRouter>
    </QueryClientProvider>,
  );
}

describe('Courts discovery and availability', () => {
  it('renders courts from API and filters by sport type', async () => {
    server.use(
      mswHttp.get('*/api/v1/venues/districts', () => HttpResponse.json(['Quận 10', 'Bình Thạnh'])),
      mswHttp.get('*/api/v1/courts', ({ request }) => {
        const url = new URL(request.url);
        const sportType = url.searchParams.get('sportType');

        const allCourts = [
          {
            id: 'court-1',
            venueId: 'venue-1',
            venueName: 'SportHub Quận 10',
            venueAddress: '12 Thành Thái',
            district: 'Quận 10',
            name: 'Sân 7A',
            sportType: 'Football7',
            status: 'Available',
            slotMinutes: 30,
            description: 'Cỏ nhân tạo cao cấp',
            minPricePerHour: 350000,
            maxPricePerHour: 500000,
          },
          {
            id: 'court-2',
            venueId: 'venue-1',
            venueName: 'SportHub Quận 10',
            venueAddress: '12 Thành Thái',
            district: 'Quận 10',
            name: 'Sân Cầu Lông A1',
            sportType: 'Badminton',
            status: 'Available',
            slotMinutes: 60,
            description: 'Thảm Yonex',
            minPricePerHour: 90000,
            maxPricePerHour: 140000,
          },
        ];

        const filtered = sportType ? allCourts.filter((c) => c.sportType === sportType) : allCourts;

        return HttpResponse.json({
          items: filtered,
          totalCount: filtered.length,
          page: 1,
          pageSize: 9,
          totalPages: 1,
        });
      }),
    );

    const user = userEvent.setup();
    renderWithQuery(<HomePage />);

    expect(await screen.findByText('Sân 7A')).toBeInTheDocument();
    expect(screen.getByText('Sân Cầu Lông A1')).toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: 'Cầu lông' }));

    await waitFor(() => {
      expect(screen.queryByText('Sân 7A')).not.toBeInTheDocument();
    });
    expect(screen.getByText('Sân Cầu Lông A1')).toBeInTheDocument();
  });

  it('allows selecting contiguous slots on CourtDetailPage and computes price', async () => {
    server.use(
      mswHttp.get('*/api/v1/courts/court-1', () =>
        HttpResponse.json({
          id: 'court-1',
          venueId: 'venue-1',
          venueName: 'SportHub Quận 10',
          venueAddress: '12 Thành Thái, Q.10',
          district: 'Quận 10',
          venuePhoneNumber: '02838651234',
          name: 'Sân 7A',
          sportType: 'Football7',
          status: 'Available',
          slotMinutes: 30,
          description: 'Sân 7 người chuẩn FIFA',
          operatingSchedules: [
            { dayOfWeek: 'Thursday', openTime: '17:00:00', closeTime: '19:00:00', isClosed: false },
          ],
          pricingRules: [
            {
              dayType: 'Weekday',
              startTime: '17:00:00',
              endTime: '22:00:00',
              pricePerHour: 400000,
            },
          ],
        }),
      ),
      mswHttp.get('*/api/v1/courts/court-1/availability', () =>
        HttpResponse.json({
          courtId: 'court-1',
          courtName: 'Sân 7A',
          venueName: 'SportHub Quận 10',
          sportType: 'Football7',
          courtStatus: 'Available',
          slotMinutes: 30,
          date: '2026-12-10',
          isClosed: false,
          openTime: '17:00:00',
          closeTime: '19:00:00',
          slots: [
            { startTime: '17:00:00', endTime: '17:30:00', status: 'Available', price: 200000 },
            { startTime: '17:30:00', endTime: '18:00:00', status: 'Available', price: 200000 },
            { startTime: '18:00:00', endTime: '18:30:00', status: 'Booked', price: 200000 },
          ],
        }),
      ),
      mswHttp.get('*/api/v1/addon-services', () => HttpResponse.json([])),
    );

    const user = userEvent.setup();
    renderWithQuery(<CourtDetailPage />, ['/courts/court-1?date=2026-12-10']);

    const slot1 = await screen.findByRole('button', { name: /17:00–17:30/i });
    const slot2 = screen.getByRole('button', { name: /17:30–18:00/i });
    const slot3 = screen.getByRole('button', { name: /18:00–18:30/i });

    expect(slot3).toBeDisabled();

    await user.click(slot1);
    expect(screen.getByText(/Vui lòng chọn thêm slot liền kề/i)).toBeInTheDocument();

    await user.click(slot2);
    expect(screen.getByText('60 phút')).toBeInTheDocument();
    expect(screen.getByText('400.000đ')).toBeInTheDocument();
  });
});
