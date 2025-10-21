# 🤖 Hướng dẫn cài đặt tính năng OCR

## Tổng quan
Tính năng OCR (Optical Character Recognition) cho phép trích xuất thông tin sách tự động từ ảnh bìa sách, bao gồm:
- 📖 Tên sách
- ✍️ Tác giả  
- 🏢 Nhà xuất bản
- 📅 Năm xuất bản
- 🌍 Ngôn ngữ

## ⚡ Cài đặt nhanh

### Bước 1: Tải dữ liệu ngôn ngữ Tesseract

Mở PowerShell tại thư mục `tessdata` và chạy:

```powershell
# Tải dữ liệu tiếng Việt
Invoke-WebRequest -Uri "https://github.com/tesseract-ocr/tessdata/raw/main/vie.traineddata" -OutFile "vie.traineddata"

# Tải dữ liệu tiếng Anh  
Invoke-WebRequest -Uri "https://github.com/tesseract-ocr/tessdata/raw/main/eng.traineddata" -OutFile "eng.traineddata"
```

### Bước 2: Kiểm tra cấu trúc thư mục

Đảm bảo cấu trúc như sau:
```
QuanLyThuVien/
├── tessdata/
│   ├── vie.traineddata    (4-8 MB)
│   ├── eng.traineddata    (4-8 MB)
│   └── README.md
├── wwwroot/
│   └── OcrUploads/        (tự động tạo)
└── ...
```

### Bước 3: Chạy ứng dụng

```bash
dotnet run
```

## 🚀 Sử dụng tính năng OCR

### 1. Trang OCR chuyên dụng
- Truy cập: **OCR - Nhận diện sách** trong menu bên trái
- Kéo thả hoặc chọn ảnh bìa sách
- Nhấn "Trích xuất thông tin" hoặc "Xử lý nhanh (AJAX)"
- Xem kết quả và sao chép thông tin

### 2. Tích hợp trong form thêm sách
- Vào **Quản lý kho sách** > **Thêm sách mới**
- Chọn ảnh bìa sách
- Nhấn nút **OCR** bên cạnh
- Thông tin sẽ tự động điền vào form

## 📋 Lưu ý quan trọng

### Về ảnh đầu vào:
- ✅ Định dạng: JPG, PNG, BMP, TIFF
- ✅ Kích thước: Tối đa 10MB  
- ✅ Chất lượng: Rõ nét, không mờ
- ✅ Góc chụp: Thẳng, không bị xiên

### Mẹo để có kết quả tốt nhất:
- 📷 Chụp ảnh bìa sách thẳng góc
- 💡 Đảm bảo ánh sáng đủ, không tối
- 🔍 Text trên bìa rõ ràng, không bị che khuất
- 📏 Ảnh không quá nhỏ (tối thiểu 800x600px)

### Độ chính xác:
- Tiếng Việt: 70-90%
- Tiếng Anh: 80-95%
- Phụ thuộc vào chất lượng ảnh và font chữ

## 🔧 Xử lý sự cố

### Lỗi "Thiếu file dữ liệu ngôn ngữ"
```bash
# Kiểm tra file tồn tại
ls tessdata/

# Tải lại nếu cần
cd tessdata
Invoke-WebRequest -Uri "https://github.com/tesseract-ocr/tessdata/raw/main/vie.traineddata" -OutFile "vie.traineddata"
```

### Lỗi "Không trích xuất được thông tin"
- Kiểm tra chất lượng ảnh
- Thử crop (cắt) ảnh chỉ phần có text
- Tăng độ sáng/contrast của ảnh

### Performance chậm
- Giảm kích thước ảnh (resize về 1200x1600px)
- Sử dụng AJAX thay vì form submit

## 🛠️ API Endpoints

```
GET  /Ocr/Index                     - Trang OCR chính
POST /Ocr/UploadAndProcessImage     - Upload và xử lý (form)
POST /Ocr/ProcessImageAjax          - Xử lý qua AJAX
POST /Ocr/DeleteUploadedImage       - Xóa ảnh đã upload
POST /Ocr/CleanOldFiles            - Dọn dẹp file cũ
```

## 📝 Changelog

**v1.0** - Tính năng OCR cơ bản:
- ✅ Nhận diện text từ ảnh bìa sách
- ✅ Phân tích thông tin sách (tên, tác giả, NXB, năm)
- ✅ Tích hợp vào form thêm sách
- ✅ Hỗ trợ tiếng Việt + English
- ✅ Giao diện drag & drop
- ✅ Xử lý AJAX real-time

---

🎯 **Tip**: Để có trải nghiệm tốt nhất, hãy chụp ảnh bìa sách trong điều kiện ánh sáng tốt và đảm bảo text rõ ràng! 