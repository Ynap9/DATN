"""Chạy sh.ai/ocr trên máy dev: lấy biến OCR_* từ sh.ai/.env, thay bản đang giữ cổng rồi khởi động."""
import argparse
import os
import subprocess
import sys
from pathlib import Path

import uvicorn

ROOT = Path(__file__).resolve().parent


def load_env():
    env_file = ROOT / ".env"
    if not env_file.exists():
        sys.exit(f"Thiếu {env_file} (chép từ .env.example rồi điền OCR_INTERNAL_KEY)")
    for line in env_file.read_text(encoding="utf-8-sig").splitlines():
        name, separator, value = line.partition("=")
        if separator and name.strip().startswith("OCR_"):
            os.environ[name.strip()] = value.strip()


def run(*command):
    return subprocess.run(command, capture_output=True, text=True, errors="replace").stdout


def free_port(port):
    # Chỉ tắt tiến trình python đang giữ cổng; chương trình khác chiếm cổng thì dừng lại để người chạy tự xử lý
    if os.name != "nt":
        return
    pids = set()
    for line in run("netstat", "-ano", "-p", "TCP").splitlines():
        parts = line.split()
        if len(parts) == 5 and parts[1].endswith(f":{port}") and parts[3] == "LISTENING":
            pids.add(parts[4])
    for pid in pids:
        info = run("tasklist", "/FI", f"PID eq {pid}", "/FO", "CSV", "/NH").strip()
        if not info.lower().startswith('"python'):
            sys.exit(f"Cổng {port} đang bị chương trình khác giữ (PID {pid})")
        run("taskkill", "/PID", pid, "/F")


if __name__ == "__main__":
    # Console Windows mặc định cp1252: log tiếng Việt làm tiến trình chết UnicodeEncodeError ngay khi khởi động
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    sys.stderr.reconfigure(encoding="utf-8", errors="replace")
    parser = argparse.ArgumentParser(description="Chạy dịch vụ OCR")
    parser.add_argument("--port", type=int, default=8001)
    args = parser.parse_args()
    load_env()
    os.environ.setdefault("OCR_LOG_DIR", str(ROOT / "logs"))
    free_port(args.port)
    print(f"sh.ai OCR: http://127.0.0.1:{args.port}  (Ctrl+C để dừng)", flush=True)
    # log_config=None để lỗi của uvicorn đi chung định dạng và file log của ứng dụng
    uvicorn.run("app.main:app", app_dir=str(ROOT / "ocr"), port=args.port, log_config=None)
