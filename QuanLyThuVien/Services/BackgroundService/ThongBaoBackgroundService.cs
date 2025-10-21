using QuanLyThuVien.Services;

namespace QuanLyThuVien.Services.BackgroundService
{
    public class ThongBaoBackgroundService : Microsoft.Extensions.Hosting.BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<ThongBaoBackgroundService> _logger;
        private readonly TimeSpan _period = TimeSpan.FromHours(1); // Chạy mỗi giờ

        public ThongBaoBackgroundService(IServiceProvider serviceProvider, ILogger<ThongBaoBackgroundService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await DoWorkAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Lỗi trong ThongBaoBackgroundService");
                }

                await Task.Delay(_period, stoppingToken);
            }
        }

        private async Task DoWorkAsync()
        {
            _logger.LogInformation("ThongBaoBackgroundService bắt đầu chạy lúc: {time}", DateTimeOffset.Now);

            using var scope = _serviceProvider.CreateScope();
            var thongBaoService = scope.ServiceProvider.GetRequiredService<IThongBaoService>();

            try
            {
                // 1. Tạo thông báo sắp hết hạn (chạy vào 9h sáng mỗi ngày)
                if (DateTime.Now.Hour == 9 && DateTime.Now.Minute < 60)
                {
                    _logger.LogInformation("Tạo thông báo sắp hết hạn...");
                    await thongBaoService.TaoThongBaoSapHetHanAsync();
                }

                // 2. Tạo thông báo quá hạn (chạy vào 10h sáng mỗi ngày)
                if (DateTime.Now.Hour == 10 && DateTime.Now.Minute < 60)
                {
                    _logger.LogInformation("Tạo thông báo quá hạn...");
                    await thongBaoService.TaoThongBaoQuaHanAsync();
                }

                // 3. Kiểm tra và cảnh báo số lượng sách thấp (chạy vào 8h sáng mỗi ngày)
                if (DateTime.Now.Hour == 8 && DateTime.Now.Minute < 60)
                {
                    _logger.LogInformation("Kiểm tra số lượng sách và tạo cảnh báo...");
                    await thongBaoService.TaoThongBaoCanhBaoSoLuongThapAsync();
                }

                // 4. Xử lý nhắc nhở cần gửi (chạy mỗi giờ)
                await XuLyNhacNhoCanGuiAsync(thongBaoService);

                _logger.LogInformation("ThongBaoBackgroundService hoàn thành lúc: {time}", DateTimeOffset.Now);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xử lý thông báo tự động");
            }
        }

        private async Task XuLyNhacNhoCanGuiAsync(IThongBaoService thongBaoService)
        {
            try
            {
                var nhacNhoCanGui = await thongBaoService.GetNhacNhoCanGuiAsync();
                
                foreach (var nhacNho in nhacNhoCanGui)
                {
                    try
                    {
                        // Gửi email nếu cấu hình cho phép
                        if (nhacNho.PhuongThucGui == "Email" && !string.IsNullOrEmpty(nhacNho.DocGia?.Email))
                        {
                            var emailSent = await thongBaoService.GuiEmailAsync(
                                nhacNho.DocGia.Email, 
                                "Nhắc nhở từ thư viện", 
                                nhacNho.NoiDung
                            );
                            
                            if (emailSent)
                            {
                                await thongBaoService.MarkNhacNhoAsSentAsync(nhacNho.ID_NhacNho);
                                _logger.LogInformation("Đã gửi email nhắc nhở đến {Email}", nhacNho.DocGia.Email);
                            }
                        }
                        
                        // Gửi SMS nếu cấu hình cho phép
                        if (nhacNho.PhuongThucGui == "SMS" && !string.IsNullOrEmpty(nhacNho.DocGia?.SDT))
                        {
                            var smsSent = await thongBaoService.GuiSMSAsync(
                                nhacNho.DocGia.SDT, 
                                nhacNho.NoiDung
                            );
                            
                            if (smsSent)
                            {
                                await thongBaoService.MarkNhacNhoAsSentAsync(nhacNho.ID_NhacNho);
                                _logger.LogInformation("Đã gửi SMS nhắc nhở đến {SDT}", nhacNho.DocGia.SDT);
                            }
                        }

                        // Đánh dấu đã gửi cho thông báo hệ thống
                        if (nhacNho.PhuongThucGui == "ThongBao")
                        {
                            await thongBaoService.MarkNhacNhoAsSentAsync(nhacNho.ID_NhacNho);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Lỗi khi gửi nhắc nhở {NhacNhoId}", nhacNho.ID_NhacNho);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xử lý nhắc nhở cần gửi");
            }
        }
    }
} 