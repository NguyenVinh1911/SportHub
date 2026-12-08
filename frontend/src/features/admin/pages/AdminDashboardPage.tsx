import { useState } from 'react';
import { AdminCatalogTab } from '../components/AdminCatalogTab';
import { AdminReportTab } from '../components/AdminReportTab';
import { AdminServicesPromosTab } from '../components/AdminServicesPromosTab';
import { AdminStaffTab } from '../components/AdminStaffTab';

type AdminTabKey = 'reports' | 'catalog' | 'services' | 'staff';

export default function AdminDashboardPage() {
  const [activeTab, setActiveTab] = useState<AdminTabKey>('reports');
  const [feedback, setFeedback] = useState<{ type: 'success' | 'error'; text: string } | null>(
    null,
  );

  const tabs: Array<{ key: AdminTabKey; label: string }> = [
    { key: 'reports', label: 'Báo cáo doanh thu' },
    { key: 'catalog', label: 'Cụm sân & Bảng giá' },
    { key: 'services', label: 'Dịch vụ & Khuyến mãi' },
    { key: 'staff', label: 'Tài khoản Nhân viên' },
  ];

  const notify = (type: 'success' | 'error', text: string) => {
    setFeedback({ type, text });
  };

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-bold text-slate-900 dark:text-slate-100">
          Cổng Quản trị SportHub
        </h1>
        <p className="mt-1 text-sm text-slate-600 dark:text-slate-400">
          Quản lý cụm sân, sân thể thao, bảng giá, dịch vụ đi kèm, khuyến mãi, nhân viên và báo cáo.
        </p>
      </div>

      <div className="flex flex-wrap gap-2 border-b border-slate-200 pb-3 dark:border-slate-800">
        {tabs.map((item) => (
          <button
            key={item.key}
            type="button"
            onClick={() => {
              setActiveTab(item.key);
            }}
            className={
              activeTab === item.key
                ? 'rounded-lg bg-emerald-600 px-3.5 py-2 text-sm font-semibold text-white'
                : 'rounded-lg bg-slate-100 px-3.5 py-2 text-sm font-medium text-slate-700 hover:bg-slate-200 dark:bg-slate-800 dark:text-slate-200 dark:hover:bg-slate-700'
            }
          >
            {item.label}
          </button>
        ))}
      </div>

      {feedback && (
        <div
          role={feedback.type === 'error' ? 'alert' : 'status'}
          className={
            feedback.type === 'error'
              ? 'rounded-xl border border-rose-200 bg-rose-50 p-4 text-sm text-rose-800 dark:border-rose-900 dark:bg-rose-950/40 dark:text-rose-200'
              : 'rounded-xl border border-emerald-200 bg-emerald-50 p-4 text-sm text-emerald-800 dark:border-emerald-900 dark:bg-emerald-950/40 dark:text-emerald-200'
          }
        >
          {feedback.text}
        </div>
      )}

      {activeTab === 'reports' && <AdminReportTab />}
      {activeTab === 'catalog' && <AdminCatalogTab onNotify={notify} />}
      {activeTab === 'services' && <AdminServicesPromosTab onNotify={notify} />}
      {activeTab === 'staff' && <AdminStaffTab onNotify={notify} />}
    </div>
  );
}
