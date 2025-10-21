using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.Options;
using QuanLyThuVien.Data;
using QuanLyThuVien.Resources;
using System.Globalization;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddLocalization();

builder.Services.AddControllersWithViews()
    .AddViewLocalization(Microsoft.AspNetCore.Mvc.Razor.LanguageViewLocationExpanderFormat.Suffix)
    .AddDataAnnotationsLocalization(options =>
    {
        options.DataAnnotationLocalizerProvider = (type, factory) =>
        {
            var assemblyName = new AssemblyName(typeof(SharedResource).GetTypeInfo().Assembly.FullName);
            return factory.Create("SharedResource", assemblyName.Name);
        };
    });

builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    var supportedCultures = new[]
    {
        new CultureInfo("vi"),
        new CultureInfo("en")
    };

    options.DefaultRequestCulture = new RequestCulture("vi");
    options.SupportedCultures = supportedCultures;
    options.SupportedUICultures = supportedCultures;
});

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseMySql(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        ServerVersion.AutoDetect(builder.Configuration.GetConnectionString("DefaultConnection"))
    ));

// Đăng ký ThongBaoService
builder.Services.AddScoped<QuanLyThuVien.Services.IThongBaoService, QuanLyThuVien.Services.ThongBaoService>();

// Đăng ký DatChoGiaHanService
builder.Services.AddScoped<QuanLyThuVien.Services.IDatChoGiaHanService, QuanLyThuVien.Services.DatChoGiaHanService>();

// Đăng ký QrCodeService
builder.Services.AddScoped<QuanLyThuVien.Services.IQrCodeService, QuanLyThuVien.Services.QrCodeService>();

// Đăng ký OcrService
builder.Services.AddScoped<QuanLyThuVien.Services.IOcrService, QuanLyThuVien.Services.OcrService>();

// Đăng ký BookSearchService
builder.Services.AddScoped<QuanLyThuVien.Services.IBookSearchService, QuanLyThuVien.Services.BookSearchService>();

// Đăng ký Background Service cho thông báo tự động
builder.Services.AddHostedService<QuanLyThuVien.Services.BackgroundService.ThongBaoBackgroundService>();

var app = builder.Build();

// Seed dữ liệu mẫu
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    QuanLyThuVien.Data.DataSeeder.SeedData(context);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRequestLocalization(app.Services.GetRequiredService<IOptions<RequestLocalizationOptions>>().Value);

app.UseRouting();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Login}/{action=Index}/{id?}");

app.Run();
