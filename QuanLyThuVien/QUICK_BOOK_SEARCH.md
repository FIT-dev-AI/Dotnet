# 📱 Quick Book Search - Tìm kiếm sách bằng ảnh

## 🎯 **Tổng quan**

Tính năng **Quick Book Search** cho phép độc giả chụp ảnh bìa sách để tìm kiếm nhanh trong thư viện với hiển thị trạng thái chi tiết. Đây là tính năng AI-powered sử dụng OCR để nhận diện thông tin từ ảnh bìa sách.

## ✨ **Tính năng chính**

### 🔍 **Tìm kiếm thông minh**
- **AI OCR**: Nhận diện tự động tên sách và tác giả từ ảnh bìa
- **Matching Score**: Thuật toán tính điểm khớp từ 0-100%
- **Multiple suggestions**: Hiển thị nhiều kết quả khớp có thể
- **Fuzzy search**: Tìm kiếm mờ với text similarity

### 📊 **Hiển thị trạng thái sách**
- **Có sẵn**: Sách còn trong kho và có thể mượn
- **Sắp hết**: Còn ≤ 5 cuốn (cảnh báo màu vàng)
- **Đang mượn hết**: Tất cả sách đã được mượn
- **Hết hàng**: Không còn sách trong kho
- **Đặt chỗ**: Khả năng đặt chỗ khi hết sách

### 🎨 **Giao diện người dùng**
- **Responsive design**: Tối ưu cho mobile và desktop
- **Drag & drop**: Kéo thả ảnh dễ dàng
- **Camera capture**: Chụp ảnh trực tiếp trên mobile
- **Real-time feedback**: Thông báo trạng thái ngay lập tức

## 📋 **Hướng dẫn sử dụng**

### 1. **Truy cập tính năng**
- Đăng nhập với vai trò **Độc giả**
- Vào menu **"Tìm kiếm bằng ảnh"** (icon camera)

### 2. **Chụp/chọn ảnh**
- **Desktop**: Kéo thả ảnh hoặc click "Chọn file"
- **Mobile**: Nhấn "Chụp ảnh bằng camera" hoặc chọn từ thư viện
- **Định dạng hỗ trợ**: JPG, PNG, BMP, TIFF (tối đa 10MB)

### 3. **Xem kết quả**
- **Thông tin OCR**: Hiển thị tên sách và tác giả được nhận diện
- **Độ chính xác**: Confidence score từ OCR engine
- **Danh sách sách**: Các sách khớp với điểm số matching
- **Trạng thái**: Badge màu hiển thị tình trạng từng sách

### 4. **Thao tác với kết quả**
- **Xem chi tiết**: Click vào sách để xem thông tin đầy đủ
- **Mượn sách**: Tạo yêu cầu mượn sách trực tiếp
- **Đặt chỗ**: Đặt chỗ khi sách hết

## 🏗️ **Kiến trúc kỹ thuật**

### **Backend Services**
```
IBookSearchService
├── SearchBooksFromImageAsync()     // Tìm kiếm từ ảnh
├── FindMatchingBooksAsync()        // Tìm sách khớp trong DB
├── CalculateBookStatusAsync()      // Tính trạng thái sách
└── GetBookSearchStatsAsync()       // Thống kê kho sách
```

### **AI & Matching Algorithm**
- **OCR Engine**: Tesseract với multi-config strategy
- **Text Similarity**: Jaccard similarity + fuzzy matching
- **Weight System**: Title (60%) + Author (30%) + Others (10%)
- **Threshold**: Minimum 20% match score để hiển thị

### **Database Integration**
- **Real-time status**: Tính toán trạng thái từ PhieuMuon và YeuCauMuonSach
- **Performance**: Optimized queries với Include() for related data
- **Scalability**: Async/await pattern cho all database operations

## 📊 **Metrics & Analytics**

### **Performance Tracking**
- Processing time measurement
- Search result accuracy
- User interaction tracking
- Error rate monitoring

