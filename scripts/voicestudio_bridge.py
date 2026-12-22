#!/usr/bin/env python3
"""voicestudio_bridge — runs on a GitHub Actions runner (open egress) and drives
the VoiceStudio install on the InstaBox VPS through the InstaBox exec API.

It never prints secret values; the InstaBox key and the setup-script URL come
from repo secrets (auto-masked in the log by GitHub).

Env:
  INSTABOX_API_KEY  (secret) InstaBox dashboard API key
  SETUP_SCRIPT_URL  (secret) raw URL of the private gist with the setup script
  MACHINE_ID        optional, defaults to this deployment's machine

Stages:
  1. machine state
  2. upload the setup script to the VPS (VPS pulls it from the gist itself)
  3. VoxCPM2 inventory (report only — deletion is a separate, owner-approved run)
  4. launch the install detached (setsid) and poll /tmp/vs-setup.log
  5. final on-VPS health + external reachability check (no key: 401 == up+gated)
"""
import json
import os
import sys
import time
import urllib.error
import urllib.request
from urllib.parse import urljoin

MID = os.environ.get("MACHINE_ID", "m_agri7gbdpawbjahmi3o64dgbde")
KEY = os.environ["INSTABOX_API_KEY"]
SCRIPT_URL = os.environ["SETUP_SCRIPT_URL"]
BASE = f"https://api.instabox.sh/v1/machines/{MID}"
ENGINE_URL = "https://3900-agri7gbdpawbjahmi3o64dgbde.instabox.tech"

POLL_MAX = 90  # x 30 s = ~45 min cap on the install phase (weights download)


def api(path, data=None, method=None, timeout=35):
    body = json.dumps(data).encode() if data is not None else None
    req = urllib.request.Request(
        BASE + path,
        data=body,
        method=method or ("POST" if body is not None else "GET"),
        headers={"Content-Type": "application/json", "X-API-Key": KEY, "Accept": "application/json"},
    )
    with urllib.request.urlopen(req, timeout=timeout) as r:
        raw = r.read().decode(errors="replace")
        return json.loads(raw) if raw.strip() else {}


def vps(cmd, timeout=30):
    r = api("/exec", {"cmd": cmd, "timeoutSeconds": timeout})
    return r.get("exitCode", 0), r.get("stdout") or "", r.get("stderr") or ""


def step(msg):
    print(f"\n===== {msg} =====", flush=True)


