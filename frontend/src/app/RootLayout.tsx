import { Link, NavLink, Outlet } from 'react-router-dom';
import { Button } from '../components/Button';
import { useCurrentUserQuery, useLogoutMutation } from '../features/auth/api/useAuth';

export function RootLayout() {
  const { data: user } = useCurrentUserQuery();
  const logoutMutation = useLogoutMutation();

  const isStaffOrAdmin = Boolean(user?.roles.includes('Staff') || user?.roles.includes('Admin'));
  const isAdmin = Boolean(user?.roles.includes('Admin'));

  const navLinkClass = ({ isActive }: { isActive: boolean }) =>
    isActive
      ? 'rounded-lg bg-emerald-50 px-3 py-1.5 text-sm font-semibold text-emerald-700 dark:bg-emerald-950/60 dark:text-emerald-300'
      : 'rounded-lg px-3 py-1.5 text-sm font-medium text-slate-700 hover:bg-slate-100 dark:text-slate-200 dark:hover:bg-slate-800';

  return (
    <div className="flex min-h-screen flex-col">
      <header className="sticky top-0 z-20 border-b border-slate-200 bg-white/95 backdrop-blur dark:border-slate-800 dark:bg-slate-950/95">
        <div className="mx-auto flex max-w-6xl flex-wrap items-center justify-between gap-3 px-4 py-3 sm:px-6">
          <div className="flex items-center gap-4">
            <Link to="/" className="text-lg font-extrabold tracking-tight text-emerald-600">
              SportHub
            </Link>

            <nav aria-label="Điều hướng khu vực" className="flex flex-wrap items-center gap-1">
              <NavLink to="/" end className={navLinkClass}>
                Tìm sân
              </NavLink>
              {user && (
                <NavLink to="/bookings" className={navLinkClass}>
                  Lịch sử đặt sân
                </NavLink>
              )}
              {isStaffOrAdmin && (
                <NavLink to="/staff" className={navLinkClass}>
                  Quầy nhân viên
                </NavLink>
              )}
              {isAdmin && (
                <NavLink to="/admin" className={navLinkClass}>
                  Quản trị
                </NavLink>
              )}
            </nav>
          </div>

          <div className="flex items-center gap-3">
            {user ? (
              <>
                <span className="hidden text-sm text-slate-600 sm:inline dark:text-slate-300">
                  {user.fullName}
                </span>
                <Button
                  variant="secondary"
                  isLoading={logoutMutation.isPending}
                  onClick={() => {
                    logoutMutation.mutate();
                  }}
                >
                  Đăng xuất
                </Button>
              </>
            ) : (
              <>
                <Link
                  to="/login"
                  className="rounded-lg px-3 py-2 text-sm font-medium text-slate-700 hover:bg-slate-100 dark:text-slate-200 dark:hover:bg-slate-800"
                >
                  Đăng nhập
                </Link>
                <Link
                  to="/register"
                  className="rounded-lg bg-emerald-600 px-3.5 py-2 text-sm font-semibold text-white hover:bg-emerald-700"
                >
                  Đăng ký
                </Link>
              </>
            )}
          </div>
        </div>
      </header>

      <main className="mx-auto w-full max-w-6xl flex-1 px-4 py-8 sm:px-6">
        <Outlet />
      </main>
    </div>
  );
}
