import cv2
import numpy as np


def detect_faces(image_bytes, detector):
    if not image_bytes:
        raise ValueError("Image data is empty.")

    image_array = np.frombuffer(image_bytes, dtype=np.uint8)
    image = cv2.imdecode(image_array, cv2.IMREAD_COLOR)

    if image is None:
        raise ValueError("Invalid or unsupported image.")

    height, width = image.shape[:2]

    detector.setInputSize((width, height))

    _, detections = detector.detect(image)

    faces = []

    if detections is not None:
        for detection in detections:
            faces.append({
                "bounding_box": [
                    round(float(value), 2)
                    for value in detection[:4]
                ],
                "confidence": round(float(detection[14]), 4)
            })

    return {
        "success": True,
        "face_count": len(faces),
        "faces": faces
    }
