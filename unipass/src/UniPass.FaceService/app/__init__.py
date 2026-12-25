import os
from threading import Lock

# Limit decompression before OpenCV is imported by the model loader.
os.environ["OPENCV_IO_MAX_IMAGE_PIXELS"] = str(12_000_000)
os.environ["OPENCV_IO_MAX_IMAGE_WIDTH"] = "6000"
os.environ["OPENCV_IO_MAX_IMAGE_HEIGHT"] = "6000"

from io import BytesIO
from flask import Flask, Request, request
from werkzeug.exceptions import HTTPException

from app.auth import require_service_auth
from app.services.model_loader import load_models
from app.config import MAX_IMAGE_BYTES
from app.routes import face_api, validate_correlation_id


class MemoryRequest(Request):
    """Keep bounded multipart captures out of Werkzeug's temporary-file spool."""

    def _get_file_stream(self, total_content_length, content_type, filename=None, content_length=None):
        return BytesIO()


def create_app():
    app = Flask(__name__)
    app.request_class = MemoryRequest
    app.config.update(MAX_CONTENT_LENGTH=MAX_IMAGE_BYTES, MAX_FORM_PARTS=4,
                      MAX_FORM_MEMORY_SIZE=128 * 1024, MODEL_LOCK=Lock())
    detector, recognizer = load_models()
    app.config["FACE_DETECTOR"] = detector
    app.config["FACE_RECOGNIZER"] = recognizer
    app.register_blueprint(face_api)

    @app.after_request
    def protect_response(response):
        response.headers["Cache-Control"] = "no-store"
        return response

    @app.errorhandler(Exception)
    def safe_failure(error):
        status = error.code if isinstance(error, HTTPException) else 500
        correlation = validate_correlation_id()
        app.logger.warning("Verifier failure %s %s %s", status, request.endpoint, correlation)
        return {"error": "Request refused." if status < 500 else "Verifier unavailable.",
                "correlation_id": correlation}, status

    @app.get("/health")
    @require_service_auth()
    def health():
        return {"status": "healthy", "service": "UniPass FaceService",
                "models": "loaded", "feature_version": "sface-128-v1"}, 200

    return app
