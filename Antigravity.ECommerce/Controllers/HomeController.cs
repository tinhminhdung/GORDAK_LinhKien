using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Antigravity.ECommerce.Models;

namespace Antigravity.ECommerce.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;

    public HomeController(ILogger<HomeController> logger)
    {
        _logger = logger;
    }

    #region 1. Trang Chủ
    /// <summary>
    /// Trang chủ mặc định của website, tải tổng hợp các khối dữ liệu hiển thị (Đã có Cache 60 phút toàn bộ)
    /// </summary>
    public IActionResult Index()
    {
        // 1. Lấy danh sách Sản phẩm Nổi bật
        int hotCount = int.TryParse(Antigravity.ECommerce.Services.SSetting.GetValue("Home_HotProductCount"), out int h) ? h : 8;
        var hotProducts = Antigravity.ECommerce.Services.SCache.GetOrSet("Home_HotProducts_" + hotCount, () => 
            Antigravity.ECommerce.Framework.FProduct.Search(null, null, 1, true, null, null, "CreatedAt", "DESC", 1, hotCount), 60);
            
        // 2. Lấy các loại Banner Quảng cáo theo Vị trí
        var banners = Antigravity.ECommerce.Services.SCache.GetOrSet("Home_SlideBanners", () => 
            Antigravity.ECommerce.Services.SAdvertising.GetByPosition("Home_Slide"), 60);

        var topBanners = Antigravity.ECommerce.Services.SCache.GetOrSet("Home_TopBanners", () =>
            Antigravity.ECommerce.Services.SAdvertising.GetByPosition("Home_Top"), 60);
            
        var middleBanners = Antigravity.ECommerce.Services.SCache.GetOrSet("Home_MiddleBanners", () =>
            Antigravity.ECommerce.Services.SAdvertising.GetByPosition("Home_Middle"), 60);

        var popupBanners = Antigravity.ECommerce.Services.SCache.GetOrSet("Home_PopupBanners", () =>
            Antigravity.ECommerce.Services.SAdvertising.GetByPosition("Popup"), 60);
            
        // 3. Lấy dữ liệu các Module phụ
        var videos = Antigravity.ECommerce.Services.SCache.GetOrSet("Home_Videos", () => 
            Antigravity.ECommerce.Services.SVideo.GetAll().Where(x => x.Status == 1).Take(3).ToList(), 60);
            
        var news = Antigravity.ECommerce.Services.SCache.GetOrSet("Home_News", () => 
            Antigravity.ECommerce.Services.SNews.GetAll().Where(x => x.Status == 1).Take(3).ToList(), 60);
            
        var faqs = Antigravity.ECommerce.Services.SCache.GetOrSet("Home_FAQs", () => 
            Antigravity.ECommerce.Services.SFAQ.GetAll().Where(x => x.Status == 1).Take(5).ToList(), 60);

        var galleries = Antigravity.ECommerce.Services.SCache.GetOrSet("Home_Galleries", () =>
            Antigravity.ECommerce.Services.SGallery.GetAll().Where(x => x.Status == 1).Take(6).ToList(), 60);

        // 4. Lấy Cấu hình Danh mục hiển thị Trang chủ do Admin thiết lập
        var homeCategories = Antigravity.ECommerce.Services.SCache.GetOrSet("Home_HomeCategories", () =>
            Antigravity.ECommerce.Services.SHomeCategorySetting.GetAll(), 60);

        // Map danh sách sản phẩm tương ứng cho từng Danh mục cấu hình
        var homeCategoryProducts = new Dictionary<int, List<Product>>();
        foreach(var hc in homeCategories)
        {
            // Lấy cả sản phẩm thuộc danh mục con cháu
            var descendantIds = Antigravity.ECommerce.Services.SCategory.GetDescendantIds(hc.CategoryId);
            var categoryIdsStr = string.Join(",", descendantIds);
            
            var products = Antigravity.ECommerce.Services.SCache.GetOrSet($"Home_CategoryProducts_{hc.CategoryId}", () =>
                Antigravity.ECommerce.Framework.FProduct.Search(null, categoryIdsStr, 1, null, null, null, "CreatedAt", "DESC", 1, hc.ProductCount), 60);
            homeCategoryProducts.Add(hc.CategoryId, products ?? new List<Product>());
        }
        
        var whyChoose = Antigravity.ECommerce.Services.SCache.GetOrSet("Home_WhyChoose", () =>
            Antigravity.ECommerce.Services.SAdvertising.GetByPosition("Home_WhyChoose"), 60);

        var brandStats = Antigravity.ECommerce.Services.SCache.GetOrSet("Home_BrandStat", () =>
            Antigravity.ECommerce.Services.SAdvertising.GetByPosition("Home_BrandStat"), 60);
            
        var brandIntro = Antigravity.ECommerce.Services.SCache.GetOrSet("Home_BrandIntro", () =>
            Antigravity.ECommerce.Services.SAdvertising.GetByPosition("Home_BrandIntro")?.FirstOrDefault(), 60);

        // Thiết lập SEO Meta Tags cho Trang chủ (ưu tiên MetaDescription, fallback SiteDescription)
        var siteSettings = Antigravity.ECommerce.Services.SSetting.GetViewModel();
        if (!string.IsNullOrWhiteSpace(siteSettings.SiteTitle)) ViewData["Title"] = siteSettings.SiteTitle;
        var homeDescription = !string.IsNullOrWhiteSpace(siteSettings.MetaDescription) ? siteSettings.MetaDescription : siteSettings.SiteDescription;
        if (!string.IsNullOrWhiteSpace(homeDescription)) ViewData["Description"] = homeDescription;
        if (!string.IsNullOrWhiteSpace(siteSettings.SeoKeywords)) ViewData["Keywords"] = siteSettings.SeoKeywords;

        // Truyền tất cả dữ liệu ra View
        ViewBag.HotProducts = hotProducts;
        ViewBag.Banners = banners;
        ViewBag.TopBanners = topBanners;
        ViewBag.MiddleBanners = middleBanners;
        ViewBag.PopupBanners = popupBanners;
        ViewBag.Videos = videos;
        ViewBag.News = news;
        ViewBag.FAQs = faqs;
        ViewBag.Galleries = galleries;
        ViewBag.HomeCategories = homeCategories;
        ViewBag.HomeCategoryProducts = homeCategoryProducts;
        ViewBag.WhyChoose = whyChoose;
        ViewBag.BrandStats = brandStats;
        ViewBag.BrandIntro = brandIntro;
        
        return View();
    }
    #endregion

    #region 1b. Trang Giới thiệu
    /// <summary>
    /// Trang giới thiệu thương hiệu Gordak (/gioi-thieu.html)
    /// </summary>
    [Route("gioi-thieu.html")]
    public IActionResult About()
    {
        // Clear cache để đảm bảo dữ liệu mới nhất
        Antigravity.ECommerce.Services.SCache.Remove("Advertising_All");
        Antigravity.ECommerce.Services.SCache.Remove("About_Hero");
        Antigravity.ECommerce.Services.SCache.Remove("About_HeroStat");
        Antigravity.ECommerce.Services.SCache.Remove("About_Intro");
        Antigravity.ECommerce.Services.SCache.Remove("About_CoreValues");
        Antigravity.ECommerce.Services.SCache.Remove("About_Timeline");
        Antigravity.ECommerce.Services.SCache.Remove("About_JourneyImages");
        Antigravity.ECommerce.Services.SCache.Remove("About_Cert");

        // Dữ liệu riêng cho trang Giới thiệu
        var aboutHero = Antigravity.ECommerce.Services.SCache.GetOrSet("About_Hero", () =>
            Antigravity.ECommerce.Services.SAdvertising.GetByPosition("About_Hero")?.FirstOrDefault(), 60);

        var aboutIntro = Antigravity.ECommerce.Services.SCache.GetOrSet("About_Intro", () =>
            Antigravity.ECommerce.Services.SAdvertising.GetByPosition("About_Intro"), 60);

        var aboutCoreValues = Antigravity.ECommerce.Services.SCache.GetOrSet("About_CoreValues", () =>
            Antigravity.ECommerce.Services.SAdvertising.GetByPosition("About_CoreValues"), 60);

        // Thống kê hero riêng cho trang Giới thiệu
        var heroStats = Antigravity.ECommerce.Services.SCache.GetOrSet("About_HeroStat", () =>
            Antigravity.ECommerce.Services.SAdvertising.GetByPosition("About_HeroStat"), 60);

        // Sản phẩm tiêu biểu (5 sản phẩm hot nhất)
        var featuredProducts = Antigravity.ECommerce.Services.SCache.GetOrSet("About_FeaturedProducts", () =>
            Antigravity.ECommerce.Framework.FProduct.Search(null, null, 1, true, null, null, "CreatedAt", "DESC", 1, 5), 60);

        // Timeline giới thiệu
        var aboutTimeline = Antigravity.ECommerce.Services.SCache.GetOrSet("About_Timeline", () =>
            Antigravity.ECommerce.Services.SAdvertising.GetByPosition("About_Timeline"), 60);

        // Chứng nhận
        var aboutCert = Antigravity.ECommerce.Services.SCache.GetOrSet("About_Cert", () =>
            Antigravity.ECommerce.Services.SAdvertising.GetByPosition("About_Cert"), 60);

        var aboutCertDesc = Antigravity.ECommerce.Services.SCache.GetOrSet("About_Cert_Desc", () =>
            Antigravity.ECommerce.Services.SAdvertising.GetByPosition("About_Cert_Desc")?.FirstOrDefault(), 60);

        // Ảnh hành trình
        var aboutJourneyImages = Antigravity.ECommerce.Services.SCache.GetOrSet("About_JourneyImages", () =>
            Antigravity.ECommerce.Services.SAdvertising.GetByPosition("About_JourneyImages"), 60);

        ViewBag.AboutHero = aboutHero;
        ViewBag.AboutIntro = aboutIntro;
        ViewBag.AboutCoreValues = aboutCoreValues;
        ViewBag.HeroStats = heroStats;
        ViewBag.FeaturedProducts = featuredProducts;
        ViewBag.AboutTimeline = aboutTimeline;
        ViewBag.AboutCert = aboutCert;
        ViewBag.AboutCertDesc = aboutCertDesc;
        ViewBag.AboutJourneyImages = aboutJourneyImages;

        return View();
    }
    
    [Route("clear-cache")]
    public IActionResult ClearCache()
    {
        Antigravity.ECommerce.Services.SCache.Remove("Advertising_All");
        Antigravity.ECommerce.Services.SCache.Remove("Home_SlideBanners");
        Antigravity.ECommerce.Services.SCache.Remove("Home_TopBanners");
        Antigravity.ECommerce.Services.SCache.Remove("Home_MiddleBanners");
        Antigravity.ECommerce.Services.SCache.Remove("Home_PopupBanners");
        Antigravity.ECommerce.Services.SCache.Remove("About_Cert");
        return Content("OK");
    }

    /// <summary>
    /// Tự động tạo ảnh chia sẻ mạng xã hội (Zalo, Facebook, Telegram, Twitter) chuẩn 1200x630
    /// bằng cách căn giữa Logo (hoặc OgImage/DefaultOgImage) trên nền trắng có lề an toàn.
    /// </summary>
    [HttpGet("/og-image.png")]
    [ResponseCache(Duration = 3600)]
    public IActionResult OgImage()
    {
        var env = HttpContext.RequestServices.GetService(typeof(Microsoft.AspNetCore.Hosting.IWebHostEnvironment)) as Microsoft.AspNetCore.Hosting.IWebHostEnvironment;
        var cfg = HttpContext.RequestServices.GetService(typeof(Microsoft.Extensions.Configuration.IConfiguration)) as Microsoft.Extensions.Configuration.IConfiguration;
        var settings = Antigravity.ECommerce.Services.SSetting.GetViewModel();

        string? rawPath = Antigravity.ECommerce.Services.SSetting.GetValue("OgImage");
        if (string.IsNullOrWhiteSpace(rawPath)) rawPath = cfg?["SeoSettings:DefaultOgImage"];
        if (string.IsNullOrWhiteSpace(rawPath)) rawPath = settings.Logo;

        if (string.IsNullOrWhiteSpace(rawPath)) return NotFound();
        if (rawPath.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || rawPath.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            return Redirect(rawPath);

        string webRoot = env?.WebRootPath ?? string.Empty;
        string relPath = rawPath.TrimStart('~', '/').Replace('/', System.IO.Path.DirectorySeparatorChar);
        string fullPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(webRoot, relPath));
        string webRootFull = System.IO.Path.GetFullPath(webRoot);
        if (!fullPath.StartsWith(webRootFull, StringComparison.OrdinalIgnoreCase) || !System.IO.File.Exists(fullPath))
            return NotFound();

        var lastWrite = System.IO.File.GetLastWriteTimeUtc(fullPath).Ticks;
        string cacheKey = $"OgImage_1200x630_{relPath}_{lastWrite}";

        byte[]? pngBytes = Antigravity.ECommerce.Services.SCache.GetOrSet<byte[]>(cacheKey, () =>
        {
            using var src = SkiaSharp.SKBitmap.Decode(fullPath);
            if (src == null || src.Width <= 0 || src.Height <= 0) return Array.Empty<byte>();

            const int canvasW = 1200;
            const int canvasH = 630;
            const float maxLogoW = 960f;
            const float maxLogoH = 420f;

            float scale = Math.Min(maxLogoW / src.Width, maxLogoH / src.Height);
            float drawW = src.Width * scale;
            float drawH = src.Height * scale;
            float left = (canvasW - drawW) / 2f;
            float top = (canvasH - drawH) / 2f;

            var info = new SkiaSharp.SKImageInfo(canvasW, canvasH, SkiaSharp.SKColorType.Rgba8888, SkiaSharp.SKAlphaType.Premul);
            using var surface = SkiaSharp.SKSurface.Create(info);
            var canvas = surface.Canvas;
            canvas.Clear(SkiaSharp.SKColors.White);

            using var paint = new SkiaSharp.SKPaint { IsAntialias = true, FilterQuality = SkiaSharp.SKFilterQuality.High };
            canvas.DrawBitmap(src, new SkiaSharp.SKRect(left, top, left + drawW, top + drawH), paint);

            using var image = surface.Snapshot();
            using var data = image.Encode(SkiaSharp.SKEncodedImageFormat.Png, 95);
            return data.ToArray();
        }, 1440);

        if (pngBytes == null || pngBytes.Length == 0) return NotFound();
        return File(pngBytes, "image/png");
    }
    #endregion

    #region 2. Các trang hệ thống (System)
    /// <summary>
    /// Trang Chính sách bảo mật (Privacy Policy)
    /// </summary>
    public IActionResult Privacy()
    {
        return View();
    }

    /// <summary>
    /// Trang hiển thị lỗi chung của hệ thống
    /// </summary>
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
    #endregion
}
