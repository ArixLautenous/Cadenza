# Cadenza — High-Resolution Music & AI Stem Studio

Hệ thống nghe nhạc độ phân giải cao **Cadenza** với thiết kế **Dark Audiophile Luxury**, hỗ trợ **Live Karaoke Stem Mixing (Beat/Vocal)**, **Phòng Thí Nghiệm Mashup 2 Deck** và **Bộ chỉnh âm Equalizer 10 băng tần xử lý DSP thời gian thực** trên cả **Windows (WinUI 3)** và **Web (React + TypeScript)**.

---

## 1. Cấu trúc dự án

| Thành phần | Công nghệ | Vai trò |
|---|---|---|
| `RX Server/` | ASP.NET Core 10 Web API, EF Core 10 | REST API, JWT Auth, Stream đa chất lượng (`128kbps` / `256kbps AAC` / `Lossless`), tách nhạc AI, Dual-DB (`SQLite` dev / `PostgreSQL` Supabase) |
| `Shared/` | .NET 10 Class Library | DTOs & Enums dùng chung giữa `RX Server` và `RX_Client_WinUI` |
| `RX_Client_WinUI/` | WinUI 3 Unpackaged (.NET 10), `NAudio`, `CommunityToolkit.Mvvm` | Ứng dụng Desktop Windows gốc (Mica Backdrop, DSP 10-band BiQuadFilter, Live Karaoke Stem, Mashup 2 Deck) |
| `RX_Client_Web/` | React 19, TypeScript, Vite, Tailwind CSS v4, Web Audio API | Ứng dụng Web SPA (`http://localhost:5173`), phát nhạc liên tục không ngắt trang, DSP 10-band BiquadFilterNode, Live Karaoke & Mashup |

---

## 2. Những nâng cấp tầng Database & Backend đã xử lý

1. **Gỡ bỏ hoàn toàn cú pháp T-SQL SQL Server**: Loại bỏ các câu lệnh `ExecuteSqlRaw` dùng `sys.columns` / `OBJECT_ID` / `NVARCHAR(MAX)` / `DATETIME2` trong `DbInitializer.cs` vốn gây crash trên PostgreSQL / Supabase.
2. **Sửa lỗi khóa ngoại ẩn (Shadow FK)**:
   - Khai báo tường minh `Album.Artist` ↔ `User.Albums` trong `AppDbContext.cs` (không còn sinh cột dư `UserId`).
   - Khai báo tường minh `Song.Uploader` ↔ `Song.UploadedById` (không còn sinh cột dư `UploaderId`).
3. **Chuẩn hóa `DateTime.UtcNow` & Kiểu dữ liệu PostgreSQL**: Toàn bộ cột ngày giờ ánh xạ sạch sang `timestamp with time zone`, số tiền `numeric(18,2)`, bổ sung đầy đủ Index (`Username` unique, `(PlaylistId, SongId)` unique, FK indexes).
4. **Sửa package .NET 10**: Gỡ thẻ `<ProjectionReference>` lỗi trong `RX_Server.csproj`, nâng `Npgsql.EntityFrameworkCore.PostgreSQL` lên `10.0.0` khớp `Microsoft.EntityFrameworkCore` `10.0.1`, thêm `Microsoft.EntityFrameworkCore.Sqlite` `10.0.1`.
5. **Dual-DB thông minh (`Auto` / `Sqlite` / `Postgres`)**:
   - Khi chưa có chuỗi kết nối Supabase thật (hoặc `DB_PROVIDER=Sqlite`), Server tự tạo `cadenza_dev.db` và tự động seed toàn bộ dữ liệu mẫu.
   - Khi điền `DB_CONNECTION_STRING` của Supabase vào `RX Server/.env`, Server tự chuyển sang `UseNpgsql` + `Database.Migrate()`, hỗ trợ cả chuỗi `postgresql://...` URI lẫn Supabase Transaction Pooler cổng `6543` (`Max Auto Prepare=0;No Reset On Close=true`).
6. **CORS cho Web Audio API & HTTP Dev mượt mà**: Đưa `UseCors` lên trước `UseStaticFiles` kèm header `Access-Control-Allow-Origin: *` và tắt ép redirect HTTPS khi chạy `Development` để cả `NAudio` và `Web Audio API` đọc stream và file stem `.wav` ổn định.
7. **Seed dữ liệu thật từ `wwwroot`**: Tự động liên kết toàn bộ **11 bài nhạc đa chất lượng** (`5, 6, 9, 13, 14, 16, 17, 19, 20, 22, 27`) và **3 bộ stem Beat/Vocal/Lyrics AI** (`20, 22, 27`) có sẵn trong `RX Server/wwwroot`.

---

## 3. Tài khoản mẫu để trải nghiệm ngay

Tất cả tài khoản mẫu dùng chung mật khẩu: **`12345678`**

