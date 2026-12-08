import { z } from 'zod';

export const createBookingSchema = z.object({
  paymentMethod: z.enum(['Cod', 'Online']),
  promotionCode: z
    .string()
    .trim()
    .max(32, 'Mã khuyến mãi tối đa 32 ký tự')
    .optional()
    .or(z.literal('')),
  note: z.string().trim().max(500, 'Ghi chú tối đa 500 ký tự').optional().or(z.literal('')),
});

export type CreateBookingFormValues = z.infer<typeof createBookingSchema>;

export const cancelBookingSchema = z.object({
  reason: z
    .string()
    .trim()
    .min(3, 'Vui lòng nhập lý do hủy tối thiểu 3 ký tự')
    .max(400, 'Lý do hủy tối đa 400 ký tự'),
});

export type CancelBookingFormValues = z.infer<typeof cancelBookingSchema>;

export const rescheduleBookingSchema = z
  .object({
    targetDate: z.string().min(1, 'Vui lòng chọn ngày muốn đổi'),
    targetStartTime: z.string().min(1, 'Vui lòng chọn giờ bắt đầu'),
    targetEndTime: z.string().min(1, 'Vui lòng chọn giờ kết thúc'),
    reason: z
      .string()
      .trim()
      .min(3, 'Vui lòng nhập lý do đổi lịch tối thiểu 3 ký tự')
      .max(400, 'Lý do đổi lịch tối đa 400 ký tự'),
  })
  .refine((data) => data.targetEndTime > data.targetStartTime, {
    message: 'Giờ kết thúc phải sau giờ bắt đầu',
    path: ['targetEndTime'],
  });

export type RescheduleBookingFormValues = z.infer<typeof rescheduleBookingSchema>;