def main():
    rc = 0

    step("machine state")
    try:
        st = api("")
        print(json.dumps(st, indent=2)[:4000])
    except Exception as e:
        print(f"state query failed: {type(e).__name__}: {e}")

    step("preflight: who is the exec user, /data writable, sudo?")
    c, o, e = vps(
        "id; echo ---; sudo -n true 2>/dev/null && echo SUDO=yes || echo SUDO=no;"
        " echo ---; mkdir -p /data/voicestudio-data 2>/dev/null && echo /data-WRITABLE || echo /data-READONLY;"
        " echo ---; df -h / /data 2>/dev/null | tail -2",
        timeout=25,
    )
    print(o or e)

    step("upload the setup script to the VPS (VPS pulls the private gist)")
    c, o, e = vps(
        f"curl -sL --max-time 90 '{SCRIPT_URL}' -o /tmp/vs.sh"
        " && bash -n /tmp/vs.sh && wc -c /tmp/vs.sh && head -c 100 /tmp/vs.sh",
        timeout=100,
    )
    out = (o + e).strip()
    print(out or "(no output)")
    if c != 0 or "vs.sh" not in out:
        print("UPLOAD FAILED - aborting (the VPS could not fetch the gist)")
        sys.exit(1)

    step("VoxCPM2 inventory — REPORT ONLY, this run deletes nothing")
    c, o, e = vps("bash /tmp/vs.sh --inventory 2>&1 | tail -45", timeout=90)
    print(o or e)

    step("disk headroom before install")
    c, o, e = vps("df -h / | tail -1 && free -h | head -2 | tail -1", timeout=20)
    print(o or e)

    step("launch the install detached on the VPS")
    c, o, e = vps(
        "rm -f /tmp/vs-setup.log;"
        " setsid nohup bash /tmp/vs.sh >/tmp/vs-setup.log 2>&1 </dev/null & echo LAUNCHED",
        timeout=20,
    )
    print((o + e).strip() or "(launched)")

    step(f"poll the install every 30 s (cap {POLL_MAX} polls)")
    status = "UNKNOWN"
    for i in range(POLL_MAX):
        time.sleep(30)
        c, o, e = vps(
            "if grep -q 'INSTALL-RESULT: OK' /tmp/vs-setup.log 2>/dev/null; then echo STATUS=DONE;"
            " elif grep -q 'INSTALL-RESULT: FAILED' /tmp/vs-setup.log 2>/dev/null; then echo STATUS=FAILED;"
            " elif pgrep -f 'bash /tmp/vs.sh' >/dev/null; then echo STATUS=RUNNING;"
            " else echo STATUS=EXITED; fi;"
            " echo ---;"
            " tail -n 8 /tmp/vs-setup.log 2>/dev/null",
            timeout=25,
        )
        txt = o + e
        first = txt.splitlines()[0] if txt.splitlines() else "STATUS=?"
        print(f"[poll {i + 1}] {first}")
        for line in txt.splitlines()[1:]:
            if line.strip() and line != "---":
                print("   " + line)
        status = first.replace("STATUS=", "")
        if status in ("DONE", "FAILED", "EXITED"):
            break

    step("final state on the VPS (engine log tail, port, loopback health)")
    c, o, e = vps(
        "tail -n 30 /tmp/vs-setup.log;"
        " echo ---ENGINELOG---; tail -n 12 /data/voicestudio-data/voicestudio.log 2>/dev/null;"
        " echo ---PORT---; ss -ltn | grep 3900 || echo not-listening-yet;"
        " echo ---HEALTH---; curl -s --max-time 10 http://127.0.0.1:3900/health; echo",
        timeout=40,
    )
    print(o or e)

    step("external reachability from this runner (no key sent)")
    # 401/403 = engine answers and auth-gates the port (correct end state).
    # 404 = nothing listening on the published path yet.
    try:
        with urllib.request.urlopen(urllib.request.Request(ENGINE_URL + "/health"), timeout=20) as r:
            print(f"HTTP {r.status}: {r.read()[:200]!r}")
    except urllib.error.HTTPError as h:
        print(f"HTTP {h.code} — 401/403 means the engine is up and gated (good); 404 means not up yet")
    except Exception as ex:
        print(f"network: {type(ex).__name__}: {ex}")

    if status != "DONE":
        print(f"\nINSTALL DID NOT COMPLETE (status={status}); see the log tails above.")
        rc = 1

    step("publish port 3900 on the machine (InstaBox ports API)")
    try:
        body = json.dumps({"port": 3900, "name": "Halloagen VoiceStudio engine", "access": "public"}).encode()
        req = urllib.request.Request(
            BASE + "/ports", data=body, method="POST",
            headers={"Content-Type": "application/json", "X-API-Key": KEY, "Accept": "application/json"},
        )
        with urllib.request.urlopen(req, timeout=30) as r:
            print(r.read().decode()[:500])
    except urllib.error.HTTPError as h:
        msg = h.read().decode(errors="replace")[:300]
        if h.code in (409, 422):
            print(f"HTTP {h.code} — likely already published: {msg}")
        else:
            print(f"publish failed: HTTP {h.code} {msg}")
    except Exception as ex:
        print(f"publish failed: {type(ex).__name__}: {ex}")

    step("post-publish external check (no key sent)")
    try:
        with urllib.request.urlopen(urllib.request.Request(ENGINE_URL + "/health"), timeout=20) as r:
            print(f"HTTP {r.status}: {r.read()[:200]!r}")
    except urllib.error.HTTPError as h:
        print(f"HTTP {h.code} — 401/403 = up and gated (correct end state)")
    except Exception as ex:
        print(f"network: {type(ex).__name__}: {ex}")

    if rc == 0:
        step("END-TO-END through the live site (Vercel -> engine -> WAV)")
        payload = json.dumps(
            {"text": "The Halloagen voice engine is live.", "language": "en",
             "params": {"guidanceScale": 2.0, "numStep": 10}}
        ).encode()
        # Vercel answers a trailing-slash 308 for POST /api/tts — follow it,
        # re-issuing the POST on the redirected location.
        url = "https://halloagen.vercel.app/api/tts"
        for _hop in range(3):
            req = urllib.request.Request(
                url, data=payload, method="POST",
                headers={"Content-Type": "application/json", "Accept": "audio/wav"},
            )
            try:
                with urllib.request.urlopen(req, timeout=280) as r:
                    data = r.read()
                    print(f"site {url}: HTTP {r.status}, content-type {r.headers.get('Content-Type')}, {len(data)} bytes")
                    print(f"WAV magic: {data[:4]!r}  (b'RIFF' expected)")
                    if data[:4] != b"RIFF":
                        rc = 1
                    break
            except urllib.error.HTTPError as h:
                if h.code in (301, 302, 307, 308) and h.headers.get("Location"):
                    url = urljoin(url, h.headers.get("Location"))
                    print(f"redirect -> {url}")
                    continue
                print(f"site /api/tts failed: HTTP {h.code}: {h.read()[:300]!r}")
                rc = 1
                break
            except Exception as ex:
                print(f"site test network error: {type(ex).__name__}: {ex}")
                rc = 1
                break
    print(f"\nBRIDGE RESULT: {'OK' if rc == 0 else 'INCOMPLETE'}")
    sys.exit(rc)


if __name__ == "__main__":
    main()
