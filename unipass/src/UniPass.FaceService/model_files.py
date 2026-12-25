"""Pinned model downloads for the local verifier. No credentials or test images required."""
from hashlib import sha256
from pathlib import Path
from tempfile import NamedTemporaryFile
from urllib.request import urlopen
import argparse

DIRECTORY = Path(__file__).resolve().parents[2] / "models" / "face"
MODELS = {
    "face_detection_yunet_2023mar.onnx": (
        232589, "8f2383e4dd3cfbb4553ea8718107fc0423210dc964f9f4280604804ed2552fa4"
    ),
    "face_recognition_sface_2021dec.onnx": (
        38696353, "0ba9fbfa01b5270c96627c4ef784da859931e02f04419c829e83484087c34e79"
    ),
}


def verify(path: Path, name: str):
    size, checksum = MODELS[name]
    if path.stat().st_size != size:
        raise ValueError(f"{name} has the wrong size")
    digest = sha256()
    with path.open("rb") as data:
        for chunk in iter(lambda: data.read(262144), b""):
            digest.update(chunk)
    if digest.hexdigest() != checksum:
        raise ValueError(f"{name} failed SHA-256 verification")


def provision(directory: Path, download: bool):
    for name, (limit, _) in MODELS.items():
        dest = directory / name
        if download and not dest.exists():
            directory.mkdir(exist_ok=True, parents=True)
            group = name.rsplit("_", 1)[0]
            url = f"https://media.githubusercontent.com/media/opencv/opencv_zoo/main/models/{group}/{name}"
            with NamedTemporaryFile(dir=directory, delete=False) as temp:
                stage = Path(temp.name)
            try:
                with urlopen(url, timeout=60) as source, stage.open("wb") as out:
                    while chunk := source.read(262144):
                        if out.tell() + len(chunk) > limit:
                            raise ValueError(f"{name} exceeds pinned size")
                        out.write(chunk)
                verify(stage, name)
                # Link only if the destination is still absent. Never replace local operator files.
                dest.hardlink_to(stage)
            finally:
                stage.unlink(missing_ok=True)
        verify(dest, name)
        print(f"Verified {name}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--download", action="store_true", help="Fetch missing models from OpenCV Zoo")
    provision(DIRECTORY, parser.parse_args().download)
