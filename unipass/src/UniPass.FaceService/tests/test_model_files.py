from hashlib import sha256
from io import BytesIO
import sys
from pathlib import Path
from unittest.mock import patch

import pytest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import model_files


def test_provision_uses_exact_artifact_and_preserves_existing_files(tmp_path):
    name = "example_model.onnx"
    path = tmp_path / name
    with patch.dict(model_files.MODELS, {name: (4, sha256(b"data").hexdigest())}, clear=True):
        with pytest.raises(FileNotFoundError):
            model_files.provision(tmp_path, False)
        for bad in (b"x", b"xxxx", b"xxxxx"):
            with patch("model_files.urlopen", return_value=BytesIO(bad)), pytest.raises(ValueError):
                model_files.provision(tmp_path, True)
            assert not list(tmp_path.iterdir())
        with patch("model_files.urlopen", return_value=BytesIO(b"data")):
            model_files.provision(tmp_path, True)
        model_files.provision(tmp_path, False)
        path.write_bytes(b"else")
        with patch("model_files.urlopen") as fetch, pytest.raises(ValueError):
            model_files.provision(tmp_path, True)
        fetch.assert_not_called()
        assert path.read_bytes() == b"else"
