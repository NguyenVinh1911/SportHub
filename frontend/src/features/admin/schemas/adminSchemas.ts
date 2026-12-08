import { z } from 'zod';

export const createVenueSchema = z.object({
  name: z.string().trim().min(2, 'Tên cụm sân tối thiểu 2 ký tự').max(150),
  address: z.string().trim().min(5, 'Địa chỉ tối thiểu 5 ký tự').max(250),
  district: z.string().trim().min(2, 'Quận/huyện tối thiểu 2 ký tự').max(80),
  phoneNumber: z.string().trim().max(20).optional().or(z.literal('')),
  description: z.string().trim().max(500).optional().or(z.literal('')),
});

export type CreateVenueFormValues = z.infer<typeof createVenueSchema>;

export const createCourtSchema = z.object({
  venueId: z.string().min(1, 'Vui lòng chọn cụm sân'),
  name: z.string().trim().min(2, 'Tên sân tối thiểu 2 ký tự').max(120),
  sportType: z.enum(['Football5', 'Football7', 'Football11', 'Badminton', 'Volleyball']),
  slotMinutes: z.enum(['30', '60']),
  defaultPricePerHour: z.coerce.number().min(0, 'Giá/giờ không được âm'),
  description: z.string().trim().max(500).optional().or(z.literal('')),
});

export type CreateCourtFormValues = z.infer<typeof createCourtSchema>;

export const addPricingRuleSchema = z
  .object({
    courtId: z.string().min(1, 'Vui lòng chọn sân'),
    dayType: z.enum(['Weekday', 'Weekend']),
    startTime: z.string().min(1),
    endTime: z.string().min(1),
    pricePerHour: z.coerce.number().min(0, 'Giá không âm'),
  })
  .refine((v) => v.endTime > v.startTime, {
    message: 'Giờ kết thúc phải sau giờ bắt đầu',
    path: ['endTime'],
  });

export type AddPricingRuleFormValues = z.infer<typeof addPricingRuleSchema>;

export const createServiceSchema = z.object({
  name: z.string().trim().min(2, 'Tên dịch vụ tối thiểu 2 ký tự').max(120),
  unitLabel: z.string().trim().min(1, 'Đơn vị tính bắt buộc').max(40),
  unitPrice: z.coerce.number().min(0, 'Đơn giá không âm'),
  description: z.string().trim().max(300).optional().or(z.literal('')),
});

export type CreateServiceFormValues = z.infer<typeof createServiceSchema>;

export const createPromotionSchema = z
  .object({
    code: z.string().trim().min(3, 'Mã tối thiểu 3 ký tự').max(32),
    discountType: z.enum(['Percentage', 'FixedAmount']),
    discountValue: z.coerce.number().positive('Giá trị giảm phải > 0'),
    maxUses: z.coerce.number().int().positive('Lượt dùng tối đa > 0'),
    minOrderAmount: z.coerce.number().min(0, 'Đơn tối thiểu >= 0'),
    startDate: z.string().min(1, 'Chọn ngày bắt đầu'),
    endDate: z.string().min(1, 'Chọn ngày kết thúc'),
    description: z.string().trim().max(300).optional().or(z.literal('')),
  })
  .refine((v) => v.endDate > v.startDate, {
    message: 'Ngày kết thúc phải sau ngày bắt đầu',
    path: ['endDate'],
  });

export type CreatePromotionFormValues = z.infer<typeof createPromotionSchema>;

export const createStaffAccountSchema = z.object({
  fullName: z.string().trim().min(2, 'Họ tên tối thiểu 2 ký tự').max(120),
  email: z.string().trim().email('Email không hợp lệ'),
  phoneNumber: z
    .string()
    .trim()
    .regex(/^(\+84|0)[0-9]{8,10}$/, 'SĐT Việt Nam không hợp lệ'),
  password: z
    .string()
    .min(8, 'Mật khẩu tối thiểu 8 ký tự')
    .regex(/[A-Z]/, 'Cần ít nhất 1 chữ hoa')
    .regex(/[0-9]/, 'Cần ít nhất 1 chữ số'),
});

export type CreateStaffAccountFormValues = z.infer<typeof createStaffAccountSchema>;
