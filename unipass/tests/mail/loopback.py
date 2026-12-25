"""Local-only STARTTLS relay for the UniPass integration test. Nothing is forwarded."""
import base64
import email
from email import policy
from pathlib import Path
import os
import secrets
import socket
import ssl
import subprocess
import tempfile
import threading

root = Path(__file__).resolve().parents[2]
received = []
failures = []
password = secrets.token_hex(24)


def handle(sock, tls):
    sock.settimeout(30)
    stream = sock.makefile("rb")
    encrypted = authenticated = False
    sock.sendall(b"220 localhost ESMTP\r\n")
    while True:
        line = stream.readline(8192)
        if not line:
            return
        command = line.split()[0].upper()
        if command == b"EHLO":
            response = b"250-localhost\r\n250 AUTH LOGIN\r\n" if encrypted else b"250-localhost\r\n250 STARTTLS\r\n"
        elif command == b"STARTTLS" and not encrypted:
            sock.sendall(b"220 Ready\r\n")
            stream.close()
            sock = tls.wrap_socket(sock, server_side=True)
            stream = sock.makefile("rb")
            encrypted = True
            continue
        elif command == b"AUTH" and encrypted:
            if len(line.split()) < 3:
                sock.sendall(b"334 VXNlcm5hbWU6\r\n")
                identity = stream.readline()
            else:
                identity = line.split()[2]
            assert base64.b64decode(identity) == b"test-user"
            sock.sendall(b"334 UGFzc3dvcmQ6\r\n")
            assert base64.b64decode(stream.readline()).decode() == password
            authenticated = True
            response = b"235 Authenticated\r\n"
        elif command in (b"MAIL", b"RCPT") and authenticated:
            assert b"@example.invalid>" in line
            response = b"250 OK\r\n"
        elif command == b"DATA" and authenticated:
            sock.sendall(b"354 Send message\r\n")
            data = bytearray()
            while True:
                part = stream.readline(8192)
                assert part and len(data) < 16384
                if part == b".\r\n":
                    break
                data.extend(part)
            message = email.message_from_bytes(bytes(data), policy=policy.default)
            assert message["X-UniPass-Delivery"]
            assert message["To"] == "test@example.invalid"
            assert "single-use code" in message.get_content()
            received.append(message["Subject"])
            response = b"250 Accepted\r\n"
        elif command == b"QUIT":
            sock.sendall(b"221 Bye\r\n")
            return
        else:
            raise RuntimeError("Unexpected SMTP command")
        sock.sendall(response)


def serve(listener, tls):
    try:
        while len(received) < 2:
            sock, _ = listener.accept()
            with sock:
                handle(sock, tls)
    except Exception as exc:
        failures.append(type(exc).__name__)


with tempfile.TemporaryDirectory() as directory, socket.socket() as listener:
    cert = Path(directory) / "local.crt"
    key = Path(directory) / "local.key"
    subprocess.run(["openssl", "req", "-x509", "-newkey", "rsa:2048", "-nodes", "-days", "1",
                    "-subj", "/CN=localhost", "-addext", "subjectAltName=DNS:localhost",
                    "-keyout", str(key), "-out", str(cert)], check=True, stderr=subprocess.DEVNULL)
    tls = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER)
    tls.load_cert_chain(cert, key)
    listener.bind(("127.0.0.1", 0))
    listener.listen()
    threading.Thread(target=serve, args=(listener, tls), daemon=True).start()
    env = {**os.environ, "SSL_CERT_FILE": str(cert), "UNIPASS_TEST_SMTP_PORT": str(listener.getsockname()[1]),
           "UNIPASS_TEST_SMTP_PASSWORD": password}
    check = subprocess.run(["dotnet", "test", "tests/UniPass.Tests/UniPass.Tests.csproj",
                            "--no-restore", "--filter", "FullyQualifiedName~MailTests"],
                           cwd=root, env=env, timeout=120)
    if failures or check.returncode or sorted(received) != ["UniPass password recovery", "Your UniPass invitation"]:
        raise RuntimeError(f"Local mail test failed ({len(received)} accepted, {failures})")
    print("Two synthetic messages accepted by the isolated TLS relay. No external mail sent.")
