import { lazy, Suspense, type ReactNode } from 'react';
import { createBrowserRouter, RouterProvider } from 'react-router-dom';
import { ErrorBoundary } from '../components/ErrorBoundary';
import { RoleGuard } from '../components/RoleGuard';
import { RootLayout } from './RootLayout';

const HomePage = lazy(() => import('../features/courts/pages/HomePage'));
const CourtDetailPage = lazy(() => import('../features/courts/pages/CourtDetailPage'));
const LoginPage = lazy(() => import('../features/auth/pages/LoginPage'));
const RegisterPage = lazy(() => import('../features/auth/pages/RegisterPage'));
const CheckoutBookingPage = lazy(() => import('../features/bookings/pages/CheckoutBookingPage'));
const MyBookingsPage = lazy(() => import('../features/bookings/pages/MyBookingsPage'));
const BookingDetailPage = lazy(() => import('../features/bookings/pages/BookingDetailPage'));
const MockGatewayPage = lazy(() => import('../features/bookings/pages/MockGatewayPage'));
const StaffWorkbenchPage = lazy(() => import('../features/staff/pages/StaffWorkbenchPage'));
const AdminDashboardPage = lazy(() => import('../features/admin/pages/AdminDashboardPage'));

function PageLoader() {
  return (
    <div className="py-12 text-center text-sm text-slate-500" role="status">
      Đang tải trang...
    </div>
  );
}

function withSuspense(element: ReactNode) {
  return <Suspense fallback={<PageLoader />}>{element}</Suspense>;
}

const router = createBrowserRouter([
  {
    path: '/',
    element: <RootLayout />,
    children: [
      {
        index: true,
        element: withSuspense(<HomePage />),
      },
      {
        path: 'courts/:courtId',
        element: withSuspense(<CourtDetailPage />),
      },
      {
        path: 'login',
        element: withSuspense(<LoginPage />),
      },
      {
        path: 'register',
        element: withSuspense(<RegisterPage />),
      },
      {
        path: 'bookings',
        element: withSuspense(
          <RoleGuard>
            <MyBookingsPage />
          </RoleGuard>,
        ),
      },
      {
        path: 'bookings/new',
        element: withSuspense(
          <RoleGuard>
            <CheckoutBookingPage />
          </RoleGuard>,
        ),
      },
      {
        path: 'bookings/:bookingId',
        element: withSuspense(
          <RoleGuard>
            <BookingDetailPage />
          </RoleGuard>,
        ),
      },
      {
        path: 'payments/mock-gateway',
        element: withSuspense(
          <RoleGuard>
            <MockGatewayPage />
          </RoleGuard>,
        ),
      },
      {
        path: 'staff',
        element: withSuspense(
          <RoleGuard allowedRoles={['Staff', 'Admin']}>
            <StaffWorkbenchPage />
          </RoleGuard>,
        ),
      },
      {
        path: 'admin',
        element: withSuspense(
          <RoleGuard allowedRoles={['Admin']}>
            <AdminDashboardPage />
          </RoleGuard>,
        ),
      },
    ],
  },
]);

export function AppRouter() {
  return (
    <ErrorBoundary>
      <RouterProvider router={router} />
    </ErrorBoundary>
  );
}
