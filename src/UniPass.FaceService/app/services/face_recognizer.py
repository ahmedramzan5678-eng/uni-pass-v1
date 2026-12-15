import cv2
import numpy as np


def extract_face_feature(image_bytes, detector, recognizer):
    if not image_bytes:
        raise ValueError("Image data is empty.")

    if not image_bytes.startswith((b"\xff\xd8\xff", b"\x89PNG\r\n\x1a\n")):
        raise ValueError("Only JPEG and PNG are supported.")

    image_array = np.frombuffer(image_bytes, dtype=np.uint8)
    image = cv2.imdecode(image_array, cv2.IMREAD_COLOR)

    if image is None:
        raise ValueError("Invalid or unsupported image.")

    height, width = image.shape[:2]
    detector.setInputSize((width, height))

    _, detections = detector.detect(image)

    if detections is None or len(detections) == 0:
        raise ValueError("No face detected in the image.")

    if len(detections) != 1:
        raise ValueError("Exactly one face is required.")

    aligned_face = recognizer.alignCrop(image, detections[0])
    feature = recognizer.feature(aligned_face)

    if feature is None or not np.isfinite(feature).all():
        raise ValueError("Face feature extraction failed.")

    return feature.astype(np.float32)


def compare_face_features(feature1, feature2, recognizer):
    if feature1 is None or feature2 is None:
        raise ValueError("Both face features are required.")

    similarity = recognizer.match(
        feature1,
        feature2,
        cv2.FaceRecognizerSF_FR_COSINE
    )

    return float(similarity)
