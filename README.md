# 🚀 SmartRecruit AI

**SmartRecruit AI** là hệ thống hỗ trợ tuyển dụng thông minh, tự động hoá quy trình sàng lọc CV, so khớp ứng viên với mô tả công việc (JD), chấm điểm mức độ phù hợp bằng AI, và hỗ trợ tổ chức phỏng vấn (tạo câu hỏi, lên lịch, quản lý kết quả). Hệ thống được xây dựng theo kiến trúc **2 service độc lập giao tiếp qua HTTP**: một Web App bằng **ASP.NET Core MVC** đóng vai trò giao diện & điều phối, và một **AI Service viết bằng Python (FastAPI)** đóng vai trò "bộ não" xử lý AI.

---

## 📌 Vấn đề cần giải quyết

Nhà tuyển dụng (HR) thường phải đọc thủ công hàng trăm CV cho mỗi vị trí tuyển dụng, tốn nhiều thời gian để đánh giá mức độ phù hợp và chuẩn bị câu hỏi phỏng vấn chuyên môn. **SmartRecruit AI** giải quyết bài toán này bằng cách:

- Tự động trích xuất nội dung CV (PDF/DOCX)
- So khớp CV với JD bằng LLM (Google Gemini)
- Chấm điểm mức độ phù hợp (0–100), liệt kê điểm mạnh/điểm yếu
- Tự động sinh bộ câu hỏi phỏng vấn kỹ thuật theo từng ứng viên
- Quản lý toàn bộ vòng đời: hồ sơ ứng viên → lịch phỏng vấn → kết quả → báo cáo, cập nhật trạng thái theo thời gian thực (SignalR)

**Quy trình xử lý (Workflow):**

1. **Ingestion** – HR đăng nhập (ASP.NET Core Identity), tạo Job Description, upload CV ứng viên (PDF/DOCX) qua form.
2. **Extraction** – Backend .NET forward file sang AI Service; Python dùng `pdfplumber`/`python-docx` để trích xuất text thô, loại bỏ định dạng/hình ảnh.
3. **AI Analysis** – AI Service ghép JD + CV text vào prompt chuyên dụng, gọi Google Gemini (`google-genai`), ép kết quả trả về đúng schema JSON (Pydantic) gồm: điểm phù hợp, điểm mạnh, điểm yếu, câu hỏi phỏng vấn đề xuất.
4. **Storage** – Backend .NET deserialize JSON → Entity Framework Core lưu vào SQL Server (`Candidate`, `InterviewQuestion`, `InterviewSession`, `InterviewAnswer`...).
5. **Realtime Update** – SignalR (`CandidateStatusHub`) đẩy trạng thái xử lý xong về Dashboard, không cần reload trang.
6. **Interview Management** – HR lên lịch phỏng vấn, tiến hành phỏng vấn với bộ câu hỏi gợi ý, ghi nhận câu trả lời, xem báo cáo/so sánh ứng viên.

---

## 🧩 Tính năng chính

- 🔐 Quản lý người dùng & phân quyền (ASP.NET Core Identity)
- 📄 Upload & phân tích CV (PDF/DOCX) tự động bằng AI
- 📊 Chấm điểm mức độ phù hợp CV ↔ JD (thang điểm 0–100)
- 💡 Tự động sinh câu hỏi phỏng vấn kỹ thuật theo từng ứng viên
- 🗓️ Lên lịch & tiến hành phỏng vấn (Interview Session/Question/Answer)
- 📈 Dashboard theo dõi trạng thái ứng viên theo thời gian thực (SignalR)
- 🔍 So sánh nhiều ứng viên cùng lúc
- 📑 Báo cáo tổng hợp kết quả tuyển dụng

---

## ⚙️ Công nghệ sử dụng

### Backend Web (`SmartRecruit.Web`)
| Thành phần | Công nghệ |
|---|---|
| Framework | ASP.NET Core MVC (.NET 10) |
| ORM | Entity Framework Core (SQL Server) |
| Realtime | SignalR |
| Authentication | ASP.NET Core Identity |
| Giao tiếp AI Service | HttpClient (`PythonAiServiceClient`) |
| Export dữ liệu | ClosedXML (Excel) |

### AI Service (`smartrecruit-ai-service`)
| Thành phần | Công nghệ |
|---|---|
| Framework | FastAPI |
| AI Model | Google Gemini (`google-genai`) |
| PDF Parsing | `pdfplumber`, `pypdfium2` |
| DOCX Parsing | `python-docx` |
| Data Validation | Pydantic / `pydantic-settings` |
| Server | Uvicorn |

---

## 🚀 Hướng dẫn cài đặt & chạy

### 1. AI Service (Python)

```bash
cd smartrecruit-ai-service
python -m venv venv
venv\Scripts\activate      # Windows
pip install fastapi "uvicorn[standard]" pdfplumber python-docx google-genai pydantic pydantic-settings python-dotenv python-multipart
```

Tạo file `.env` từ `.env.example` và khai báo API key:

```
GEMINI_API_KEY=your_google_ai_api_key
```

Chạy service:

```bash
uvicorn app.main:app --reload
```

### 2. Web App (.NET)

```bash
cd SmartRecruit.Web
dotnet restore
dotnet ef database update
dotnet run
```

Cập nhật `appsettings.json` với connection string SQL Server và URL của AI Service:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=...;Database=SmartRecruitDb;..."
  },
  "PythonAiService": {
    "BaseUrl": "http://localhost:8000"
  }
}
```

---

## 🗺️ Định hướng phát triển

- [ ] Tích hợp thêm nhà cung cấp AI khác (OpenAI, Ollama chạy local)
- [ ] Xử lý bất đồng bộ CV hàng loạt (background job / queue)
- [ ] Tối ưu prompt engineering cho từng ngành nghề cụ thể
- [ ] Đóng gói Docker (Dockerfile + docker-compose) cho cả 2 service
- [ ] Thêm test tự động (unit test / integration test)

---

## 📄 License

Dự án cá nhân — mục đích học tập.
