import cv2

from app.config import YUNET_MODEL, SFACE_MODEL
from model_files import verify


def load_models():
    if not YUNET_MODEL.exists():
        raise FileNotFoundError(f"YuNet model not found: {YUNET_MODEL}")

    if not SFACE_MODEL.exists():
        raise FileNotFoundError(f"SFace model not found: {SFACE_MODEL}")

    # Reject a damaged, mismatched or partial model before calling OpenCV.
    for path in (YUNET_MODEL, SFACE_MODEL):
        verify(path, path.name)

    detector = cv2.FaceDetectorYN_create(
        str(YUNET_MODEL),
        "",
        (320, 320)
    )

    recognizer = cv2.FaceRecognizerSF_create(
        str(SFACE_MODEL),
        ""
    )

    return detector, recognizer
