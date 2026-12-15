# eFiling – Hệ thống nộp và xử lý đơn đăng ký nhãn hiệu trực tuyến

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-Web%20API-512BD4?logo=dotnet&logoColor=white)
![EF Core 10](https://img.shields.io/badge/EF%20Core-10-512BD4)
![MySQL 8.4](https://img.shields.io/badge/MySQL-8.4-4479A1?logo=mysql&logoColor=white)
![JWT](https://img.shields.io/badge/Auth-JWT%20Bearer-000000?logo=jsonwebtokens&logoColor=white)
![OpenAPI](https://img.shields.io/badge/OpenAPI-Swagger%20UI-85EA2D?logo=swagger&logoColor=black)
![QuestPDF](https://img.shields.io/badge/PDF-QuestPDF-C8102E)
![xUnit](https://img.shields.io/badge/Test-xUnit-512BD4)
![Docker](https://img.shields.io/badge/Docker-Compose-2496ED?logo=docker&logoColor=white)

REST API cho quy trình đăng ký nhãn hiệu: công dân lập và nộp đơn, nộp phí qua mã QR, chuyên viên thẩm định rồi cấp hoặc từ chối; đơn được cấp có quyết định PDF ký số.

## Chức năng

- **Đăng ký, đăng nhập** bằng JWT với hai vai trò: công dân (`Citizen`) và chuyên viên (`Officer`).
- **Quản lý đơn:** tạo, sửa, xóa đơn nháp; danh sách có phân trang và lọc theo trạng thái; công dân chỉ thấy đơn của mình.
- **Cấp số đơn** dạng `4-2026-00001` khi nộp, không trùng kể cả khi nhiều người nộp cùng lúc; số đánh lại từ đầu mỗi năm.
- **Thu phí:** mỗi đơn nộp có một khoản phí và chuỗi VietQR; ngân hàng báo kết quả qua webhook có chữ ký HMAC-SHA256, gọi lặp không bị ghi nhận hai lần.
- **Thẩm định:** chuyên viên xem hàng đợi các đơn đã nộp, bắt đầu thẩm định, cấp hoặc từ chối (bắt buộc có lý do).
- **Lịch sử và nhật ký:** mỗi lần đổi trạng thái được ghi vào lịch sử của đơn (chủ đơn xem được); đăng ký, đăng nhập, thao tác trên đơn, thanh toán và thẩm định được ghi vào nhật ký thao tác trong database.
- **Quyết định ký số:** khi cấp, hệ thống sinh PDF quyết định, ký RSA SHA-256 và lưu cùng giao dịch với việc đổi trạng thái.
- **Tra cứu công khai** theo số đơn, tải PDF quyết định và xác minh chữ ký mà không cần đăng nhập.

## Công nghệ

| Thành phần | Lựa chọn |
|---|---|
| Nền tảng | .NET 10, ASP.NET Core Web API (controller) |
| Dữ liệu | EF Core 10, MySQL 8.4 (`MySql.EntityFrameworkCore`) |
| Xác thực | JWT Bearer (HS256), `PasswordHasher` |
| PDF | QuestPDF (giấy phép Community) |
| Ký số | `System.Security.Cryptography`: RSA 2048, SHA-256, chứng thư X.509 |
| Tài liệu API | OpenAPI + Swagger UI |
| Kiểm thử | xUnit, `WebApplicationFactory`, MySQL thật |
| Đóng gói | Docker, Docker Compose |

## Chạy bằng Docker

Cần Docker (Docker Desktop hoặc tương đương).

```bash
docker compose up --build
```

Lệnh dựng image API, chạy MySQL, chờ MySQL sẵn sàng rồi chạy API. API tự tạo bảng khi khởi động. Mở Swagger UI tại <http://localhost:8080/swagger>.

- Dừng: `Ctrl+C`, hoặc `docker compose down`. Dữ liệu và chứng thư ký nằm trong volume nên còn nguyên ở lần chạy sau.
- Xóa sạch dữ liệu: `docker compose down -v` (xóa cả volume, **không khôi phục được**).
- Đổi cổng: tạo tệp `.env` từ `.env.example` rồi sửa `API_PORT` và `MYSQL_PORT`.

Cấu hình trong `docker-compose.yml` là **cấu hình demo**: chạy ở môi trường `Development` để có Swagger, tài khoản chuyên viên mẫu và ngân hàng giả lập. Mọi mật khẩu, khóa và secret trong repo là giá trị giả dành cho môi trường phát triển.

## Chạy khi phát triển

Cần .NET SDK 10.0.201 trở lên (xem `global.json`) và Docker.

```bash
docker compose up -d mysql
dotnet tool install --global dotnet-ef
dotnet ef database update --project src/EFiling.Api
dotnet run --project src/EFiling.Api
```

- MySQL chạy trong container, nghe ở cổng 3307 của máy.
- `dotnet ef database update` tạo hoặc cập nhật bảng theo migration (bỏ qua bước cài `dotnet-ef` nếu đã có).
- API chạy ở <http://localhost:5141>, Swagger UI ở <http://localhost:5141/swagger>.
- Chứng thư ký được tự sinh ở lần chạy đầu vào `src/EFiling.Api/.local/signing.pfx` (git bỏ qua).

Chạy kiểm thử (cần MySQL đang chạy):

```bash
dotnet test
```

Kiểm thử tự tạo database `efiling_test`, áp migration, chạy rồi xóa database đó; không ảnh hưởng đến database `efiling`. Đổi chuỗi kết nối kiểm thử bằng biến môi trường `EFILING_TEST_CONNECTION`.

## Tài khoản mẫu

Ở môi trường `Development`, khi khởi động API tạo sẵn một chuyên viên nếu chưa có:

| Email | Mật khẩu | Vai trò |
|---|---|---|
| `officer@example.com` | `MatKhauChuyenVien1` | Officer |

Tài khoản công dân tạo bằng `POST /api/auth/register`. Không có API tạo chuyên viên.

## Trạng thái đơn

```mermaid
stateDiagram-v2
    [*] --> Draft: tạo đơn
    Draft --> PendingPayment: nộp đơn (cấp số, tạo khoản phí)
    PendingPayment --> Paid: ngân hàng báo đã nhận tiền
    Paid --> UnderReview: chuyên viên bắt đầu thẩm định
    UnderReview --> Approved: cấp (sinh và ký quyết định)
    UnderReview --> Rejected: từ chối (có lý do)
    Approved --> [*]
    Rejected --> [*]
```

Chuyển trạng thái sai quy tắc trả 409. Đơn chỉ sửa và xóa được khi còn `Draft`.

## Luồng thu phí và cấp quyết định

```mermaid
sequenceDiagram
    actor C as Công dân
    participant API
    participant DB as MySQL
    participant B as Ngân hàng
    actor O as Chuyên viên

    C->>API: POST /api/applications/{id}/submit
    API->>DB: cấp số đơn, tạo khoản phí (một transaction)
    C->>API: GET /api/applications/{id}/payment
    API-->>C: số tiền, mã thanh toán, chuỗi VietQR
    B->>API: POST /api/webhooks/bank (X-Signature: sha256=...)
    API->>API: kiểm chữ ký HMAC trên nội dung gốc
    API->>DB: Payment Pending → Paid (chỉ một request được ghi nhận), đơn → Paid
    API-->>B: 200 Confirmed hoặc AlreadyProcessed
    O->>API: POST /api/review/applications/{id}/start
    O->>API: POST /api/review/applications/{id}/approve
    API->>API: sinh PDF, băm SHA-256, ký RSA
    API->>DB: lưu quyết định và đổi trạng thái (một transaction)
```

## Kịch bản demo trên Swagger

Chạy bằng Docker rồi mở <http://localhost:8080/swagger> (khi chạy bằng `dotnet run` thì cổng là 5141).

1. `POST /api/auth/register` với `{"email": "mai@example.com", "password": "MatKhau123", "fullName": "Nguyễn Thị Mai"}`.
2. `POST /api/auth/login` cùng email và mật khẩu; sao chép `accessToken` và nhập vào hộp thoại **Authorize**.
3. `POST /api/applications` với `{"trademarkName": "Sen Vàng", "niceClasses": "30,43", "applicantName": "Nguyễn Thị Mai", "applicantAddress": "Hà Nội"}`; ghi lại `id`.
4. `POST /api/applications/{id}/submit`: đơn có `applicationNumber` (ví dụ `4-2026-00001`) và trạng thái `PendingPayment`.
5. `GET /api/applications/{id}/payment`: khoản phí `Pending`, số tiền 1.000.000 đồng, mã thanh toán bằng số đơn, chuỗi `qrContent` (dùng bất kỳ công cụ tạo QR nào để hiển thị mã).
6. `POST /api/dev/bank-simulator/{id}/pay` với body `{}`: kết quả `Confirmed`. Gọi lại lần nữa: `AlreadyProcessed`, không ghi nhận thêm. Xem lại bước 5: khoản phí `Paid`.
7. `POST /api/auth/login` bằng tài khoản chuyên viên mẫu; nhập lại token mới ở **Authorize**.
8. `POST /api/review/applications/{id}/start`, rồi `POST /api/review/applications/{id}/approve` với body `{}`: đơn `Approved`.
9. Không cần token: `GET /api/public/applications/4-2026-00001` trả về số quyết định `QD-4-2026-00001`; `GET /api/public/decisions/4-2026-00001/pdf` tải quyết định; `GET /api/public/decisions/4-2026-00001/verify` trả `"valid": true`.
10. Đăng nhập lại bằng công dân: `GET /api/applications/{id}/history` trả về năm lần đổi trạng thái.

## Giao diện demo (phụ)

Thư mục [`frontend-demo`](frontend-demo/README.md) có một trang web tĩnh để quan sát luồng nghiệp vụ trực quan hơn Swagger. Đây là **phần phụ, không thuộc công nghệ hay phạm vi của dự án**; dự án chính là backend này.

## Endpoint

| Method | Đường dẫn | Ai được gọi |
|---|---|---|
| POST | `/api/auth/register` | công khai |
| POST | `/api/auth/login` | công khai |
| POST | `/api/applications` | Citizen |
| GET | `/api/applications?status=&page=&size=` | Citizen (đơn của mình) |
| GET | `/api/applications/{id}` | Citizen (chủ đơn) |
| PUT | `/api/applications/{id}` | Citizen (chủ đơn, đơn `Draft`) |
| DELETE | `/api/applications/{id}` | Citizen (chủ đơn, đơn `Draft`) |
| POST | `/api/applications/{id}/submit` | Citizen (chủ đơn) |
| GET | `/api/applications/{id}/payment` | Citizen (chủ đơn) |
| GET | `/api/applications/{id}/history` | Citizen (chủ đơn) |
| GET | `/api/review/applications?status=&page=&size=` | Officer |
| POST | `/api/review/applications/{id}/start` | Officer |
| POST | `/api/review/applications/{id}/approve` | Officer |
| POST | `/api/review/applications/{id}/reject` | Officer |
| POST | `/api/webhooks/bank` | ngân hàng (xác thực bằng chữ ký HMAC) |
| POST | `/api/dev/bank-simulator/{id}/pay` | người đã đăng nhập; chỉ có ở `Development` |
| GET | `/api/public/applications/{applicationNumber}` | công khai |
| GET | `/api/public/decisions/{applicationNumber}/pdf` | công khai |
| GET | `/api/public/decisions/{applicationNumber}/verify` | công khai |

Lỗi trả về theo chuẩn `ProblemDetails`, thông báo bằng tiếng Việt. Xem đơn của người khác trả 404.

## Cơ chế chính

**Cấp số đơn.** Bảng `ApplicationCounters` giữ số cuối cùng của mỗi năm. Khi nộp đơn, trong một transaction, hệ thống khóa dòng của năm bằng `SELECT … FOR UPDATE`, tăng số, gán cho đơn rồi mới commit; request khác phải chờ khóa nên không thể lấy trùng số. Kiểm thử tích hợp nộp 100 đơn song song và kiểm tra các số cấp ra đủ từ 1 đến 100, không trùng, không thiếu.

**Webhook ngân hàng.** Header `X-Signature: sha256=<hex>` là HMAC-SHA256 của nguyên văn body với secret chung; sai hoặc thiếu chữ ký trả 401. Khoản phí chỉ chuyển sang `Paid` bằng câu `UPDATE … WHERE Status = 'Pending'`, nên khi cùng một thông báo đến nhiều lần chỉ một lần được ghi nhận; các lần sau vẫn trả 200 (`AlreadyProcessed`) để ngân hàng không gửi lại. Số tiền không khớp trả 400; mã giao dịch ngân hàng là duy nhất.

**Ký số quyết định.** PDF được sinh đúng một lần; hệ thống lưu nguyên các byte đó, mã băm SHA-256, chữ ký RSA (đệm PKCS#1 v1.5) và chứng thư công khai. Xác minh băm lại file đang lưu, so với mã băm đã lưu, rồi kiểm chữ ký bằng chứng thư; chỉ cần thay đổi một byte là xác minh không hợp lệ.

## Kiểm thử

Dự án có 222 ca kiểm thử (xUnit) trong `tests/EFiling.Tests`. Phần lớn là kiểm thử tích hợp: dựng cả API bằng `WebApplicationFactory`, gọi HTTP thật và dùng MySQL thật (không dùng database giả trong bộ nhớ), nên các câu SQL như `SELECT … FOR UPDATE` và `UPDATE … WHERE Status = 'Pending'` cũng được kiểm.

| Nhóm | Nội dung kiểm |
|---|---|
| Xác thực và phân quyền | Đăng ký, đăng nhập, email trùng không phân biệt hoa thường, mật khẩu lưu dạng băm; công dân không xem, sửa, xóa được đơn của người khác (trả 404 và dữ liệu giữ nguyên); công dân không gọi được API chuyên viên |
| Quản lý đơn | Tạo, sửa, xóa đơn nháp; dữ liệu sai trả 400 kèm lỗi theo trường; phân trang và lọc theo trạng thái; sửa hoặc xóa đơn đã nộp trả 409 |
| Quy tắc chuyển trạng thái | Chỉ các bước chuyển đã định nghĩa được phép; trạng thái cuối không chuyển tiếp được; mọi lần đổi trạng thái đều ghi lịch sử |
| Cấp số đơn và ghi đồng thời | Số đơn tăng liên tục, đánh lại mỗi năm; 100 request nộp đồng thời cho số liên tục, không trùng, không thiếu; hai request nộp cùng một đơn chỉ một cái thành công; ghi đè đồng thời lên một đơn bị phát hiện (khóa lạc quan theo phiên bản) |
| Thu phí | Khoản phí, mã thanh toán và chuỗi VietQR (kể cả CRC16); webhook sai hoặc thiếu chữ ký bị từ chối và không đổi gì; gọi lặp không ghi nhận hai lần; số tiền không khớp trả 400 |
| Thẩm định và cấp quyết định | Hàng đợi chuyên viên; bắt đầu, cấp, từ chối (bắt buộc có lý do); mỗi đơn cấp ra đúng một quyết định, lưu băm SHA-256 và chữ ký kiểm được bằng chứng thư đã lưu; từ chối không tạo quyết định |
| Ký số | Ký rồi xác minh đúng; đổi một byte dữ liệu hoặc chữ ký, hoặc dùng chứng thư khác thì xác minh không hợp lệ; chứng thư tự sinh ở `Development` và báo lỗi nếu thiếu ở môi trường khác; HMAC đối chiếu với vector kiểm thử đã công bố |
| Tra cứu công khai | Không cần token; chỉ trả các trường công khai; tải đúng byte PDF đã lưu; sửa một byte của PDF thì xác minh báo không hợp lệ |
| Nhật ký thao tác | Đăng ký, đăng nhập (thành công và thất bại), thao tác trên đơn, thanh toán và thẩm định đều có dòng nhật ký |
| Khởi động và toàn luồng | Khởi động với cờ `Database:MigrateOnStartup` trên database trống thì tự áp migration và tạo chuyên viên mẫu; hai kịch bản đầu-cuối: nộp, thanh toán, thẩm định, cấp và xác minh quyết định, và luồng bị từ chối |

## Cấu trúc thư mục

```text
src/EFiling.Api/
  Controllers/   nhận request, trả response
  Services/      nghiệp vụ
  Data/          DbContext, migration, dữ liệu mẫu
  Entities/      bảng dữ liệu
  Dtos/          dữ liệu vào và ra của API
  Workflow/      quy tắc chuyển trạng thái
  Security/      JWT, người dùng hiện tại, chữ ký webhook
  Payments/      cấu hình phí, chuỗi VietQR
  Signing/       sinh PDF, chứng thư, ký và xác minh
  Middleware/    xử lý lỗi tập trung
  Exceptions/    lỗi nghiệp vụ, đổi thành mã HTTP ở middleware
  OpenApi/       khai báo đăng nhập Bearer cho Swagger
tests/EFiling.Tests/   kiểm thử đơn vị và tích hợp
frontend-demo/         giao diện demo phụ (HTML/JS thuần, không thuộc dự án chính)
```

## Giới hạn hiện có

- Ngân hàng là giả lập; chuỗi VietQR dùng mã ngân hàng và số tài khoản giả.
- Chữ ký lưu tách rời khỏi PDF (không phải chữ ký PAdES nhúng trong file); chứng thư là chứng thư tự ký dành cho thử nghiệm.
- Xác minh dùng chứng thư lưu cùng quyết định, chưa đối chiếu với danh sách chứng thư tin cậy.
- API công khai chưa giới hạn tần suất gọi.
- Webhook chưa kiểm tra thời điểm gửi; gửi lại thông báo cũ chỉ được xử lý như lần gọi lặp.
- Tài khoản chuyên viên chỉ được tạo bằng dữ liệu mẫu ở môi trường Development; chưa có chức năng quản trị tài khoản.
- JWT không có refresh token; hết hạn sau 60 phút thì đăng nhập lại.
