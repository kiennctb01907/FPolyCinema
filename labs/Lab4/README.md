# Lab 4 – Xác thực, phân quyền, đăng nhập và CRUD

Môn Dự án .NET 1 · Lớp SD22301 · MSSV TB01907 · Đề tài: FPolyCinema (quản lý chuỗi rạp chiếu phim)

## Nội dung nộp

- Mã nguồn trên GitHub: https://github.com/kiennctb01907/FPolyCinema/tree/lab4-nop-bai (tải cả thư mục: https://github.com/kiennctb01907/FPolyCinema/archive/refs/heads/lab4-nop-bai.zip). Mở `FPolyCinema.sln` bằng Visual Studio 2022.
- Video demo: https://github.com/kiennctb01907/FPolyCinema/raw/lab4-nop-bai/labs/Lab4/video/TB01907_Lab4_DemoChucNang.mp4 (bấm vào để xem hoặc tải về; 4 phút 55 giây, có giọng đọc AI tiếng Việt (Microsoft An) và chú thích trên màn hình).

Trên GitHub, mã nguồn nằm ở thư mục gốc, video nằm ở `labs/Lab4/video/`. File zip nộp LMS có mã nguồn trong thư mục `SourceCode/`; video nặng hơn giới hạn 5 MB nên chỉ nộp bằng link.

## Yêu cầu của đề và vị trí trong mã nguồn

Các đường dẫn dưới đây tính từ `src/FPolyCinema.Web/`.

| Yêu cầu | Vị trí |
|---|---|
| Phần I, bài 1: xác thực bằng cookie 24 giờ; policy EmployeeOrManager, ManagerOnly; UseAuthentication đứng trước UseAuthorization | `Program.cs`, `Domain/Constants/Policies.cs` |
| Phần I, bài 2: đăng nhập, đăng xuất | `Controllers/LoginController.cs`, `Services/AuthService.cs`, `DAL/UserDAL.Account.cs`, `Views/Login/Login.cshtml` |
| Tiện ích FileUtil | `Utils/FileUtil.cs`, `Services/UploadService.cs`, `Controllers/FileController.cs` |
| Phần II: CRUD danh mục đồ uống | `Controllers/CategoriesController.cs`, `Services/CatalogServices.cs`, `DAL/CategoryDAL.cs`, `Views/Categories/` |
| CRUD sản phẩm chính: Phim | `Controllers/MoviesController.cs`, `Services/MovieService.cs`, `DAL/MovieDAL.cs`, `Views/Movies/` |
| CRUD loại sản phẩm chính: Thể loại phim | `Controllers/GenresController.cs`, `Services/MovieGenreService.cs`, `DAL/MovieGenreDAL.cs`, `Views/Genres/`, `Database/04_movie_genres.sql` |

Những điểm khác đoạn code mẫu của đề:

- Đề có 2 vai trò. Dự án có 4 vai trò nhân viên và vai trò Khách hàng. Policy EmployeeOrManager gồm thu ngân, soát vé, quản lý ca và quản lý rạp. Policy ManagerOnly chỉ gồm quản lý rạp.
- Mật khẩu lưu dạng băm. Nhập sai nhiều lần liên tiếp thì email bị khóa đăng nhập tạm thời.
- Đăng nhập xong, mỗi vai trò vào trang chính của mình. Cookie đăng nhập luôn có hạn 24 giờ nên form không có ô "Ghi nhớ đăng nhập".
- Xóa dùng hộp xác nhận ngay trong danh sách (`delete-check` để hỏi trước, `delete` để xóa), thay cho trang Delete và DeleteConfirmed.

## Cách chạy

Cần có .NET SDK 8 và SQL Server (bản Express cũng được).

1. Mở `src/FPolyCinema.Web/appsettings.Development.json`, sửa `ConnectionStrings:Default` cho đúng tên SQL Server trên máy. Ví dụ với bản Express: `Server=localhost\\SQLEXPRESS;...`
2. Mở terminal ở thư mục chứa `FPolyCinema.sln` rồi chạy: `dotnet run --project src/FPolyCinema.Web`
3. Mở http://localhost:5080. Lần chạy đầu, ứng dụng tự tạo CSDL và nạp dữ liệu mẫu nên cần chờ một lúc.

Mật khẩu của mọi tài khoản mẫu là `123456`.

| Vai trò | Email | Trang sau khi đăng nhập |
|---|---|---|
| Quản lý rạp | manager@fpolycinema.vn | `/admin` |
| Quản lý ca | shift@fpolycinema.vn | `/pos/index` (chưa mở ca thì chuyển sang `/pos/open-shift`) |
| Thu ngân | cashier@fpolycinema.vn | `/pos/index` (ca mẫu mở ở máy POS-01; trình duyệt khác máy này thì chuyển sang `/pos/open-shift`) |
| Soát vé | gate@fpolycinema.vn | `/pos/gate-inspector` |
| Khách hàng | khach@fpolycinema.vn | `/` |

Trong video, trình duyệt được đặt là máy POS-01 để thu ngân vào thẳng màn hình bán hàng.

## Nội dung video

1. Đăng nhập và phân quyền: chưa đăng nhập thì bị chuyển về trang đăng nhập; nhập sai mật khẩu thì báo lỗi.
2. Giao diện của khách hàng, thu ngân, soát vé, quản lý ca, quản lý rạp. Khách hàng và thu ngân bị từ chối khi mở trang không có quyền.
3. CRUD Thể loại phim: xem, tìm, thêm, sửa; không xóa được khi còn phim. Phần xóa thành công nằm cuối mục 4.
4. CRUD Phim: xem, lọc theo thể loại, thêm kèm poster, sửa, xóa; không xóa được khi đã có suất chiếu.
5. CRUD Danh mục đồ uống: xem, thêm, sửa, xóa; không xóa được khi còn món.
