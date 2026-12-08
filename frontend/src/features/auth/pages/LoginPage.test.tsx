import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { http as mswHttp, HttpResponse } from 'msw';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { describe, expect, it } from 'vitest';
import { server } from '../../../test/setup';
import { tokenStorage } from '../../../lib/tokenStorage';
import LoginPage from './LoginPage';

function renderLoginPage() {
  const testQueryClient = new QueryClient({
    defaultOptions: { queries: { retry: false }, mutations: { retry: false } },
  });

  return render(
    <QueryClientProvider client={testQueryClient}>
      <MemoryRouter initialEntries={['/login']}>
        <Routes>
          <Route path="/login" element={<LoginPage />} />
          <Route path="/" element={<div>Trang chủ SportHub</div>} />
        </Routes>
      </MemoryRouter>
    </QueryClientProvider>,
  );
}

describe('LoginPage', () => {
  it('shows validation errors when submitting empty form', async () => {
    const user = userEvent.setup();
    renderLoginPage();

    await user.click(screen.getByRole('button', { name: 'Đăng nhập' }));

    expect(await screen.findByText('Vui lòng nhập email.')).toBeInTheDocument();
    expect(await screen.findByText('Vui lòng nhập mật khẩu.')).toBeInTheDocument();
  });

  it('logs in via API, stores tokens, and navigates to home', async () => {
    server.use(
      mswHttp.post('*/api/v1/auth/login', () =>
        HttpResponse.json({
          accessToken: 'test-access-token',
          accessTokenExpiresAtUtc: '2026-12-08T12:00:00Z',
          refreshToken: 'test-refresh-token',
          user: {
            id: '11111111-1111-1111-1111-111111111111',
            fullName: 'Nguyễn Văn A',
            email: 'user@sporthub.vn',
            phoneNumber: '0909123456',
            roles: ['Customer'],
          },
        }),
      ),
    );

    const user = userEvent.setup();
    renderLoginPage();

    await user.type(screen.getByLabelText('Email'), 'user@sporthub.vn');
    await user.type(screen.getByLabelText('Mật khẩu'), 'Secret123');
    await user.click(screen.getByRole('button', { name: 'Đăng nhập' }));

    await waitFor(() => {
      expect(screen.getByText('Trang chủ SportHub')).toBeInTheDocument();
    });

    expect(tokenStorage.getAccessToken()).toBe('test-access-token');
    expect(tokenStorage.getRefreshToken()).toBe('test-refresh-token');
  });

  it('displays ProblemDetails error message on 401 unauthorized', async () => {
    server.use(
      mswHttp.post('*/api/v1/auth/login', () =>
        HttpResponse.json(
          {
            status: 401,
            title: 'Chưa xác thực',
            detail: 'Email hoặc mật khẩu không đúng.',
            code: 'auth.invalid_credentials',
          },
          { status: 401 },
        ),
      ),
    );

    const user = userEvent.setup();
    renderLoginPage();

    await user.type(screen.getByLabelText('Email'), 'user@sporthub.vn');
    await user.type(screen.getByLabelText('Mật khẩu'), 'WrongPass123');
    await user.click(screen.getByRole('button', { name: 'Đăng nhập' }));

    expect(await screen.findByText('Email hoặc mật khẩu không đúng.')).toBeInTheDocument();
  });
});
