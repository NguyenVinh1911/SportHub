import type { ReactNode } from 'react';
import { Link, Navigate, useLocation } from 'react-router-dom';
import { useCurrentUserQuery } from '../features/auth/api/useAuth';

interface RoleGuardProps {
  allowedRoles?: string[];
  children: ReactNode;
}

export function RoleGuard({ allowedRoles, children }: RoleGuardProps) {
  const location = useLocation();
  const { data: user, isLoading } = useCurrentUserQuery();

  if (isLoading) {
    return (
      <div className="py-12 text-center text-sm text-slate-500" role="status">
        Đang kiểm tra phiên đăng nhập...
      </div>
    );
  }

  if (!user) {
    const redirectTarget = `${location.pathname}${location.search}`;
    return <Navigate to={`/login?redirect=${encodeURIComponent(redirectTarget)}`} replace />;
  }

  if (allowedRoles && allowedRoles.length > 0) {
    const hasRole = allowedRoles.some((role) => user.roles.includes(role));
    if (!hasRole) {
      return (
        <div
          role="alert"
          className="mx-auto max-w-lg rounded-2xl border border-rose-200 bg-rose-50 p-6 text-center dark:border-rose-900 dark:bg-rose-950/40"
        >
          <h1 className="text-lg font-bold text-rose-800 dark:text-rose-200">
            Bạn không có quyền truy cập khu vực này
          </h1>
          <p className="mt-2 text-sm text-rose-700 dark:text-rose-300">
            Tài khoản hiện tại không thuộc nhóm quyền được phép thao tác trang này.
          </p>
          <Link
            to="/"
            className="mt-4 inline-block rounded-lg bg-emerald-600 px-4 py-2 text-sm font-semibold text-white hover:bg-emerald-700"
          >
            Quay về trang chủ
          </Link>
        </div>
      );
    }
  }

  return <>{children}</>;
}
