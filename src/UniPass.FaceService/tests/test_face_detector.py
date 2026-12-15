import sys
import unittest
from pathlib import Path

import cv2
import numpy as np

PROJECT_ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(PROJECT_ROOT / "src" / "UniPass.FaceService"))

from app.services.model_loader import load_models
from app.services.face_detector import detect_faces


class FaceDetectorTests(unittest.TestCase):

    @classmethod
    def setUpClass(cls):
        cls.detector, cls.recognizer = load_models()

    def test_invalid_image(self):
        with self.assertRaises(ValueError):
            detect_faces(b"this is not a valid image", self.detector)

    def test_no_face_detected(self):
        blank_image = np.zeros((480, 640, 3), dtype=np.uint8)

        success, encoded_image = cv2.imencode(".jpg", blank_image)
        self.assertTrue(success)

        result = detect_faces(encoded_image.tobytes(), self.detector)

        self.assertTrue(result["success"])
        self.assertEqual(result["face_count"], 0)
        self.assertEqual(result["faces"], [])


if __name__ == "__main__":
    unittest.main(verbosity=2)
