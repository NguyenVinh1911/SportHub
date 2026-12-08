# SportHub — Hệ thống Đặt sân Thể thao Trực tuyến

SportHub là nền tảng quản lý và đặt sân thể thao trực tuyến (bóng đá 5/7/11 người, cầu lông, bóng chuyền), xây dựng theo chuẩn Enterprise với **.NET 10 (Clean Architecture + CQRS + MediatR + EF Core 10)** và **React 19 + TypeScript (Strict) + Tailwind CSS v4 + TanStack Query**.

## Kiến trúc Solution

- `src/Domain`: Entities, Value Objects (`Money`, `TimeRange`, `PhoneNumber`, `BookingCode`), Enums, Domain Events (`IDomainEvent`), `Result<T>` / `Error`. Không phụ thuộc EF Core hay MediatR.
- `src/Application`: Vertical slices theo Feature (`Auth`, `Venues`, `Courts`, `AddOnServices`, `Bookings`, `Payments`, `Staff`, `Admin`), Pipeline Behaviors (`Logging`, `Validation`, `Authorization`, `Performance`, `Transaction`, `Caching`), `DomainEventNotification<T>`.
- `src/Infrastructure`: `ApplicationDbContext` (PostgreSQL via Npgsql), Fluent API `IEntityTypeConfiguration<T>`, `SoftDeleteSaveChangesInterceptor`, `AuditableEntitySaveChangesInterceptor`, ASP.NET Core Identity + JWT + Refresh Token, `MockPaymentGateway` (HMAC-SHA256), `ExpiredBookingCleanupService` (`BackgroundService`), `DevEmailSender` (MailKit SMTP hoặc log có cấu trúc), `CatalogSeeder` & `DatabaseInitializer`.
- `src/WebApi`: Controllers (`/api/v1/*`), `GlobalExceptionMiddleware` (RFC 9457 ProblemDetails), Serilog, OpenTelemetry, Rate Limiting, Health Checks (`/health/live`, `/health/ready`), OpenAPI + Scalar.
- `frontend/`: React + Vite + TypeScript strict, `axios` single-flight refresh token (`lib/http.ts`), React Hook Form + Zod, TanStack Query, Vitest + React Testing Library + MSW.
- `tests/`: `Domain.UnitTests`, `Application.UnitTests` (kèm Architecture Tests), `Infrastructure.IntegrationTests`, `WebApi.IntegrationTests`.
- `docs/superpowers/specs/2026-12-08-sporthub-dat-san-the-thao/`: Bộ tài liệu đặc tả HTML nhiều trang và ADR.

## Các tính năng đã triển khai (Lát 1–6)

1. **Lát 1 — Nền tảng & Xác thực:** Đăng ký khách hàng, đăng nhập JWT + Refresh Token xoay vòng, phân quyền Policy (`Customer`, `StaffOrAdmin`, `AdminOnly`).
2. **Lát 2 — Danh mục & Lịch trống:** Cụm sân (`Venues`), sân (`Courts`), lọc theo khu vực/môn/ngày/khung giờ, xem lưới slot 30/60 phút theo thời gian thực (`Available`, `Held`, `Booked`, `Maintenance`), bảng giá theo khung giờ, dịch vụ đi kèm.
3. **Lát 3 — Đặt sân COD mặc định & Chống trùng:** Tạo đơn đặt sân tối thiểu 60 phút, mặc định phương thức `Cod` (`PendingConfirmation`), chọn dịch vụ đi kèm, áp dụng tối đa 1 mã khuyến mãi, snapshot giá, `Idempotency-Key`, chống double-booking bằng Filtered Unique Index trên `BookingSlots` + `RowVersion`.
4. **Lát 4 — Thanh toán Online (Mock) & Tự nhả slot 15 phút:** Khởi tạo thanh toán online (`PendingPayment`), trang cổng giả lập `/payments/mock-gateway`, webhook IPN xác thực chữ ký HMAC (`/api/v1/payments/ipn/mock`), `ExpiredBookingCleanupService` tự chuyển đơn quá hạn 15 phút sang `Expired` và giải phóng slot.
5. **Lát 5 — Vận hành Staff & Hủy/Đổi lịch:** Khách hàng xem lịch sử, gửi yêu cầu hủy (tính hoàn tiền 100% / 50% / 0% theo mốc 24h/4h) và đổi lịch (tối đa 1 lần trước ≥ 24h); Staff xác nhận/từ chối đơn COD, check-in, hoàn tất (ghi nhận thu tiền COD), no-show, duyệt hủy/đổi (kèm tùy chọn hủy ngoại lệ hoàn 100%), khóa bảo trì sân và xem đơn bị ảnh hưởng.
6. **Lát 6 — Quản trị Admin & Báo cáo:** CRUD cụm sân, sân, lịch mở cửa, quy tắc giá, dịch vụ đi kèm, khuyến mãi, quản lý & khóa/mở tài khoản Staff, báo cáo doanh thu COD vs Online và top sân.