| Tài khoản | Vai trò | Gói cước | Quyền hạn |
|---|---|---|---|
| `artist` | Producer (đã xác minh) | **Audiophile** (`1411 kbps`) | Nghe Lossless, mở khóa bài độc quyền, truy cập **Artist Studio** |
| `pro` | Người nghe | **Like a Pro** (`256 kbps AAC`) | Nghe chất lượng cao, Karaoke Stem AI, Mashup, Equalizer 10 băng tần |
| `listener` | Người nghe | **Standard** (`128 kbps MP3`) | Trải nghiệm cơ bản (có nút nâng cấp gói mô phỏng) |

---

## 4. Hướng dẫn chạy nhanh ở máy local

### Cách nhanh nhất (chạy cả Backend + Web trong 1 lệnh)
```powershell
.\start-cadenza.ps1
```
- Web Dev (hot reload + Vite proxy `/api`): `http://localhost:5173`
- Mở trực tiếp từ Backend (`RX Server` tự phục vụ `RX_Client_Web/dist` cùng origin): `http://localhost:5158`
- Swagger UI: `http://localhost:5158/swagger`
- Health Check API: `http://localhost:5158/api/health`

### Chạy thủ công từng phần

### Bước 1: Khởi động Backend (`RX Server` — cổng `5158`)
```powershell
dotnet run --project "RX Server/RX_Server.csproj" --launch-profile http
```
Swagger UI: `http://localhost:5158/swagger`

> Muốn ép chạy SQLite tạm ngay cả khi `.env` có cấu hình khác:
> ```powershell
> $env:DB_PROVIDER="Sqlite"
> dotnet run --project "RX Server/RX_Server.csproj" --launch-profile http
> ```

### Bước 2: Khởi động giao diện Web (`RX_Client_Web` — cổng `5173`)
```powershell
cd RX_Client_Web
npm install
npm run dev
```
Truy cập: `http://localhost:5173`

### Bước 3: Build & chạy ứng dụng Desktop WinUI 3 (`RX_Client_WinUI`)
```powershell
dotnet build RX.slnx
dotnet run --project "RX_Client_WinUI/RX_Client_WinUI.csproj"
```

---

## 5. Hướng dẫn liên kết Supabase PostgreSQL về sau

Khi bạn đã tạo Project trên [Supabase](https://supabase.com/), chọn **1 trong 2 cách**:

### Cách A: Tự động qua EF Core Migrations (Khuyến nghị)
1. Sao chép chuỗi kết nối từ **Supabase Dashboard → Connect → Connection string** (khuyên dùng **Transaction Pooler cổng `6543`** hoặc **Session / Direct cổng `5432`**).
2. Mở file `RX Server/.env` (tham khảo mẫu trong `RX Server/.env.example`) và điền:
   ```env
   DB_PROVIDER=Postgres
   DB_CONNECTION_STRING=postgresql://postgres.[PROJECT-REF]:[PASSWORD]@aws-0-[REGION].pooler.supabase.com:6543/postgres
   JWT_KEY=<chuoi-ngau-nhien-toi-thieu-32-ky-tu>
   # Tuỳ chọn cho tính năng gửi mail quên mật khẩu:
   SMTP_HOST=smtp.gmail.com
   SMTP_PORT=587
   SMTP_USER=
   SMTP_PASS=
   ```
3. Khởi động lại `RX Server`. Ứng dụng sẽ tự động:
   - Chuẩn hóa chuỗi kết nối (tự bật `SSL Mode=Require`, và tự cấu hình `Max Auto Prepare=0;No Reset On Close=true` nếu dùng cổng `6543`).
   - Chạy migration `InitialSupabaseSchema` để tạo toàn bộ bảng & index chuẩn PostgreSQL.
   - Chạy `DbInitializer.Seed()` và đồng bộ lại PostgreSQL sequences (`setval`) cho các ID đã seed.

### Cách B: Tạo bảng thủ công trên Supabase SQL Editor
1. Mở **Supabase Dashboard → SQL Editor**.
2. Dán toàn bộ nội dung file [RX Server/Database/supabase_init.sql](RX%20Server/Database/supabase_init.sql) và bấm **Run** (script dạng idempotent nên chạy lại nhiều lần đều an toàn).
3. Cập nhật `DB_PROVIDER=Postgres` và `DB_CONNECTION_STRING` trong `RX Server/.env` rồi khởi động Server.

---

## 6. Ghi chú về Migrations PostgreSQL

Dự án cấu hình `PostgresDesignTimeDbContextFactory.cs` để mọi migration sinh ra luôn là thuần PostgreSQL:
```powershell
dotnet tool run dotnet-ef migrations add <TenMigration> --project "RX Server/RX_Server.csproj" --output-dir Migrations
dotnet tool run dotnet-ef migrations script --idempotent --project "RX Server/RX_Server.csproj" --output "RX Server/Database/supabase_init.sql"
```
