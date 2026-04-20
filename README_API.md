# FUNews Management System - API Documentation

Hệ thống quản lý tin tức cho phép người dùng xem tin tức (Public), quản lý nội dung (Staff) và quản lý hệ thống (Admin).

## 1. Vai trò người dùng (Roles)
- **Guest**: Xem tin tức công khai, không cần đăng nhập.
- **Lecturer (Role 2)**: Đăng nhập để xem tin tức, xem profile cá nhân.
- **Staff (Role 1)**: Quản lý tin tức (Thêm, Sửa, Xóa, Nhân bản), quản lý categories.
- **Admin**: Quyền cao nhất, quản lý tài khoản người dùng, xem báo cáo thống kê, quản lý tags.

---

## 2. Xác thực (Authentication)
Hệ thống sử dụng **JWT (JSON Web Token)**. Hầu hết các API yêu cầu header:
`Authorization: Bearer <your_access_token>`

### Đăng nhập (Login)
- **Endpoint**: `POST /api/auth/login`
- **Body**:
```json
{
  "email": "admin@FUNewsManagement.org",
  "password": "@1"
}
```
- **Response**: Trả về `accessToken`. Lưu token này để dùng cho các request tiếp theo.

---

## 3. Danh sách APIs chính

### 3.1. Tin tức (News Articles)
| Method | Endpoint | Quyền | Mô tả |
| :--- | :--- | :--- | :--- |
| GET | `/api/newsarticles/public` | Tự do | Lấy danh sách tin Active (mới nhất lên đầu) |
| GET | `/api/newsarticles/public/{id}` | Tự do | Xem chi tiết tin tức + 3 bài viết liên quan |
| POST | `/api/newsarticles` | Staff, Admin | Tạo tin tức mới (Tự động gán CreatedById) |
| PUT | `/api/newsarticles/{id}` | Staff, Admin | Cập nhật tin tức |
| DELETE| `/api/newsarticles/{id}` | Staff, Admin | Xóa tin tức |
| POST | `/api/newsarticles/{id}/duplicate` | Staff, Admin | Nhân bản tin tức (ID mới, Title + "(Copy)") |
| GET | `/odata/NewsArticles` | Auth | Truy vấn nâng cao (Filter, Sort, Expand) |

### 3.2. Quản lý tài khoản (Accounts)
| Method | Endpoint | Quyền | Mô tả |
| :--- | :--- | :--- | :--- |
| GET | `/api/accounts/me` | Auth | Lấy thông tin cá nhân của người đang login |
| PUT | `/api/accounts/me/profile` | Auth | Cập nhật Tên và Email cá nhân |
| POST | `/api/accounts/me/change-password`| Auth | Đổi mật khẩu (Cần mật khẩu hiện tại) |
| GET | `/api/accounts` | Admin | Liệt kê danh sách tài khoản (Có bộ lọc Role) |
| POST | `/api/accounts` | Admin | Tạo tài khoản mới |
| DELETE| `/api/accounts/{id}` | Admin | Xóa tài khoản |

### 3.3. Danh mục & Thẻ (Categories & Tags)
| Method | Endpoint | Quyền | Mô tả |
| :--- | :--- | :--- | :--- |
| GET | `/api/categories` | Auth | Lấy danh sách danh mục |
| GET | `/api/tags` | Auth | Lấy danh sách thẻ |
| POST | `/api/tags` | Admin | Tạo thẻ mới (Kiểm tra trùng tên) |

---

## 4. Hướng dẫn chạy hệ thống
1. **Backend**: 
   - Mở solution trong Visual Studio.
   - Kiểm tra `appsettings.json` cho ConnectionString.
   - Run dự án `Assignment1` (Cổng mặc định: `5039`).
2. **Frontend**:
   - Run dự án `UI`.
   - Truy cập `Home` để xem tin tức công khai.
   - Đăng nhập để sử dụng các tính năng quản lý.

## 5. Cấu trúc Response chuẩn
Hệ thống trả về dữ liệu dưới định dạng:
```json
{
  "success": true,
  "message": "Thông báo thành công/thất bại",
  "data": { ... },
  "errors": null
}
```
