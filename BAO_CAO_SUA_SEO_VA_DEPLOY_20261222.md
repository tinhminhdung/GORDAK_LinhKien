# BÁO CÁO SỬA LỖI SEO & HƯỚNG DẪN DEPLOY — GORDAK_LinhKien

- **Ngày yêu cầu:** 21/12/2026 (`Yeu-cau-sua-code-SEO-3-website.docx`)
- **Ngày sửa:** 22/12/2026
- **Repository:** `d:\MCP\MCPV2\Other\GORDAK_LinhKien` (`Antigravity.sln` — ASP.NET Core MVC `net7.0`)
- **Nhánh gốc:** `main` (`ba3db83`)
- **Nhánh sửa lỗi:** `fix/seo-20261222`
- **Thay đổi Database (`.sql`):** **KHÔNG PHÁT SINH** (tất cả sửa đổi đều ở tầng View/Controller/Config, không cần thêm bảng/cột/SP mới)

---

## 1. Chi tiết các mục đã sửa

| Mục | Mô tả yêu cầu | Nguyên nhân gốc | File đã sửa | Giải pháp đã áp dụng |
|---|---|---|---|---|
| **#1** | Bỏ `aggregateRating` giả (`ratingValue="51"`, `reviewCount="1"`), chỉ in khi có review thật đúng thang 1–5 kèm `bestRating`/`worstRating` | `_SeoSchema.cshtml` gán cứng `ratingVal = 5m`, `reviewCount = 1` và format bằng `ToString("0.1")` (chữ số `1` bị hiểu là ký tự literal → sinh ra `"5.1"` / `"51"`). Lỗi format `"0.1"` tương tự cũng có ở `_ProductReviews.cshtml`. | `Antigravity.ECommerce/Views/Shared/_SeoSchema.cshtml`<br>`Antigravity.ECommerce/Views/Shared/_ProductReviews.cshtml` | Chỉ xuất `aggregateRating` khi `reviewStats != null && reviewStats.TotalReviews > 0 && reviewStats.AverageRating >= 1m && reviewStats.AverageRating <= 5m`, định dạng `ToString("0.0", CultureInfo.InvariantCulture)`, kèm `bestRating: "5"` và `worstRating: "1"`. Sửa luôn `ToString("0.1")` → `ToString("0.0")` ở `_ProductReviews.cshtml`. |
| **#3** | `offers.availability` theo tồn kho/trạng thái bán thật (`InStock` khi còn bán), không hardcode `OutOfStock` | Trước đó chỉ kiểm tra `product.Stock > 0`, nên sản phẩm đang bán (`Status == 1`) nhưng chưa nhập tồn kho bị báo `OutOfStock`. | `Antigravity.ECommerce/Views/Shared/_SeoSchema.cshtml` | Đồng bộ quy ước với UniTrend: `(product.Status == 1 || product.Stock > 0) ? "https://schema.org/InStock" : "https://schema.org/OutOfStock"`. |
| **#4** | `brand.name` = `"Gordak"` (biến cấu hình theo site, không nhét tiêu đề SEO dài 59 ký tự) | `_SeoSchema.cshtml` lấy `SSetting.GetViewModel().SiteTitle` đưa vào `brand.name`. | `Antigravity.ECommerce/appsettings.json`<br>`Antigravity.ECommerce/Views/Shared/_SeoSchema.cshtml` | Bổ sung section `SeoSettings` trong `appsettings.json` (`BrandName: "Gordak"`), đọc qua `IConfiguration` (fallback `"Gordak"`). |
| **#5** | Bổ sung `shippingDetails` (giao VN 1–5 ngày) và `hasMerchantReturnPolicy` (đổi trả 7 ngày) vào `offers` | Thiếu hoàn toàn 2 khối schema theo yêu cầu Google Merchant Listings. | `Antigravity.ECommerce/appsettings.json`<br>`Antigravity.ECommerce/Views/Shared/_SeoSchema.cshtml` | Cấu hình `SeoSettings:Shipping` (0 VND, `VN`, xử lý 0–1 ngày, vận chuyển 1–5 ngày) và `SeoSettings:ReturnPolicy` (`VN`, `MerchantReturnFiniteReturnWindow`, 7 ngày, `ReturnByMail`, `FreeReturn`). Chuyển toàn bộ JSON-LD sang `System.Text.Json.JsonSerializer` kèm escape an toàn `</` → `<\/` để chống vỡ JSON/HTML. |
| **#6** | Trang chủ đổ `"Mô tả Website"` ra `meta name="description"`, `og:description` và `meta keywords` nếu có | (1) `HomeController.Index()` không gán `ViewData["Description"]`/`Keywords`. (2) `_SeoHeader.cshtml` dùng toán tử `??` nên khi `MetaDescription` là chuỗi rỗng `""` (từ `GetValueOrDefault(..., "")`), nó **không fallback** sang `SiteDescription` ("Mô tả Website"). | `Antigravity.ECommerce/Views/Shared/_SeoHeader.cshtml`<br>`Antigravity.ECommerce/Controllers/HomeController.cs` | Viết helper `FirstNonEmpty(...)` trong `_SeoHeader.cshtml` (fallback `ViewData["Description"]` → `MetaDescription` → `SiteDescription`). Gán rõ `ViewData["Title"]`, `ViewData["Description"]`, `ViewData["Keywords"]` trong `HomeController.Index()`. Ẩn thẻ `meta keywords` và `og:image`/`twitter:image` nếu rỗng; chuẩn hóa URL ảnh thành absolute URL. Xóa khối JSON-LD `WebSite` bị trùng lặp trong `Views/Home/Index.cshtml` (đã có trong `_SeoSchema.cshtml`). |
| **#8** | `title` và `og:title` danh mục/sản phẩm ưu tiên `"Tiêu đề SEO"` nếu có, fallback về Tên nếu trống | `ProductController.Category` đã gán `ViewData["Title"] = SeoTitle ?? Name`, nhưng `Views/Product/Category.cshtml` dòng 5 **ghi đè lại** bằng `category.Name`. Tương tự `Views/Video/Detail.cshtml` và `Views/Gallery/Detail.cshtml` ghi đè bằng `Title`/`AlbumName`. | `Antigravity.ECommerce/Views/Product/Category.cshtml`<br>`Antigravity.ECommerce/Views/Video/Detail.cshtml`<br>`Antigravity.ECommerce/Views/Gallery/Detail.cshtml` | Sửa ưu tiên `!string.IsNullOrWhiteSpace(SeoTitle) ? SeoTitle : Name/Title/AlbumName`. Vì `_SeoHeader.cshtml` dùng chung biến `title` cho cả `<title>`, `og:title`, `twitter:title`, cả 3 thẻ đều tự động cập nhật đúng. |

