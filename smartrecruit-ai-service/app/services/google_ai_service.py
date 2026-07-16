# app/services/google_ai_service.py
from google import genai
from app.config.settings import settings
from app.schemas.response_schema import ResumeEvaluationResponse
from app.prompts.evaluation_prompt import build_evaluation_prompt

client = genai.Client(api_key=settings.gemini_api_key)


def analyze_resume(job_description: str, resume_text: str) -> ResumeEvaluationResponse:
    prompt = build_evaluation_prompt(job_description, resume_text)

    response = client.models.generate_content(
        model=settings.gemini_model,
        contents=prompt,
        config={
            "response_mime_type": "application/json",
            "response_schema": ResumeEvaluationResponse,
        },
    )

    return ResumeEvaluationResponse.model_validate_json(response.text)