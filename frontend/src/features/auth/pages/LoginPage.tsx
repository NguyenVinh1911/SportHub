import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { Link, useLocation, useNavigate, useSearchParams } from 'react-router-dom';
import { Button } from '../../../components/Button';
import { InputField } from '../../../components/InputField';
import { ApiError } from '../../../lib/http';
import { useLoginMutation } from '../api/useAuth';
import { loginSchema, type LoginFormValues } from '../schemas/authSchemas';

interface LocationState {
  from?: string;
}

export default function LoginPage() {
  const navigate = useNavigate();
  const location = useLocation();
  const [searchParams] = useSearchParams();
  const loginMutation = useLoginMutation();
  const [formError, setFormError] = useState<string | null>(null);

  const {
    register,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<LoginFormValues>({
    resolver: zodResolver(loginSchema),
    defaultValues: {
      email: '',
      password: '',
    },
  });

  const onSubmit = async (values: LoginFormValues) => {
    setFormError(null);
    try {
      await loginMutation.mutateAsync(values);
      const state = location.state as LocationState | null;
      const redirectParam = searchParams.get('redirect');
      const safeRedirect =
        redirectParam && redirectParam.startsWith('/') && !redirectParam.startsWith('//')
          ? redirectParam
          : null;
      await navigate(safeRedirect ?? state?.from ?? '/', { replace: true });
    } catch (error) {
      if (error instanceof ApiError) {
        const emailErrors = error.fieldErrors['email'];
        const passwordErrors = error.fieldErrors['password'];
        if (emailErrors?.[0]) {
          setError('email', { message: emailErrors[0] });
        }
        if (passwordErrors?.[0]) {
          setError('password', { message: passwordErrors[0] });
        }
        setFormError(error.message);
        return;
      }
      setFormError('Đăng nhập thất bại. Vui lòng thử lại.');
    }
  };

  return (
    <div className="mx-auto max-w-md rounded-2xl border border-slate-200 bg-white p-6 shadow-sm sm:p-8 dark:border-slate-800 dark:bg-slate-900">
      <div className="mb-6">
        <h1 className="text-2xl font-bold tracking-tight">Đăng nhập SportHub</h1>
        <p className="mt-1 text-sm text-slate-600 dark:text-slate-400">
          Đăng nhập để đặt sân nhanh chóng và theo dõi lịch sử đặt sân.
        </p>
      </div>

      {formError ? (
        <div
          role="alert"
          className="mb-4 rounded-lg border border-rose-200 bg-rose-50 px-3.5 py-2.5 text-sm text-rose-800 dark:border-rose-900/60 dark:bg-rose-950/50 dark:text-rose-200"
        >
          {formError}
        </div>
      ) : null}

      <form
        onSubmit={(event) => {
          void handleSubmit(onSubmit)(event);
        }}
        className="space-y-4"
        noValidate
      >
        <InputField
          id="login-email"
          label="Email"
          type="email"
          autoComplete="email"
          placeholder="ban@example.com"
          error={errors.email?.message}
          {...register('email')}
        />

        <InputField
          id="login-password"
          label="Mật khẩu"
          type="password"
          autoComplete="current-password"
          placeholder="••••••••"
          error={errors.password?.message}
          {...register('password')}
        />

        <Button
          type="submit"
          className="w-full"
          isLoading={isSubmitting || loginMutation.isPending}
        >
          Đăng nhập
        </Button>
      </form>

      <p className="mt-5 text-center text-sm text-slate-600 dark:text-slate-400">
        Chưa có tài khoản?{' '}
        <Link to="/register" className="font-semibold text-emerald-600 hover:underline">
          Đăng ký ngay
        </Link>
      </p>
    </div>
  );
}
