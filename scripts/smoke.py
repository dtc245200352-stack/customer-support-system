#!/usr/bin/env python3
"""Exercise day-one processes over real HTTP; no database/queue claims."""
import json
import pathlib
import socket
import subprocess
import tempfile
import time
import urllib.error
import urllib.request
from settings import api_environment

ROOT = pathlib.Path(__file__).resolve().parents[1]


def free_port():
    with socket.socket() as sock:
        sock.bind(("127.0.0.1", 0))
        return sock.getsockname()[1]


def request(url, data=None):
    req = urllib.request.Request(url, data=data)
    with urllib.request.urlopen(req, timeout=3) as response:
        return response.status, response.read()


processes = []
try:
    urls = {}
    for name in ("Support.Api", "Support.AssignmentWorker", "Support.Notifications"):
        url = f"http://127.0.0.1:{free_port()}"
        project_dir = ROOT / "src" / name
        dll = project_dir / "bin" / "Debug" / "net10.0" / f"{name}.dll"
        if not dll.exists():
            raise RuntimeError("Run dotnet build CustomerSupport.slnx first")
        log = tempfile.TemporaryFile(mode="w+")
        process = subprocess.Popen(
            ["dotnet", str(dll), "--urls", url], cwd=project_dir,
            stdout=log, stderr=subprocess.STDOUT, env=api_environment(),
        )
        processes.append((process, log))
        deadline = time.monotonic() + 30
        while True:
            try:
                _, body = request(url + "/health")
                health = json.loads(body)
                expected_stage = "day5" if name == "Support.Api" else "foundation"
                if health["service"] != name or health["stage"] != expected_stage:
                    raise RuntimeError(f"Unexpected health response: {health}")
                break
            except (urllib.error.URLError, TimeoutError):
                if process.poll() is not None or time.monotonic() >= deadline:
                    log.seek(0)
                    raise RuntimeError(f"{name} failed to start:\n{log.read()}")
                time.sleep(0.2)
        urls[name] = url
        print(f"PASS {name}: HTTP liveness")

    _, html = request(urls["Support.Api"] + "/")
    assert 'lang="vi"' in html.decode() and b"/app.js" in html
    for asset in ("/app.js", "/styles.css"):
        assert request(urls["Support.Api"] + asset)[0] == 200
    _, body = request(urls["Support.Api"] + "/api/project")
    assert json.loads(body)["ticketWorkflowImplemented"] is False
    print("PASS API: page, assets, project metadata; workflow explicitly unfinished")

    _, body = request(urls["Support.Notifications"] + "/hubs/tickets/negotiate?negotiateVersion=1", b"")
    negotiation = json.loads(body)
    assert negotiation["connectionToken"]
    assert any(t["transport"] == "WebSockets" for t in negotiation["availableTransports"])
    print("PASS SignalR: negotiation offers WebSockets (business delivery not tested)")
finally:
    for process, log in processes:
        if process.poll() is None:
            process.terminate()
            try:
                process.wait(timeout=5)
            except subprocess.TimeoutExpired:
                process.kill()
                process.wait()
        log.close()
