import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { Link, useNavigate } from 'react-router-dom';
import { Button } from '../../../components/Button';
import { InputField } from '../../../components/InputField';
import { ApiError } from '../../../lib/http';
import { useRegisterMutation } from '../api/useAuth';
import { registerSchema, type RegisterFormValues } from '../schemas/authSchemas';

export default function RegisterPage() {
  const navigate = useNavigate();
  const registerMutation = useRegisterMutation();
  const [formError, setFormError] = useState<string | null>(null);

  const {
    register,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<RegisterFormValues>({
    resolver: zodResolver(registerSchema),
    defaultValues: {
      fullName: '',
      email: '',
      phoneNumber: '',
      password: '',
      confirmPassword: '',
    },
  });

  const onSubmit = async (values: RegisterFormValues) => {
    setFormError(null);
    try {
      await registerMutation.mutateAsync({
        fullName: values.fullName,
        email: values.email,
        phoneNumber: values.phoneNumber,
        password: values.password,
      });
      await navigate('/', { replace: true });
    } catch (error) {
      if (error instanceof ApiError) {
        const fieldMap: Array<keyof RegisterFormValues> = [
          'fullName',
          'email',
          'phoneNumber',
          'password',
        ];
        for (const field of fieldMap) {
          const message = error.fieldErrors[field]?.[0];
          if (message) {
            setError(field, { message });
          }
        }
        setFormError(error.message);
        return;
      }
      setFormError('Đăng ký thất bại. Vui lòng thử lại.');
    }
  };

  return (
    <div className="mx-auto max-w-md rounded-2xl border border-slate-200 bg-white p-6 shadow-sm sm:p-8 dark:border-slate-800 dark:bg-slate-900">
      <div className="mb-6">
        <h1 className="text-2xl font-bold tracking-tight">Tạo tài khoản SportHub</h1>
        <p className="mt-1 text-sm text-slate-600 dark:text-slate-400">
          Đặt sân bóng đá, cầu lông và bóng chuyền chỉ trong vài bước.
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
          id="register-full-name"
          label="Họ và tên"
          type="text"
          autoComplete="name"
          placeholder="Nguyễn Văn A"
          error={errors.fullName?.message}
          {...register('fullName')}
        />

        <InputField
          id="register-email"
          label="Email"
          type="email"
          autoComplete="email"
          placeholder="ban@example.com"
          error={errors.email?.message}
          {...register('email')}
        />

        <InputField
          id="register-phone"
          label="Số điện thoại"
          type="tel"
          autoComplete="tel"
          placeholder="0909123456"
          error={errors.phoneNumber?.message}
          {...register('phoneNumber')}
        />

        <InputField
          id="register-password"
          label="Mật khẩu"
          type="password"
          autoComplete="new-password"
          placeholder="Ít nhất 8 ký tự (gồm chữ hoa, thường, số)"
          error={errors.password?.message}
          {...register('password')}
        />

        <InputField
          id="register-confirm-password"
          label="Xác nhận mật khẩu"
          type="password"
          autoComplete="new-password"
          placeholder="Nhập lại mật khẩu"
          error={errors.confirmPassword?.message}
          {...register('confirmPassword')}
        />

        <Button
          type="submit"
          className="w-full"
          isLoading={isSubmitting || registerMutation.isPending}
        >
          Đăng ký tài khoản
        </Button>
      </form>

      <p className="mt-5 text-center text-sm text-slate-600 dark:text-slate-400">
        Đã có tài khoản?{' '}
        <Link to="/login" className="font-semibold text-emerald-600 hover:underline">
          Đăng nhập
        </Link>
      </p>
    </div>
  );
}
