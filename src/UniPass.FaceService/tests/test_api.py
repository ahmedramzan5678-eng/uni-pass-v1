import io
import json
import sys
import unittest
from pathlib import Path
from unittest.mock import patch

import numpy as np
from flask import Flask

PROJECT_ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(PROJECT_ROOT / "src" / "UniPass.FaceService"))

from app.routes import face_api

TEST_KEY = "test-only-secret-key"
CORRELATION_ID = "12345678-1234-4234-8234-123456789abc"


class FaceApiTests(unittest.TestCase):

    def setUp(self):
        self.app = Flask(__name__)
        self.app.config["MAX_CONTENT_LENGTH"] = 5 * 1024 * 1024
        self.app.config["FACE_DETECTOR"] = object()
        self.app.config["FACE_RECOGNIZER"] = object()
        self.app.register_blueprint(face_api)
        self.client = self.app.test_client()

        self.headers = {
            "X-UniPass-Service-Key": TEST_KEY,
            "X-Correlation-ID": CORRELATION_ID
        }

    def test_enroll_rejects_missing_authentication(self):
        with patch("app.auth.SERVICE_AUTH_KEY", TEST_KEY):
            response = self.client.post(
                "/v1/enroll",
                headers={"X-Correlation-ID": CORRELATION_ID}
            )
        self.assertEqual(response.status_code, 401)

    def test_enroll_rejects_invalid_correlation_id(self):
        headers = dict(self.headers)
        headers["X-Correlation-ID"] = "not-a-uuid"

        with patch("app.auth.SERVICE_AUTH_KEY", TEST_KEY):
            response = self.client.post("/v1/enroll", headers=headers)

        self.assertEqual(response.status_code, 400)

    def test_verify_rejects_missing_authentication(self):
        with patch("app.auth.SERVICE_AUTH_KEY", TEST_KEY):
            response = self.client.post(
                "/v1/verify",
                headers={"X-Correlation-ID": CORRELATION_ID}
            )
        self.assertEqual(response.status_code, 401)

    def test_verify_rejects_missing_image(self):
        with patch("app.auth.SERVICE_AUTH_KEY", TEST_KEY):
            response = self.client.post(
                "/v1/verify",
                data={"reference_feature": "[0.0]"},
                headers=self.headers
            )
        self.assertEqual(response.status_code, 400)

    @patch("app.routes.extract_face_feature")
    @patch("app.auth.SERVICE_AUTH_KEY", TEST_KEY)
    def test_enroll_success(self, mock_extract):
        mock_extract.return_value = np.zeros((1, 128), dtype=np.float32)

        response = self.client.post(
            "/v1/enroll",
            data={"image": (io.BytesIO(b"test-image"), "test.jpg")},
            headers=self.headers
        )

        self.assertEqual(response.status_code, 200)
        self.assertEqual(response.json["correlation_id"], CORRELATION_ID)
        self.assertEqual(len(response.json["feature"]), 128)

    @patch("app.routes.compare_face_features", return_value=0.75)
    @patch("app.routes.extract_face_feature")
    @patch("app.auth.SERVICE_AUTH_KEY", TEST_KEY)
    def test_verify_success(self, mock_extract, mock_compare):
        mock_extract.return_value = np.zeros((1, 128), dtype=np.float32)

        response = self.client.post(
            "/v1/verify",
            data={
                "image": (io.BytesIO(b"test-image"), "test.jpg"),
                "reference_feature": json.dumps([0.0] * 128)
            },
            headers=self.headers
        )

        self.assertEqual(response.status_code, 200)
        self.assertEqual(response.json["similarity"], 0.75)
        self.assertEqual(response.json["correlation_id"], CORRELATION_ID)

    @patch("app.auth.SERVICE_AUTH_KEY", TEST_KEY)
    def test_verify_rejects_wrong_feature_length(self):
        response = self.client.post(
            "/v1/verify",
            data={
                "image": (io.BytesIO(b"test-image"), "test.jpg"),
                "reference_feature": json.dumps([0.0] * 10)
            },
            headers=self.headers
        )

        self.assertEqual(response.status_code, 400)


if __name__ == "__main__":
    unittest.main(verbosity=2)
