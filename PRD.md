# PRD: Hệ thống Dự báo Điểm Cuối Năm Rút Gọn
**Phiên bản:** 1.0
**Ngày tạo:** 2026-02-24
**Trạng thái:** ✅ COMPLETE — chờ `docker compose up --build` xác nhận AC-06/AC-07

---

## 1. Tổng quan sản phẩm

Xây dựng một hệ thống full-stack cho phép:
1. Import 180,000 bản ghi học sinh từ file CSV vào SQL Server.
2. Huấn luyện mô hình ML.NET (Regression) dựa trên dữ liệu năm 2022–2024.
3. Dự báo `DiemCuoiNam` cho 15,000 học sinh năm 2025 (dữ liệu chưa có nhãn).
4. Hiển thị dữ liệu phân trang, và kết quả dự báo trực quan trên giao diện React.

---

## 2. Kiến trúc hệ thống

```
┌─────────────────┐        ┌──────────────────────┐        ┌─────────────────┐
│   React Vite    │ HTTP   │  .NET 8 Web API       │  EF /  │  SQL Server     │
│   TailwindCSS   │◄──────►│  EF Core + ML.NET     │◄──────►│  (Docker)       │
│   Port: 3030    │        │  Port: 5050           │  Bulk  │  Port: 1433     │
└─────────────────┘        └──────────────────────┘  Copy  └─────────────────┘
```

**Docker Network:** `scorepred-net` (bridge)
Các service giao tiếp nội bộ qua tên service (không qua localhost).

---

## 3. Schema Cơ sở dữ liệu

### Database: `ScorePredictionDB`

#### Bảng `HocSinh`

| Cột | Kiểu | Ghi chú |
|---|---|---|
| `Id` | `INT IDENTITY(1,1)` | Primary Key |
| `MaHocSinh` | `NVARCHAR(10)` NOT NULL | Mã học sinh (HS000001 – HS015000) |
| `HoTen` | `NVARCHAR(100)` NOT NULL | Họ tên đầy đủ |
| `NamHoc` | `INT` NOT NULL | Năm học: 2022, 2023, 2024, 2025 |
| `MonHoc` | `NVARCHAR(50)` NOT NULL | Môn học: Toán, Ngoại ngữ, Văn |
| `DiemHK1` | `FLOAT` NOT NULL | Điểm học kỳ 1 (3.0 – 10.0) |
| `DiemCuoiNam` | `FLOAT` NULL | Điểm cuối năm (NULL nếu NamHoc = 2025) |
| `DiemDuBao` | `FLOAT` NULL | Điểm dự báo từ ML.NET (chỉ dùng cho 2025) |

**Indexes:**
```sql
CREATE INDEX IX_HocSinh_MaHocSinh ON HocSinh (MaHocSinh);
CREATE INDEX IX_HocSinh_NamHoc    ON HocSinh (NamHoc);
CREATE INDEX IX_HocSinh_MonHoc    ON HocSinh (MonHoc);
```

> **Lý do:** `MaHocSinh` được dùng để tra cứu theo học sinh; `NamHoc` được dùng để lọc tập huấn luyện (2022–2024) và tập dự báo (2025); `MonHoc` được dùng như feature trong ML.NET.

---

## 4. API Endpoints

Base URL: `http://localhost:5050/api`

| Method | Route | Mô tả | Request Body | Response |
|---|---|---|---|---|
| `POST` | `/data/import` | Import CSV → SQL Server (SqlBulkCopy). Idempotent (xóa dữ liệu cũ trước khi import). | — | `{ message, rowsImported }` |
| `GET` | `/hocsinh` | Lấy danh sách học sinh có phân trang. | Query: `page`, `pageSize`, `namHoc`, `monHoc` | `{ data[], total, page, pageSize }` |
| `GET` | `/hocsinh/{maHocSinh}` | Lấy tất cả bản ghi của 1 học sinh (4 năm × 3 môn). | — | `HocSinh[]` |
| `POST` | `/ml/train` | Huấn luyện lại mô hình ML.NET từ dữ liệu 2022–2024. | — | `{ message, rmse, rSquared }` |
| `POST` | `/ml/predict` | Dự báo DiemCuoiNam cho toàn bộ học sinh năm 2025 và lưu vào cột `DiemDuBao`. | — | `{ message, rowsPredicted }` |
| `GET` | `/ml/model-info` | Trả về thông tin mô hình (RMSE, R², ngày huấn luyện). | — | `{ rmse, rSquared, trainedAt }` |

---

## 5. ML.NET Training Flow

```
[Dữ liệu đầu vào]
  → Lọc NamHoc IN (2022, 2023, 2024)
  → Lọc DiemCuoiNam IS NOT NULL

[Feature Engineering]
  → DiemHK1          (số thực, giữ nguyên)
  → MonHoc           (chuỗi → One-Hot Encoding qua OneHotEncoding transform)

[Pipeline ML.NET]
  1. OneHotEncoding("MonHocEncoded", "MonHoc")
  2. Concatenate("Features", ["DiemHK1", "MonHocEncoded"])
  3. Trainer: FastTree Regression (hoặc SDCA nếu dataset nhỏ hơn expected)

[Đầu ra]
  → Label: DiemCuoiNam
  → Metrics: RMSE, R-Squared
  → Lưu model: /app/mlmodel/score_model.zip

[Dự báo]
  → Đọc toàn bộ bản ghi NamHoc = 2025
  → Chạy model.Predict(DiemHK1, MonHoc)
  → Clamp kết quả về [0.0, 10.0]
  → Cập nhật cột DiemDuBao vào DB
```

