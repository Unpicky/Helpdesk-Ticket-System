from typing import Literal

from pydantic import BaseModel, Field


PriorityLevel = Literal["Low", "Medium", "High", "Critical"]


class ConversationItem(BaseModel):
    authorRole: str = Field(min_length=1, max_length=64)
    message: str = Field(min_length=1, max_length=4000)
    createdAt: str | None = None


class ClassifyRequest(BaseModel):
    title: str = Field(min_length=1, max_length=200)
    description: str = Field(min_length=1, max_length=4000)
    categories: list[str] = Field(default_factory=list)


class ClassifyResponse(BaseModel):
    available: bool
    category: str | None = None
    priority: PriorityLevel | None = None
    tags: list[str] = Field(default_factory=list)
    confidence: float | None = None
    message: str | None = None


class DraftReplyRequest(BaseModel):
    ticketTitle: str = Field(min_length=1, max_length=200)
    ticketDescription: str = Field(min_length=1, max_length=4000)
    conversation: list[ConversationItem] = Field(default_factory=list)


class DraftReplyResponse(BaseModel):
    available: bool
    draft: str | None = None
    confidence: float | None = None
    message: str | None = None


class SummarizeRequest(BaseModel):
    ticketTitle: str = Field(min_length=1, max_length=200)
    conversation: list[ConversationItem] = Field(default_factory=list)


class SummarizeResponse(BaseModel):
    available: bool
    summary: str | None = None
    message: str | None = None
