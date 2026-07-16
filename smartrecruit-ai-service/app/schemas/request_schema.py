# app/schemas/request_schema.py
from pydantic import BaseModel


class AnalyzeRequestMeta(BaseModel):
    job_description: str