import sys
import unittest
from pathlib import Path
from unittest.mock import patch

from flask import Flask

PROJECT_ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(PROJECT_ROOT / "src" / "UniPass.FaceService"))

from app.auth import require_service_auth


TEST_KEY = "test-only-secret-key-for-unit-tests"


class AuthenticationTests(unittest.TestCase):

    def setUp(self):
        self.app = Flask(__name__)

        @self.app.get("/protected")
        @require_service_auth()
        def protected():
            return {"status": "authorized"}, 200

        self.client = self.app.test_client()

    def test_missing_key_rejected(self):
        with patch("app.auth.SERVICE_AUTH_KEY", TEST_KEY):
            response = self.client.get("/protected")

        self.assertEqual(response.status_code, 401)

    def test_incorrect_key_rejected(self):
        with patch("app.auth.SERVICE_AUTH_KEY", TEST_KEY):
            response = self.client.get(
                "/protected",
                headers={"X-UniPass-Service-Key": "wrong-key"}
            )

        self.assertEqual(response.status_code, 401)

    def test_correct_key_accepted(self):
        with patch("app.auth.SERVICE_AUTH_KEY", TEST_KEY):
            response = self.client.get(
                "/protected",
                headers={"X-UniPass-Service-Key": TEST_KEY}
            )

        self.assertEqual(response.status_code, 200)
        self.assertEqual(response.json["status"], "authorized")


if __name__ == "__main__":
    unittest.main(verbosity=2)
