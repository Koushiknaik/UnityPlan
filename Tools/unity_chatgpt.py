"""Connect the currently open UnityPlan editor through a private OpenAI tunnel."""
import getpass
import hashlib
import io
import json
import os
from pathlib import Path
import platform
import re
import subprocess
import sys
import tempfile
from urllib.request import build_opener, ProxyHandler, urlopen, HTTPRedirectHandler
import zipfile

ROOT = Path(__file__).resolve().parents[1]
UNITY = "http://127.0.0.1:8080"
# Official OpenAI Windows release archives. Check before extracting or executing.
VERSION = "v0.0.23"
DIGEST = {
    "amd64": "9a6916c05318ec1eca4caeb2b1706e6f888560476633784aa93b887519bc5e36",
    "arm64": "29e8c117560d0ec4b81c0ae4ce99d9469a4070a6c842ce18af8f46a0c7270ba1",
}


class LocalOnly(HTTPRedirectHandler):
    def redirect_request(self, *args):
        raise RuntimeError("Unexpected redirect from the local Unity server.")


def local(path):
    with build_opener(ProxyHandler({}), LocalOnly()).open(UNITY + path, timeout=4) as reply:
        return json.load(reply)


def check():
    try:
        health = local("/health")
        sessions = local("/api/instances").get("instances", [])
    except (OSError, ValueError) as error:
        raise RuntimeError("In Unity open Window > MCP for Unity, choose HTTP Local on port 8080, start the server and connect the session.") from error
    if health.get("status") != "healthy" or len(sessions) != 1:
        raise RuntimeError("Connect only this Unity project. Found %d connected sessions." % len(sessions))
    # Same project identity calculation as CoplayDev ProjectIdentityUtility.
    path = (ROOT / "Assets").as_posix()
    expected = hashlib.sha1(path.encode("utf8")).hexdigest()[:16]
    if sessions[0].get("hash") != expected:
        raise RuntimeError("The connected Unity session belongs to a different checkout. Open the project containing this launcher.")
    print("Local editor connected:", sessions[0]["project"], sessions[0]["unity_version"])


def client(directory):
    arch = platform.machine().lower()
    if arch not in DIGEST or os.name != "nt":
        raise RuntimeError("Use the Windows launcher on the Unity PC.")
    url = ("https://github.com/openai/tunnel-client/releases/download/" + VERSION +
           "/tunnel-client-" + VERSION + "-windows-" + arch + ".zip")
    print("Downloading the official OpenAI tunnel client for this session.")
    with urlopen(url, timeout=60) as response:
        data = response.read()
    if hashlib.sha256(data).hexdigest() != DIGEST[arch]:
        raise RuntimeError("Tunnel client checksum mismatch. Stopped.")
    with zipfile.ZipFile(io.BytesIO(data)) as archive:
        candidates = [x for x in archive.namelist()
                      if Path(x).name.startswith("tunnel-client") and x.endswith(".exe")]
        if len(candidates) != 1:
            raise RuntimeError("Unexpected tunnel archive contents.")
        exe = directory / "tunnel-client.exe"
        exe.write_bytes(archive.read(candidates[0]))
    return exe


def main():
    check()
    if "--check" in sys.argv:
        return
    print("Only continue with a private tunnel you control. Its authorized users can operate this editor.")
    tunnel = input("OpenAI tunnel ID (Enter to cancel): ").strip()
    if not tunnel:
        return
    if not re.fullmatch(r"tunnel_(?:[a-z0-9]{4}_)?[a-z0-9]{32}", tunnel):
        raise ValueError("Expected an OpenAI tunnel ID.")
    with tempfile.TemporaryDirectory() as folder:
        directory = Path(folder)
        exe = client(directory)
        check()
        if not sys.stdin.isatty():
            raise RuntimeError("Run in a local terminal.")
        key = getpass.getpass("Runtime API key (hidden, Enter to cancel): ").strip()
        if not key:
            return
        env = {k: v for k, v in os.environ.items()
               if k.upper() in {"SYSTEMROOT", "WINDIR", "USERPROFILE", "LOCALAPPDATA",
                                "APPDATA", "TEMP", "TMP", "PATH"}}
        env["CONTROL_PLANE_API_KEY"] = key
        print("Keep this window open. Use Ctrl+C to disconnect.")
        print("In ChatGPT Plugins choose Add custom MCP server > Tunnel.")
        subprocess.run([str(exe), "run", "--control-plane.tunnel-id", tunnel,
                        "--mcp.server-url", UNITY + "/mcp",
                        "--health.listen-addr", "127.0.0.1:0"],
                       env=env, cwd=directory, check=True)


if __name__ == "__main__":
    try:
        main()
    except KeyboardInterrupt:
        print("Disconnected.")
    except Exception as exc:
        print("Stopped:", exc)
        sys.exit(1)