## Hướng dẫn cấu hình & chạy cục bộ

### 1. Yêu cầu môi trường
- [.NET 10 SDK](https://dotnet.microsoft.com/)
- Node.js LTS & npm (hoặc pnpm)
- PostgreSQL 16+ (cho môi trường chạy thật; các integration test dùng `WebApplicationFactory` với EF Core InMemory)

### 2. Cấu hình Backend (User Secrets — không commit secret)

Mặc định ở `Development`, `appsettings.Development.json` đang bật `"Database:UseInMemory": true` để có thể chạy demo ngay với dữ liệu seed mẫu mà chưa cần cài/mở PostgreSQL (dữ liệu chỉ lưu trong RAM). Nếu muốn dùng PostgreSQL thật, đặt `"Database:UseInMemory": false` và cấu hình `ConnectionStrings:DefaultConnection` trong `User Secrets`.

```bash
cd src/WebApi
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=sporthub;Username=postgres;Password=YOUR_PASSWORD"
dotnet user-secrets set "Jwt:SecretKey" "YOUR_DEV_JWT_SECRET_KEY_AT_LEAST_32_CHARACTERS_LONG"
dotnet user-secrets set "SeedDevData:AdminEmail" "admin@sporthub.local"
dotnet user-secrets set "SeedDevData:AdminPassword" "Admin@12345"
dotnet user-secrets set "SeedDevData:StaffEmail" "staff@sporthub.local"
dotnet user-secrets set "SeedDevData:StaffPassword" "Staff@12345"
```

Dữ liệu mẫu từ `CatalogSeeder` sẽ tự seed 3 cụm sân (Quận 10, Bình Thạnh, TP. Thủ Đức), 7 sân, 5 dịch vụ đi kèm và 2 mã khuyến mãi (`GIAM10`, `CHAOBAN50K`) khi `SeedDevData:Enabled = true` (đã bật trong `appsettings.Development.json`).

### 3. Tạo migration (khi đã cài `dotnet-ef` và cấu hình PostgreSQL)

```bash
dotnet tool install --global dotnet-ef
dotnet ef migrations add InitialCreate -p src/Infrastructure -s src/WebApi
dotnet ef migrations script --idempotent -p src/Infrastructure -s src/WebApi -o initial.sql
```

### 4. Chạy Backend & Frontend

```bash
# Terminal 1: Backend WebApi (http://localhost:5151 | https://localhost:7055)
dotnet run --project src/WebApi

# Terminal 2: Frontend Vite (http://localhost:5173)
cd frontend
cp .env.example .env
npm install
npm run dev
```

Tài liệu OpenAPI & Scalar UI (chế độ Development): `http://localhost:5151/scalar/v1`.

## Cổng chất lượng (Quality Gates)

```bash
# Backend
dotnet build -warnaserror
dotnet test
dotnet format --verify-no-changes

# Frontend (trong thư mục frontend/)
npm run lint
npm run typecheck
npm test
npm run build
```