---

## 6. UI Layout (React + TailwindCSS)

```
┌────────────────────────────────────────────────────────────────────┐
│  HEADER: "Hệ thống Dự báo Điểm Cuối Năm"                          │
├─────────────────────┬──────────────────────────────────────────────┤
│  CONTROL PANEL      │  DATA TABLE                                  │
│                     │                                              │
│  [Import CSV]       │  MaHS | HoTen | NamHoc | Môn | HK1 | CN | DB│
│  [Train Model]      │  ─────────────────────────────────────────── │
│  [Predict 2025]     │  (rows...)                                   │
│                     │                                              │
│  Filter:            │  [← Prev]  Trang X / Y  [Next →]            │
│  - Năm học ▼        │                                              │
│  - Môn học ▼        │                                              │
│                     │                                              │
│  Model Info:        │                                              │
│  RMSE: —            │                                              │
│  R²:   —            │                                              │
│  Trained: —         │                                              │
└─────────────────────┴──────────────────────────────────────────────┘
```

**Luồng tương tác chính:**
1. Người dùng bấm **[Import CSV]** → gọi `POST /api/data/import` → hiển thị toast thành công/thất bại.
2. Người dùng bấm **[Train Model]** → gọi `POST /api/ml/train` → hiển thị RMSE và R² trong panel bên trái.
3. Người dùng bấm **[Predict 2025]** → gọi `POST /api/ml/predict` → reload bảng với `NamHoc=2025` → cột `DiemDuBao` được điền.
4. Bảng hỗ trợ lọc theo `NamHoc` và `MonHoc`, phân trang server-side (mặc định 50 dòng/trang).

---

## 7. Cấu trúc thư mục dự án

```
ScorePrediction/
├── PRD.md
├── DuLieu_DuBaoDiem.csv
├── docker-compose.yml
│
├── backend/                         ← .NET 8 Web API
│   ├── Dockerfile
│   ├── ScorePrediction.API.csproj
│   ├── Program.cs
│   ├── appsettings.json
│   ├── Data/
│   │   ├── AppDbContext.cs
│   │   ├── Migrations/
│   │   └── CsvImportService.cs      ← SqlBulkCopy logic
│   ├── Models/
│   │   └── HocSinh.cs
│   ├── Controllers/
│   │   ├── HocSinhController.cs
│   │   ├── DataController.cs
│   │   └── MlController.cs
│   ├── ML/
│   │   ├── TrainingData.cs          ← ML.NET input schema
│   │   ├── PredictionData.cs        ← ML.NET output schema
│   │   └── MlService.cs             ← Train + Predict logic
│   └── mlmodel/                     ← model.zip saved here
│
└── frontend/                        ← React + Vite + TailwindCSS
    ├── Dockerfile
    ├── index.html
    ├── vite.config.js
    ├── tailwind.config.js
    ├── package.json
    └── src/
        ├── main.jsx
        ├── App.jsx
        ├── api/
        │   └── apiClient.js
        └── components/
            ├── ControlPanel.jsx
            ├── DataTable.jsx
            └── Pagination.jsx
```

---

## 8. Docker Compose (Cấu hình cổng)

| Service | Image | Internal Port | External Port |
|---|---|---|---|
| `sqlserver` | `mcr.microsoft.com/mssql/server:2022-latest` | 1433 | 1433 |
| `backend` | Build từ `./backend/Dockerfile` | 8080 | **5050** |
| `frontend` | Build từ `./frontend/Dockerfile` | 80 | **3030** |

**Connection String (nội bộ Docker):**
```
Server=sqlserver,1433;Database=ScorePredictionDB;User Id=sa;Password=YourStrong@Passw0rd;TrustServerCertificate=True;
```

---

## 9. Checklist Triển khai

### 🗄️ Database
- [ ] DB-01: Khởi tạo SQL Server container trong Docker Compose
- [x] DB-02: Tạo migration EF Core → sinh bảng `HocSinh` với đầy đủ cột (dùng EnsureCreated)
- [x] DB-03: Tạo indexes trên `MaHocSinh`, `NamHoc`, `MonHoc`