### **Business Metrics**
- Search success rate
- Book discovery rate
- Borrow request conversion
- User engagement

## 🔧 **Configuration**

### **OCR Settings**
```csharp
// Multiple OCR configurations for best accuracy
Config 1: English Only (best for English books)
Config 2: Auto Page Segmentation
Config 3: Single Text Line
Config 4: Sparse Text
Config 5: Vietnamese + English (fallback)
```

### **Matching Thresholds**
```csharp
Exact Match: ≥ 90% (green border)
High Match: ≥ 70% (yellow border)
Valid Match: ≥ 20% (shown in results)
```

### **File Limits**
- Maximum file size: 10MB
- Supported formats: JPG, PNG, BMP, TIFF
- Processing timeout: 30 seconds

## 🚀 **API Endpoints**

```
GET  /BookSearch/Index                    // Trang chính
POST /BookSearch/SearchFromImage          // Tìm kiếm qua AJAX
POST /BookSearch/CreateBorrowRequest      // Tạo yêu cầu mượn
POST /BookSearch/DeleteSearchImage       // Xóa ảnh upload
GET  /BookSearch/GetBookStats            // Thống kê kho sách
```

## 🎯 **Use Cases**

### **Độc giả thường**
1. Thấy sách hay ở nơi khác → Chụp ảnh → Kiểm tra thư viện có không
2. Muốn mượn sách nhưng không nhớ tên chính xác
3. Tìm sách tương tự dựa trên bìa sách

### **Sinh viên**
1. Thấy sách tham khảo → Nhanh chóng kiểm tra availability
2. Cần sách cho assignment → Tìm và đặt chỗ ngay

### **Người cao tuổi**
1. Khó gõ text → Dùng ảnh thay thế
2. Interface đơn giản → Chỉ cần chụp và xem

## 🔒 **Security & Privacy**

### **File Handling**
- Ảnh được lưu tạm thời với unique filename
- Auto cleanup ảnh cũ
- Không lưu trữ lâu dài

### **Access Control**
- Chỉ cho phép user với role "Độc giả"
- Session-based authentication
- Secure file upload validation

## 📈 **Future Enhancements**

### **Phase 2 Features**
- [ ] Barcode scanning support
- [ ] Book recommendation based on search history
- [ ] Social sharing của kết quả tìm kiếm
- [ ] Integration với external book databases
- [ ] Voice search capability

### **Performance Optimizations**
- [ ] Image compression before OCR
- [ ] Caching cho frequent searches
- [ ] Background processing for heavy operations
- [ ] CDN integration for image storage

## 🐛 **Troubleshooting**

### **Common Issues**

**OCR không chính xác?**
- Đảm bảo ảnh rõ nét, ánh sáng đủ
- Text trên bìa không bị che khuất
- Thử chụp ảnh từ góc độ khác

**Không tìm thấy sách?**
- Kiểm tra sách có trong database không
- Thử tìm kiếm thủ công bằng tra cứu sách
- Liên hệ thư viện để thêm sách mới

**Upload ảnh lỗi?**
- Kiểm tra kích thước file (< 10MB)
- Đảm bảo định dạng được hỗ trợ
- Thử ảnh khác hoặc refresh page

### **Performance Issues**
- Processing time > 10s → Kiểm tra kết nối internet
- Server error → Kiểm tra tessdata files
- Memory issues → Restart application

## 📞 **Support**

Nếu gặp vấn đề với tính năng Quick Book Search:
1. Kiểm tra log trong browser console
2. Thử refresh page và upload lại
3. Liên hệ admin hệ thống với error details
4. Sử dụng tính năng "Tra cứu sách" như backup

---

## 🎉 **Conclusion**

Tính năng **Quick Book Search** mang lại trải nghiệm tìm kiếm sách hiện đại và tiện lợi, kết hợp AI OCR với giao diện thân thiện để giúp độc giả nhanh chóng tìm thấy sách mong muốn trong thư viện. Đây là bước tiến quan trọng trong việc số hóa và hiện đại hóa hệ thống quản lý thư viện. 