import sys
import unittest
from pathlib import Path

import numpy as np

PROJECT_ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(PROJECT_ROOT / "src" / "UniPass.FaceService"))

from app.services.model_loader import load_models
from app.services.face_recognizer import (
    extract_face_feature,
    compare_face_features
)


class FaceRecognizerTests(unittest.TestCase):

    @classmethod
    def setUpClass(cls):
        cls.detector, cls.recognizer = load_models()
        cls.image_path = (
            PROJECT_ROOT
            / "src"
            / "UniPass.FaceService"
            / "tests"
            / "images"
            / "test_face.jpg"
        )
        cls.image_bytes = cls.image_path.read_bytes()

    def test_same_image_comparison(self):
        feature1 = extract_face_feature(
            self.image_bytes, self.detector, self.recognizer
        )
        feature2 = extract_face_feature(
            self.image_bytes, self.detector, self.recognizer
        )

        similarity = compare_face_features(
            feature1, feature2, self.recognizer
        )

        self.assertTrue(np.isfinite(similarity))
        self.assertAlmostEqual(similarity, 1.0, places=5)

    def test_invalid_image_rejected(self):
        with self.assertRaises(ValueError):
            extract_face_feature(
                b"invalid image",
                self.detector,
                self.recognizer
            )

    def test_blank_image_rejected(self):
        import cv2

        blank = np.zeros((480, 640, 3), dtype=np.uint8)
        success, encoded = cv2.imencode(".jpg", blank)

        self.assertTrue(success)

        with self.assertRaises(ValueError):
            extract_face_feature(
                encoded.tobytes(),
                self.detector,
                self.recognizer
            )


if __name__ == "__main__":
    unittest.main(verbosity=2)
