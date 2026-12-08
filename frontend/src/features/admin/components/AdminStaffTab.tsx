import { useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { Button } from '../../../components/Button';
import { InputField } from '../../../components/InputField';
import { ApiError } from '../../../lib/http';
import { useAdminMutations, useAdminStaffAccountsQuery } from '../api/useAdmin';
import {
  createStaffAccountSchema,
  type CreateStaffAccountFormValues,
} from '../schemas/adminSchemas';

interface AdminStaffTabProps {
  onNotify: (type: 'success' | 'error', text: string) => void;
}

export function AdminStaffTab({ onNotify }: AdminStaffTabProps) {
  const staffQuery = useAdminStaffAccountsQuery();
  const mutations = useAdminMutations();

  const form = useForm<CreateStaffAccountFormValues>({
    resolver: zodResolver(createStaffAccountSchema),
    defaultValues: { fullName: '', email: '', phoneNumber: '', password: '' },
  });

  const handleCreateStaff = async (values: CreateStaffAccountFormValues) => {
    try {
      await mutations.createStaffAccount.mutateAsync(values);
      form.reset();
      onNotify('success', `Đã tạo tài khoản nhân viên ${values.email}.`);
    } catch (error) {
      onNotify('error', error instanceof ApiError ? error.message : 'Tạo tài khoản thất bại.');
    }
  };

  return (
    <div className="grid gap-6 lg:grid-cols-2">
      <section className="space-y-4 rounded-2xl border border-slate-200 bg-white p-6 shadow-sm dark:border-slate-800 dark:bg-slate-900">
        <h2 className="text-lg font-bold">Tạo tài khoản Nhân viên (Staff)</h2>
        <form
          onSubmit={(e) => {
            void form.handleSubmit(handleCreateStaff)(e);
          }}
          className="space-y-3"
        >
          <InputField
            id="admin-staff-name"
            label="Họ và tên"
            error={form.formState.errors.fullName?.message}
            {...form.register('fullName')}
          />
          <InputField
            id="admin-staff-email"
            label="Email"
            type="email"
            error={form.formState.errors.email?.message}
            {...form.register('email')}
          />
          <InputField
            id="admin-staff-phone"
            label="Số điện thoại"
            error={form.formState.errors.phoneNumber?.message}
            {...form.register('phoneNumber')}
          />
          <InputField
            id="admin-staff-password"
            label="Mật khẩu khởi tạo"
            type="password"
            error={form.formState.errors.password?.message}
            {...form.register('password')}
          />
          <Button type="submit" isLoading={mutations.createStaffAccount.isPending}>
            Tạo tài khoản Staff
          </Button>
        </form>
      </section>

      <section className="space-y-4 rounded-2xl border border-slate-200 bg-white p-6 shadow-sm dark:border-slate-800 dark:bg-slate-900">
        <h2 className="text-lg font-bold">Danh sách nhân viên</h2>
        {staffQuery.isLoading ? (
          <div className="h-24 animate-pulse rounded-xl bg-slate-100 dark:bg-slate-800" />
        ) : !staffQuery.data || staffQuery.data.length === 0 ? (
          <p className="text-sm text-slate-500">Chưa có tài khoản nhân viên.</p>
        ) : (
          <ul className="divide-y divide-slate-100 dark:divide-slate-800">
            {staffQuery.data.map((staff) => (
              <li
                key={staff.id}
                className="flex flex-wrap items-center justify-between gap-2 py-3 first:pt-0 last:pb-0"
              >
                <div>
                  <p className="font-semibold">{staff.fullName}</p>
                  <p className="text-xs text-slate-500">
                    {staff.email} · {staff.phoneNumber}
                  </p>
                </div>
                <Button
                  variant={staff.isLockedOut ? 'primary' : 'danger'}
                  isLoading={mutations.setStaffLockout.isPending}
                  onClick={() => {
                    void mutations.setStaffLockout
                      .mutateAsync({ id: staff.id, isLockedOut: !staff.isLockedOut })
                      .then(() => {
                        onNotify(
                          'success',
                          staff.isLockedOut
                            ? `Đã mở khóa tài khoản ${staff.email}.`
                            : `Đã khóa tài khoản ${staff.email}.`,
                        );
                      });
                  }}
                >
                  {staff.isLockedOut ? 'Mở khóa' : 'Khóa tài khoản'}
                </Button>
              </li>
            ))}
          </ul>
        )}
      </section>
    </div>
  );
}
