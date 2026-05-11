# frontend-demo – giao diện demo phụ

> **Đây là phần phụ, không thuộc công nghệ hay phạm vi của dự án.**
> Dự án chính là backend `efiling-api` (C#, ASP.NET Core, EF Core, MySQL). Thư mục này chỉ để minh họa
> trực quan luồng của API khi demo.

Trang web tĩnh viết bằng HTML, CSS và JavaScript thuần: không framework, không npm, không bước build.

## Chạy

1. Chạy API ở môi trường `Development` (xem [README của API](../README.md)). Cách nhanh nhất:

   ```bash
   docker compose up --build
   ```

   API nghe ở <http://localhost:8080> (khi chạy bằng `dotnet run` thì là <http://localhost:5141>).

2. Phục vụ thư mục này bằng một web server tĩnh bất kỳ, ví dụ:

   ```bash
   cd frontend-demo
   python3 -m http.server 5500
   ```

3. Mở <http://localhost:5500>. Nếu API không chạy ở cổng 8080, sửa ô **API** ở góc trên bên trái (trình duyệt nhớ giá trị này).

Không mở trực tiếp file `index.html` bằng `file://`; hãy dùng web server như trên.

## Các màn hình

| Tab | Việc làm được |
|---|---|
| Công dân | Đăng ký hoặc đăng nhập, tạo, sửa, xóa đơn nháp, nộp đơn (nhận số đơn), xem mã VietQR, giả lập ngân hàng báo đã thanh toán (bấm lần hai để thấy `AlreadyProcessed`), xem lịch sử trạng thái |
| Chuyên viên | Xem hàng đợi, bắt đầu thẩm định, cấp (sinh PDF và ký số) hoặc từ chối kèm lý do; các nút luôn bấm được để thấy API trả 409 khi sai thứ tự |
| Tra cứu công khai | Tra cứu theo số đơn không cần đăng nhập, tải PDF quyết định, xác minh chữ ký |

Phần "Nhật ký request" ở cuối trang liệt kê từng lời gọi tới API và mã trạng thái HTTP, tiện để vừa demo vừa giải thích.

Nút **Tạo công dân demo** tự đăng ký một tài khoản ngẫu nhiên; nút **Đăng nhập chuyên viên mẫu** dùng tài khoản do API
tạo sẵn ở môi trường Development (xem mục "Tài khoản mẫu" trong README của API). Đây đều là dữ liệu giả.

## Ghi chú kỹ thuật

- **CORS:** API chỉ bật CORS ở môi trường `Development` và chỉ nhận origin từ `localhost` hoặc `127.0.0.1`
  (xem `Program.cs`). Ở môi trường khác trang này không gọi được API, và đó là chủ ý.
- **Mã QR:** trang chỉ hiển thị chuỗi VietQR dạng văn bản; dán vào công cụ tạo QR bất kỳ để xem mã (không dùng thư viện QR).
- **JWT:** lưu trong `sessionStorage` của tab; trang chỉ đọc phần payload để biết email và vai trò, không kiểm chữ ký (việc đó thuộc về API).
- **An toàn XSS:** mọi dữ liệu từ API đều đi qua hàm `esc()` trước khi đưa vào HTML.

## Cấu trúc

```text
index.html   khung trang
style.css    giao diện
core.js      tiện ích, trạng thái, gọi API, nạp dữ liệu
views.js     dựng HTML cho từng màn hình
actions.js   hành động của người dùng và gắn sự kiện
```
