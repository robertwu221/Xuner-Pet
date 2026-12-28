"""Test the packaged application using a loopback fixture or an isolated real llama.cpp."""
import argparse
import http.server
import json
import os
from pathlib import Path
import secrets
import socket
import subprocess
import threading
import time
import urllib.request
import uuid

ROOT = Path(__file__).resolve().parents[1]
APP = "梵醺儿桌宠V7.exe"


class Fixture(http.server.BaseHTTPRequestHandler):
    def log_message(self, *args):
        pass

    def do_POST(self):
        data = json.loads(self.rfile.read(int(self.headers["Content-Length"])))
        self.server.seen.append((self.path, self.headers.get("Authorization"), data))
        body = json.dumps({"choices": [{"message": {"content": "你好，今晚一起看月亮吧。"}}]}).encode()
        step = len(self.server.seen)
        status = {5: 401, 6: 302}.get(step, 200)
        self.send_response(status)
        if status == 302:
            self.send_header("Location", "/redirected")
        if step in (5, 6, 7):
            body = b"server-private-text"
        if step == 8:
            body = b'{"choices":[{"message":{"content":""}}]}'
        self.send_header("Content-Type", "application/json")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)


def check(app, port, key, model, out, negative=False):
    env = os.environ.copy()
    env.pop("XUNER_TEST_GGUF", None)
    env["XUNER_TEST_FAILURES"] = "1" if negative else "0"
    env.update(XUNER_TEST_SERVICE_PORT=str(port), XUNER_TEST_SERVICE_KEY=key)
    if model:
        env["XUNER_TEST_GGUF"] = str(model)
    dest = out / ("checks-" + uuid.uuid4().hex)
    dest.mkdir(parents=True)
    result = subprocess.run([app, "--verify", dest], env=env, cwd=dest, timeout=900)
    if result.returncode:
        raise RuntimeError(f"Verification failed. Inspect {dest}")
    log = (dest / "check-ok.txt").read_text("utf-8-sig")
    if "兼容接口测试问候" not in log or (model and "自选 GGUF 实机试聊" not in log):
        raise AssertionError("Expected integration checks did not run")
    print(dest, flush=True)


def mock(app, out, model, key):
    with http.server.ThreadingHTTPServer(("127.0.0.1", 0), Fixture) as server:
        server.seen = []
        thread = threading.Thread(target=server.serve_forever, daemon=True)
        thread.start()
        try:
            check(app, server.server_port, key, model, out, negative=True)
        finally:
            server.shutdown()
            thread.join()
        if len(server.seen) != 8:
            raise AssertionError("Expected four successful requests and four explicit failures")
        for i, (path, auth, data) in enumerate(server.seen):
            if path != "/v1/chat/completions" or auth != (f"Bearer {key}" if key else None):
                raise AssertionError("URL or Authorization header")
            if data["model"] != "xuner-test" or data["stream"] or "chat_template_kwargs" in data:
                raise AssertionError("Unexpected API schema")
            if len(data["messages"]) != (1, 2, 4, 2, 1, 1, 1, 1)[i]:
                raise AssertionError("History accidentally carried over")
        print("Loopback fixture passed. Authorization:", bool(key), flush=True)


def real(app, out, model):
    binary = app.parent / "本地对话" / "runtime" / "llama-server.exe"
    with socket.socket() as sock:
        sock.bind(("127.0.0.1", 0))
        port = sock.getsockname()[1]
    key = secrets.token_hex(24)
    args = [binary, "--offline", "--no-webui", "--no-mmproj", "--no-warmup", "--jinja",
            "--reasoning", "off", "--host", "127.0.0.1", "--port", str(port), "--api-key", key,
            "--alias", "xuner-test", "-ngl", "0", "-t", "4", "-c", "4096", "-m", model]
    opener = urllib.request.build_opener(urllib.request.ProxyHandler({}))

    def ready():
        req = urllib.request.Request(f"http://127.0.0.1:{port}/health", headers={"Authorization": "Bearer " + key})
        try:
            with opener.open(req, timeout=2) as response:
                return response.status == 200
        except OSError:
            return False

    proc = subprocess.Popen(args, cwd=binary.parent, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL,
                            creationflags=subprocess.CREATE_NO_WINDOW)
    try:
        limit = time.monotonic() + 180
        while not ready():
            if time.monotonic() > limit or proc.poll() is not None:
                raise RuntimeError("Test server not ready")
            time.sleep(0.2)
        check(app, port, key, None, out)
        if not ready() or proc.poll() is not None:
            raise AssertionError("External service stopped with the pet")
        print("Existing llama.cpp served chat and survived pet exit", flush=True)
    finally:
        if proc.poll() is None:
            proc.terminate()
            proc.wait(timeout=10)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--app", type=Path, default=ROOT / APP)
    parser.add_argument("--out", type=Path, default=ROOT / "build")
    parser.add_argument("--gguf", type=Path)
    parser.add_argument("--real", action="store_true")
    args = parser.parse_args()
    pet = args.app.resolve(strict=True)
    weight = args.gguf.resolve(strict=True) if args.gguf else None
    if args.real:
        if not weight:
            parser.error("--real requires --gguf")
        real(pet, args.out.resolve(), weight)
    else:
        mock(pet, args.out.resolve(), weight, secrets.token_hex(24))
        mock(pet, args.out.resolve(), None, "")
