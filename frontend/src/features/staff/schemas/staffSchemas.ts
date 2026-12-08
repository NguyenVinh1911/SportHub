import { z } from 'zod';

export const maintenanceBlockSchema = z
  .object({
    courtId: z.string().min(1, 'Vui lòng chọn sân'),
    startLocal: z.string().min(1, 'Vui lòng chọn thời điểm bắt đầu'),
    endLocal: z.string().min(1, 'Vui lòng chọn thời điểm kết thúc'),
    reason: z
      .string()
      .trim()
      .min(3, 'Lý do bảo trì tối thiểu 3 ký tự')
      .max(300, 'Lý do tối đa 300 ký tự'),
    autoCancelAffectedBookings: z.boolean(),
  })
  .refine((v) => new Date(v.endLocal).getTime() > new Date(v.startLocal).getTime(), {
    message: 'Thời điểm kết thúc phải sau thời điểm bắt đầu',
    path: ['endLocal'],
  });

export type MaintenanceBlockFormValues = z.infer<typeof maintenanceBlockSchema>;
