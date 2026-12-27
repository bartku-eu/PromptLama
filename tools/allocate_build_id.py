#!/usr/bin/env python3
"""Allocate a unique project Build ID (YYMMDDNNN) and persist it in build-state.json.

Implements the Build ID rules from Release.md:
- ID = YYMMDD + 3-digit sequence, reset each local day;
- allocation happens before compilation and is persisted immediately;
- exclusive lock prevents parallel builds from receiving the same ID;
- never reuses an allocated ID; failed builds consume IDs (gaps are fine).
"""
import argparse
import json
import os
import sys
import time
from datetime import datetime
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
STATE_PATH = ROOT / "build-state.json"
LOCK_PATH = ROOT / "build-state.json.lock"
MAX_SEQ = 999


def acquire_lock(timeout: float = 30.0) -> None:
    deadline = time.time() + timeout
    while True:
        try:
            fd = os.open(str(LOCK_PATH), os.O_CREAT | os.O_EXCL | os.O_WRONLY)
            os.write(fd, str(os.getpid()).encode())
            os.close(fd)
            return
        except FileExistsError:
            if time.time() >= deadline:
                raise SystemExit("Nie udało się zdobyć blokady build-state.json.lock (timeout).")
            time.sleep(0.05)


def release_lock() -> None:
    try:
        LOCK_PATH.unlink()
    except FileNotFoundError:
        pass


def allocate(phase: str, initialize: bool) -> str:
    acquire_lock()
    try:
        today = datetime.now().strftime("%y%m%d")
        if not STATE_PATH.exists():
            if not initialize:
                raise SystemExit("Brak build-state.json. Użyj --init tylko przy pierwszej konfiguracji projektu.")
            state = {"phase": phase, "lastDate": "", "lastSequence": 0, "lastBuildId": None}
        else:
            try:
                state = json.loads(STATE_PATH.read_text(encoding="utf-8"))
            except (OSError, json.JSONDecodeError) as exc:
                raise SystemExit(f"Uszkodzony build-state.json: {exc}. Nie resetuj licznika bez wyjaśnienia.")
            if not isinstance(state, dict) or "lastDate" not in state or "lastSequence" not in state:
                raise SystemExit("Nieprawidłowa struktura build-state.json. Zatrzymano alokację Build ID.")

        last_date = str(state.get("lastDate") or "")
        try:
            last_sequence = int(state.get("lastSequence") or 0)
        except (TypeError, ValueError):
            raise SystemExit("Nieprawidłowy lastSequence w build-state.json. Zatrzymano alokację Build ID.")

        sequence = last_sequence + 1 if last_date == today else 1
        if sequence > MAX_SEQ:
            raise SystemExit(f"Limit {MAX_SEQ} Build ID na dzień {today} wyczerpany. Skontaktuj się z właścicielem.")

        build_id = f"{today}{sequence:03d}"
        state.update(
            {
                "phase": phase,
                "lastDate": today,
                "lastSequence": sequence,
                "lastBuildId": build_id,
            }
        )
        temp_path = STATE_PATH.with_suffix(".json.tmp")
        temp_path.write_text(json.dumps(state, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
        os.replace(temp_path, STATE_PATH)
        return build_id
    finally:
        release_lock()


def main() -> int:
    parser = argparse.ArgumentParser(description="Allocate PromptLama Build ID (YYMMDDNNN).")
    parser.add_argument("--phase", default="Beta", help="Release phase label for metadata (default: Beta)")
    parser.add_argument("--init", action="store_true", help="Create build-state.json if missing (first setup only)")
    args = parser.parse_args()
    print(allocate(args.phase, args.init))
    return 0


if __name__ == "__main__":
    sys.exit(main())
