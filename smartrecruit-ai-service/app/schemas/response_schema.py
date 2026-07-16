# app/schemas/response_schema.py
from pydantic import BaseModel, Field
from typing import List


class InterviewQuestionAnswer(BaseModel):
    question: str = Field(description="Câu hỏi phỏng vấn kỹ thuật")
    suggested_answer: str = Field(description="Đáp án gợi ý cho câu hỏi")


class ResumeEvaluationResponse(BaseModel):
    score: int = Field(ge=1, le=100, description="Điểm phù hợp từ 1 đến 100")
    pros: List[str] = Field(description="Danh sách ưu điểm của ứng viên")
    cons: List[str] = Field(description="Danh sách nhược điểm của ứng viên")
    questions: List[InterviewQuestionAnswer] = Field(
        min_length=5, max_length=5,
        description="Đúng 5 câu hỏi phỏng vấn kỹ thuật kèm đáp án gợi ý"
    )