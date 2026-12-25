import json
import uuid
from contextlib import nullcontext

import cv2
import numpy as np
from flask import Blueprint, current_app, request

from app.auth import require_service_auth
from app.config import MAX_IMAGE_BYTES
from app.services.face_recognizer import extract_face_feature, compare_face_features

face_api = Blueprint("face_api", __name__, url_prefix="/v1")


def validate_correlation_id():
    try:
        return str(uuid.UUID(request.headers.get("X-Correlation-ID", "")))
    except ValueError:
        return None


def read_image():
    files = request.files.getlist("image")
    if len(files) != 1 or len(request.files) != 1:
        raise ValueError()
    data = files[0].read(MAX_IMAGE_BYTES + 1)
    if not data or len(data) > MAX_IMAGE_BYTES:
        raise ValueError()
    return data


def read_reference():
    values = request.form.getlist("reference_feature")
    if len(values) != 1 or len(values[0]) > 8192:
        raise ValueError()
    vector = json.loads(values[0])
    if (not isinstance(vector, list) or len(vector) != 128 or
            any(type(x) not in (int, float) or not -1e12 <= x <= 1e12 for x in vector)):
        raise ValueError()
    reference = np.asarray(vector, dtype=np.float32).reshape(1, 128)
    if not np.any(reference):
        raise ValueError()
    return reference


def process(verify):
    correlation_id = validate_correlation_id()
    if correlation_id is None:
        return {"error": "Invalid correlation ID."}, 400
    reference = feature = None
    try:
        if set(request.form) != ({"reference_feature"} if verify else set()):
            raise ValueError()
        data = read_image()
        reference = read_reference() if verify else None
        config = current_app.config
        result = {"correlation_id": correlation_id, "feature_version": "sface-128-v1"}
        # YuNet input size and recognizer buffers are shared across Waitress threads.
        with config.get("MODEL_LOCK", nullcontext()):
            recognizer = config["FACE_RECOGNIZER"]
            feature = extract_face_feature(data, config["FACE_DETECTOR"], recognizer)
            if feature.size != 128 or not np.isfinite(feature).all() or not np.any(feature):
                raise RuntimeError("Invalid model output")
            if verify:
                score = compare_face_features(feature, reference, recognizer)
                if not np.isfinite(score) or abs(score) > 1.00001:
                    raise RuntimeError("Invalid model output")
                result["similarity"] = float(np.clip(score, -1.0, 1.0))
            else:
                result["feature"] = feature.reshape(-1).tolist()
        return result, 200
    except (ValueError, OverflowError, RecursionError, cv2.error):
        return {"correlation_id": correlation_id, "error": "Invalid image or reference."}, 400

    finally:
        for vector in (feature, reference):
            if isinstance(vector, np.ndarray) and vector.flags.writeable:
                vector.fill(0)


@face_api.post("/enroll")
@require_service_auth()
def enroll():
    return process(False)


@face_api.post("/verify")
@require_service_auth()
def verify():
    return process(True)
