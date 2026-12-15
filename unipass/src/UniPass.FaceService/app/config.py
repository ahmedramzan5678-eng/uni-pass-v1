import os
from pathlib import Path

PROJECT_ROOT = Path(__file__).resolve().parents[3]

MODEL_DIRECTORY = PROJECT_ROOT / "models" / "face"

YUNET_MODEL = MODEL_DIRECTORY / "face_detection_yunet_2023mar.onnx"
SFACE_MODEL = MODEL_DIRECTORY / "face_recognition_sface_2021dec.onnx"

HOST = "127.0.0.1"
PORT = 5001

MAX_IMAGE_BYTES = 5 * 1024 * 1024
REQUEST_TIMEOUT_SECONDS = 10

SERVICE_AUTH_KEY = os.environ.get("UNIPASS_FACE_SERVICE_KEY")