### ⚙️ Backend
- [x] BE-01: Scaffold .NET 8 Web API project
- [x] BE-02: Cài đặt NuGet packages (EF Core, ML.NET, SqlClient)
- [x] BE-03: Tạo `HocSinh` model và `AppDbContext`
- [x] BE-04: Chạy EnsureCreated tại startup (với retry loop cho Docker)
- [x] BE-05: Implement `CsvImportService` dùng `SqlBulkCopy` (xử lý UTF-8 BOM, null DiemCuoiNam, batch 10k)
- [x] BE-06: Tạo `POST /api/data/import` endpoint
- [x] BE-07: Tạo `GET /api/hocsinh` endpoint có pagination + filter
- [x] BE-08: Tạo `GET /api/hocsinh/{maHocSinh}` endpoint
- [x] BE-09: Implement `MlService` — pipeline huấn luyện ML.NET (OneHotEncoding + FastTree)
- [x] BE-10: Implement `MlService` — logic dự báo + clamp + lưu DB (batch 500, ChangeTracker.Clear)
- [x] BE-11: Tạo `POST /api/ml/train` endpoint
- [x] BE-12: Tạo `POST /api/ml/predict` endpoint
- [x] BE-13: Tạo `GET /api/ml/model-info` endpoint
- [x] BE-14: Cấu hình CORS cho phép frontend (port 3030) gọi API

### 🎨 Frontend
- [x] FE-01: Scaffold React Vite project (Vite 7 + React 19)
- [x] FE-02: Cài đặt và cấu hình TailwindCSS v3 (tailwind.config.js + postcss.config.js + @tailwind directives)
- [x] FE-03: Tạo `apiClient.js` với base URL trỏ đến backend port 5050 (qua VITE_API_URL env var)
- [x] FE-04: Xây dựng `ControlPanel` với 3 nút: Import, Train, Predict (loading spinner, disabled khi đang xử lý)
- [x] FE-05: Xây dựng `DataTable` hiển thị đủ 7 cột với server-side pagination (50 dòng/trang)
- [x] FE-06: Xây dựng bộ lọc `NamHoc` và `MonHoc` trong ControlPanel, re-fetch khi thay đổi
- [x] FE-07: Hiển thị Model Info (RMSE, R², TrainingSamples, Trained At) sau khi Train
- [x] FE-08: Hiển thị toast notification (auto-dismiss 4.5s) cho Import/Train/Predict — success/error
- [x] FE-09: Highlight hàng năm 2025 (nền amber), hiển thị `DiemDuBao` bằng badge xanh lá, tự động chuyển filter sau Predict

### 🐳 DevOps
- [x] DO-01: Viết `Dockerfile` cho Backend (.NET 8 multi-stage build: sdk:8.0 → aspnet:8.0 + libgomp1)
- [x] DO-02: Viết `Dockerfile` cho Frontend (node:20-alpine build → nginx:stable-alpine serve + nginx.conf SPA routing)
- [x] DO-03: Viết `docker-compose.yml` với 3 service, custom ports (BE:5050, FE:3030, SQL:1433)
- [x] DO-04: `depends_on: sqlserver: condition: service_healthy` + sqlcmd healthcheck (interval 10s, retries 12, start_period 30s) + retry loop trong Program.cs (12×5s)
- [x] DO-05: Mount CSV `./DuLieu_DuBaoDiem.csv:/app/data/...:ro` (read-only) + named volume `mlmodel_data` cho model persistence
- [ ] DO-06: Kiểm tra toàn bộ stack chạy bằng `docker compose up --build` ← chạy khi user xác nhận

---

## 11. Feature Add-on: Export to Excel (v1.1)

### ⚙️ Backend
- [x] XL-BE-01: Cài đặt `ClosedXML` 0.105.0 NuGet package
- [x] XL-BE-02: Tạo `ScoresController` với route `/api/scores`
- [x] XL-BE-03: Implement `GET /api/scores/export-2025` — tạo .xlsx (header #1F4E79/white/bold, alternate row #EBF3FB, score colour-coding, freeze row 1, summary row), FileStreamResult ✅ Build 0 errors

### 🎨 Frontend
- [x] XL-FE-01: Thêm nút "Xuất Excel 2025" (màu emerald-600) vào `ControlPanel`, phân cách bằng dashed divider bên dưới Predict 2025
- [x] XL-FE-02: `api.exportExcel()` trong `apiClient.js` — fetch blob, ném Error nếu !res.ok, trả về `res.blob()`; `handleExport` trong App.jsx tạo Object URL + trigger hidden `<a>` + `URL.revokeObjectURL`
- [x] XL-FE-03: `xlExport` loading state, tất cả 4 nút disabled khi đang export, toast ✅/❌ — ✅ Build 0 errors

---

## 10. Acceptance Criteria

| # | Tiêu chí | Pass/Fail |
|---|---|---|
| AC-01 | `POST /api/data/import` nhập đúng 180,000 dòng, không bị duplicate | — |
| AC-02 | `POST /api/ml/train` trả về RMSE < 2.0 và R² > 0.5 | — |
| AC-03 | `POST /api/ml/predict` điền `DiemDuBao` cho đúng 45,000 bản ghi năm 2025 | — |
| AC-04 | `GET /api/hocsinh?page=1&pageSize=50` trả về đúng 50 dòng + tổng số | — |
| AC-05 | UI hiển thị bảng dữ liệu, phân trang hoạt động, 3 nút action hoạt động | — |
| AC-06 | `docker compose up --build` khởi động thành công, không lỗi port conflict | — |
| AC-07 | Frontend http://localhost:3030 truy cập được, Backend http://localhost:5050 truy cập được | — |
