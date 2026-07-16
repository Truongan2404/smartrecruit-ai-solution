# app/main.py
import os 
from fastapi import FastAPI, UploadFile, File, Form, HTTPException
from app.services.pdf_parser import extract_text_from_pdf
from app.services.docx_parser import extract_text_from_docx
from app.services.google_ai_service import analyze_resume
from app.schemas.response_schema import ResumeEvaluationResponse

app = FastAPI(title="SmartRecruit AI Service")

MAX_FILE_SIZE = 5 * 1024 * 1024  # 5MB
ALLOWED_EXTENSIONS = {".pdf", ".docx"}


@app.post("/analyze", response_model=ResumeEvaluationResponse)
async def analyze(
    job_description: str = Form(...),
    cv_file: UploadFile = File(...),
):
    filename = cv_file.filename.lower()
    ext = "." + filename.rsplit(".", 1)[-1] if "." in filename else ""

    if ext not in ALLOWED_EXTENSIONS:
        raise HTTPException(status_code=400, detail="Chỉ hỗ trợ file .pdf hoặc .docx")

    file_bytes = await cv_file.read()
    if len(file_bytes) > MAX_FILE_SIZE:
        raise HTTPException(status_code=400, detail="File vượt quá 5MB")
    
    # File sẽ được lưu cố định tại: D:\Projects\smartrecruit-ai-solution\smartrecruit-ai-service\app\storage\
    storage_dir = os.path.join(os.path.dirname(os.path.abspath(__file__)), "storage")
    os.makedirs(storage_dir, exist_ok=True)
    
    file_path = os.path.join(storage_dir, cv_file.filename)
    with open(file_path, "wb") as f:
        f.write(file_bytes)
    # -------------------------------------------------------------------

    if ext == ".pdf":
        resume_text = extract_text_from_pdf(file_bytes)
    else:
        resume_text = extract_text_from_docx(file_bytes)

    if not resume_text:
        raise HTTPException(status_code=422, detail="Không trích xuất được nội dung từ CV")

    result = analyze_resume(job_description=job_description, resume_text=resume_text)
    return result


@app.get("/health")
def health_check():
    return {"status": "ok"}