---

## 2. Kết quả kiểm tra chéo (#14 & #17)

| Mục | Có dính lỗi không? | Chi tiết & Xử lý |
|---|---|---|
| **#14** (`uploadDate` thiếu `+07:00`) | **CÓ** | `Views/Shared/_SeoSchema.cshtml` dòng 111 dùng `vid.CreatedAt.ToString("yyyy-MM-ddTHH:mm:ssK")`. Với `DateTimeKind.Unspecified` từ SQL Server, `"K"` xuất chuỗi rỗng (không có `+07:00`). **Đã sửa**: bổ sung helper `FormatIsoVn(DateTime dt)` dùng `DateTimeOffset` offset `+07:00` cho cả `VideoObject.uploadDate` và `NewsArticle.datePublished`. |
| **#17a** (SEO Audit lưu xong không xóa cache) | **CÓ** | `Controllers/AdminSeoController.cs` → `ApplySeo()` cập nhật DB nhưng không gọi `SCache.ClearAll()`, khiến cache trang chi tiết (`Product_Detail_Id_*`, `Category_*`) bị cũ đến 60 phút. **Đã sửa**: gọi `SCache.ClearAll();` ngay khi `result > 0`. |
| **#17b** (Google Search Preview `/p/`) | **CÓ** | `Views/AdminCategory/Create.cshtml` (dòng 113) và `Edit.cshtml` (dòng 116) hiển thị preview `https://example.com/p/<slug>.html`. **Đã sửa**: đổi `/p/` → `/san-pham/` cho khớp route thật. |
| **#17c** (Form SEO danh mục tin tức) | **ĐÃ KIỂM TRA** | Trong `Views/AdminNewsCategory/Create.cshtml` và `Edit.cshtml`, thẻ `<div id="divSeoCard">` nằm ngoài thẻ `<form id="categoryForm">` nhưng cả 3 input (`SeoTitle`, `SeoDescription`, `SeoKeywords`) đều đã gắn thuộc tính HTML5 `form="categoryForm"` nên trình duyệt hiện đại vẫn submit đúng. Giữ nguyên layout hiện tại để đảm bảo Zero CSS Drift. |

---

