from abc import ABC, abstractmethod
from dataclasses import dataclass, field

import httpx


@dataclass
class ModelConfig:
    base_url: str
    remote_name: str
    api_key: str = ""
    headers: dict[str, str] = field(default_factory=dict)
    timeout: float = 120
    params: dict = field(default_factory=dict)


@dataclass
class ChatResult:
    text: str
    tokens_in: int = 0
    tokens_out: int = 0


class Provider(ABC):
    """Cổng ra tới một loại model; pipeline chỉ biết giao diện này."""

    @abstractmethod
    async def chat(self, client: httpx.AsyncClient, model: ModelConfig, system: str, user: str,
                   images: list[str], json_mode: bool) -> ChatResult:
        ...
