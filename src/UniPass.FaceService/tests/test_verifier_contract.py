import io
import json
import secrets
import sys
import unittest
import uuid
from pathlib import Path
from unittest.mock import patch

import cv2
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from app import create_app


class VerifierContractTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.key = secrets.token_hex(32)
        cls.headers = {"X-UniPass-Service-Key": cls.key, "X-Correlation-ID": str(uuid.uuid4())}
        cls.client = create_app().test_client()
        cls.picture = (Path(__file__).parent / "images/test_face.jpg").read_bytes()

    def post(self, data, route="enroll"):
        with patch("app.auth.SERVICE_AUTH_KEY", self.key):
            return self.client.post("/v1/" + route, headers=self.headers, data=data)

    def test_no_face(self):
        _, blank = cv2.imencode(".png", np.zeros((360, 480, 3), np.uint8))
        result = self.post({"image": (io.BytesIO(blank.tobytes()), "blank.png")})
        self.assertEqual(result.status_code, 400)
        self.assertEqual(result.json["correlation_id"], self.headers["X-Correlation-ID"])
        self.assertNotIn("feature", result.json)

    def test_extra_file_is_rejected(self):
        result = self.post({"image": (io.BytesIO(self.picture), "a.jpg"),
                            "extra": (io.BytesIO(self.picture), "b.jpg")})
        self.assertEqual(result.status_code, 400)

    def test_unsupported_even_if_decodable(self):
        picture = cv2.imdecode(np.frombuffer(self.picture, np.uint8), cv2.IMREAD_COLOR)
        _, unsupported = cv2.imencode(".bmp", picture)
        result = self.post({"image": (io.BytesIO(unsupported.tobytes()), "fake.jpg")})
        self.assertEqual(result.status_code, 400)

    def test_controlled_nonmatch_metric_only(self):
        enrolled = self.post({"image": (io.BytesIO(self.picture), "fixture.jpg")})
        self.assertEqual(enrolled.status_code, 200)
        # A mathematical negative control exercises comparison, without a second person's face.
        control = [-x for x in enrolled.json["feature"]]
        result = self.post({"image": (io.BytesIO(self.picture), "fixture.jpg"),
                            "reference_feature": json.dumps(control)}, "verify")
        self.assertEqual(result.status_code, 200)
        self.assertLess(result.json["similarity"], -0.99)
        self.assertNotIn("feature", result.json)
        self.assertNotIn("attendance", result.json)

    def test_empty_and_bad_signature(self):
        for value in [b"", b"\xff\xd8\xffbroken", b"not an image"]:
            with self.subTest(length=len(value)):
                response = self.post({"image": (io.BytesIO(value), "a.jpg")})
                self.assertEqual(response.status_code, 400)
                self.assertNotIn("feature", response.json)
