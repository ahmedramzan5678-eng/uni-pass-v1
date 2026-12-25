import io
import json
import secrets
import sys
import uuid
from pathlib import Path
from unittest.mock import patch

import pytest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from app import create_app
from app.config import MAX_IMAGE_BYTES
from app.services.model_loader import load_models


@pytest.fixture(scope="module")
def service():
    key = secrets.token_hex(32)
    with patch("app.auth.SERVICE_AUTH_KEY", key):
        yield create_app().test_client(), {"X-UniPass-Service-Key": key,
                                           "X-Correlation-ID": str(uuid.uuid4())}


def test_unconfigured_fails_closed(service):
    with patch("app.auth.SERVICE_AUTH_KEY", None):
        assert service[0].get("/health").status_code == 503


def test_real_models_in_http_pipeline(service):
    client, headers = service
    assert client.get("/health").status_code == 401
    assert client.get("/health", headers=headers).status_code == 200
    image = (Path(__file__).parent / "synthetic/avatar.jpg").read_bytes()
    response = client.post("/v1/enroll", headers=headers, data={"image": (io.BytesIO(image), "a.jpg")})
    assert response.status_code == 200
    assert len(response.json["feature"]) == 128
    match = client.post("/v1/verify", headers=headers, data={
        "image": (io.BytesIO(image), "b.jpg"), "reference_feature": json.dumps(response.json["feature"])})
    assert match.status_code == 200
    assert match.json["similarity"] == pytest.approx(1, abs=1e-5)
    assert match.headers["Cache-Control"] == "no-store"


@pytest.mark.parametrize("data", ["secret-test-input", "[NaN]" , "{}", "[true]" ,
                                   json.dumps(["1"] * 128), json.dumps([[0] * 128]), "[" * 1500])
def test_bad_reference(service, data):
    client, headers = service
    r = client.post("/v1/verify", headers=headers, data={
        "image": (io.BytesIO(b"bad"), "a.jpg"), "reference_feature": data})
    assert r.status_code == 400
    assert r.json["error"] == "Invalid image or reference."


def test_size_limit(service):
    client, headers = service
    response = client.post("/v1/enroll", headers=headers,
                           data={"image": (io.BytesIO(bytes(MAX_IMAGE_BYTES)), "file")})
    assert response.status_code == 413 and response.is_json


def test_error_redaction(service, caplog):
    client, headers = service
    with patch("app.routes.extract_face_feature", side_effect=RuntimeError("sensitive detail")):
        response = client.post("/v1/enroll", headers=headers, data={"image": (io.BytesIO(b"x"), "x")})
        assert response.status_code == 500
        assert response.json["correlation_id"] == headers["X-Correlation-ID"]
        assert "sensitive detail" not in caplog.text + response.text
        assert headers["X-UniPass-Service-Key"] not in caplog.text + response.text


@pytest.mark.parametrize("model", ["YUNET_MODEL", "SFACE_MODEL"])
def test_missing_model(model, tmp_path):
    with patch("app.services.model_loader." + model, tmp_path / "missing"):
        with pytest.raises(FileNotFoundError):
            load_models()


def test_unexpected_fields_and_zero_reference_rejected(service):
    client, headers = service
    picture = (Path(__file__).parent / "synthetic/avatar.jpg").read_bytes()
    for route, fields in [("enroll", {"identity": "test"}),
                          ("verify", {"reference_feature": json.dumps([0] * 128)})]:
        reply = client.post("/v1/" + route, headers=headers, data={
            "image": (io.BytesIO(picture), "sample.jpg"), **fields})
        assert reply.status_code == 400
        assert "feature" not in reply.json


def test_bounded_upload_does_not_spool_to_disk(service):
    request_type = service[0].application.request_class
    capture = request_type._get_file_stream(None, 1024 * 1024, "image/jpeg")
    assert isinstance(capture, io.BytesIO)


def test_corrupt_weights_are_rejected_before_inference(tmp_path):
    from app.config import YUNET_MODEL
    file = tmp_path / YUNET_MODEL.name
    file.write_bytes(b"partial")
    with patch("app.services.model_loader.YUNET_MODEL", file), pytest.raises(ValueError):
        load_models()