## 3. Đồng bộ Shared-Resource Guard (Antigravity)

Đã đồng bộ quy ước `SeoSettings` trong `appsettings.json` và cấu trúc JSON-LD trong `_SeoSchema.cshtml` với `UniTren_VN_T7_2026_Web`:
- `SeoSettings:BrandName` (`"Gordak"` cho Gordak, `"UNI-T"` cho UniTrend)
- `SeoSettings:Shipping` (`RateValue`, `Currency`, `Country`, `HandlingMinDays`, `HandlingMaxDays`, `TransitMinDays`, `TransitMaxDays`)
- `SeoSettings:ReturnPolicy` (`Country`, `ReturnPolicyCategory`, `MerchantReturnDays`, `ReturnMethod`, `ReturnFees`)
- Logic `availability`, `aggregateRating` (thang 1–5, `InvariantCulture` `"0.0"`), `uploadDate` (`+07:00`).

---

## 4. Hướng dẫn Deploy, Xóa Cache & Recycle App Pool

1. **Sao lưu** file `appsettings.json` trên server Live trước khi ghi đè (để giữ nguyên `ConnectionStrings`, `AdminCredentials`, `HubSettings` của môi trường Live).
2. **Deploy code mới** và gộp thêm block `"SeoSettings"` vào `appsettings.json` trên Live (không ghi đè thông tin kết nối DB/HUB của Live).
3. **Database**: Không có script `.sql` cần chạy cho đợt sửa SEO này.
4. **Xóa cache & Recycle App Pool**:
   - Vào IIS Manager → Application Pools → chọn App Pool của website Gordak → **Recycle**.
   - Hoặc gọi endpoint `/clear-cache` / lưu lại 1 mục trong Admin Cài đặt (để `SCache.ClearAll()` chạy) — sau khi Recycle App Pool toàn bộ RAM Cache sẽ tự động làm mới.
5. **Kiểm tra dữ liệu Admin trên Live**:
   - Kiểm tra mục *Cấu hình hệ thống → Thông tin chung → Mô tả Website (SEO Description)* đã có nội dung chưa.
   - Kiểm tra các danh mục sản phẩm chính đã điền *"Tiêu đề SEO"* hay chưa.

---

## 5. Checklist Kiểm thử sau khi lên Live (Rich Results Test)

- [ ] **Trang chủ (`/`)**: View Source kiểm tra `<meta name="description">`, `<meta property="og:description">`, `<title>`, `<meta property="og:title">`, chỉ còn **1** khối JSON-LD `WebSite` hợp lệ.
- [ ] **Trang danh mục sản phẩm (`/san-pham/<slug>.html`)**: `<title>` và `og:title` hiển thị `"Tiêu đề SEO"` nếu có, fallback về tên danh mục nếu để trống.
- [ ] **Trang chi tiết sản phẩm (`/san-pham/detail/<slug>-<id>.html`)**:
  - Đưa URL vào [Google Rich Results Test](https://search.google.com/test/rich-results).
  - Xác nhận `brand.name` = `"Gordak"`.
  - Xác nhận `offers.availability` = `"https://schema.org/InStock"` (với SP đang bán).
  - Xác nhận `offers.shippingDetails` (giao VN 1–5 ngày) và `offers.hasMerchantReturnPolicy` (đổi trả 7 ngày) hợp lệ, không báo lỗi.
  - Xác nhận **không** còn `aggregateRating` giả (`51` / `5.1` / `1 review`). Với SP có review thật 1–5 sao, `ratingValue` đúng định dạng `X.X` kèm `bestRating: 5`, `worstRating: 1`.
  - Kiểm tra JSON-LD hợp lệ với sản phẩm có dấu ngoặc kép `"` hoặc xuống dòng trong mô tả.
- [ ] **Trang video (`/video/detail/<slug>.html`)**: Rich Results Test xác nhận `uploadDate` có đuôi `+07:00`.
- [ ] **Admin SEO Audit**: Lưu gợi ý SEO cho 1 sản phẩm/danh mục, ra ngoài trang frontend F5 kiểm tra thấy thẻ SEO cập nhật ngay (không bị kẹt cache).
- [ ] **Admin Danh mục sản phẩm**: Google Search Preview hiển thị `/san-pham/<slug>.html` thay vì `/p/<slug>.html`.
- [ ] **GSC**: Theo dõi mục *Product snippets* & *Merchant listings* trong Google Search Console sau 3–7 ngày để xác nhận các cảnh báo giảm dần.
