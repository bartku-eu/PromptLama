#!/usr/bin/env python3
"""Allocate a unique project Build ID (YYMMDDNNN) and persist build-state.json.

Standard state fields:
  date, sequence, buildId, versionCode, phase, versionName, lastResult

Rules:
- buildId = YYMMDD + 3-digit daily sequence, reset each local day;
- versionCode is a separate monotonically increasing counter;
- allocation happens before compilation and is persisted immediately;
- never reuses an allocated ID; failed builds consume IDs (gaps are fine);
- legacy states with lastDate/lastSequence/lastBuildId are migrated during
  allocation without losing the existing numbering.
"""
from __future__ import annotations

import argparse
import datetime as dt
import json
import os
import sys
import time
from pathlib import Path

STATE_NAME = "build-state.json"
LOCK_NAME = "build-state.json.lock"
MAX_SEQ = 999
REQUIRED_FIELDS = ("date", "sequence", "buildId", "versionCode", "phase", "versionName", "lastResult")


class StateError(Exception):
    """Raised when build-state.json cannot be trusted."""


def acquire_lock(path: Path, timeout: float = 30.0) -> None:
    deadline = time.time() + timeout
    while True:
        try:
            fd = os.open(str(path), os.O_CREAT | os.O_EXCL | os.O_WRONLY)
            os.write(fd, str(os.getpid()).encode())
            os.close(fd)
            return
        except FileExistsError:
            if time.time() >= deadline:
                raise OSError(f"Nie udało się zdobyć blokady {path.name} (timeout).")
            time.sleep(0.05)


def release_lock(path: Path) -> None:
    try:
        path.unlink()
    except FileNotFoundError:
        pass


def read_json(path: Path) -> dict:
    try:
        data = json.loads(path.read_text(encoding="utf-8"))
    except (OSError, ValueError) as exc:
        raise StateError(f"Uszkodzony {path.name}: {exc}. Nie resetuj licznika bez wyjaśnienia.") from exc
    if not isinstance(data, dict):
        raise StateError(f"{path.name} musi zawierać obiekt JSON.")
    return data


def migrate_legacy(data: dict) -> dict:
    """Convert legacy lastDate/lastSequence/lastBuildId state to the standard shape."""
    if not any(key in data for key in ("lastDate", "lastSequence", "lastBuildId")):
        return data
    raw_date = str(data.get("lastDate") or "")
    if len(raw_date) == 6 and raw_date.isdigit():
        date = f"20{raw_date[0:2]}-{raw_date[2:4]}-{raw_date[4:6]}"
    else:
        date = str(data.get("date") or "")
    try:
        sequence = int(data.get("lastSequence", data.get("sequence", 0)) or 0)
        version_code = int(data.get("versionCode", 0) or 0)
    except (TypeError, ValueError) as exc:
        raise StateError("Nieprawidłowe wartości liczbowe w starym build-state.json.") from exc
    if date and len(date) == 10 and sequence:
        prefix = date[2:4] + date[5:7] + date[8:10]
        build_id = str(data.get("lastBuildId") or data.get("buildId") or f"{prefix}{sequence:03d}")
    else:
        build_id = str(data.get("lastBuildId") or data.get("buildId") or "")
    phase = str(data.get("phase") or "Beta")
    return {
        "date": date,
        "sequence": sequence,
        "buildId": build_id,
        "versionCode": version_code,
        "phase": phase,
        "versionName": str(data.get("versionName") or (f"{phase}-{build_id}" if build_id else "")),
        "lastResult": str(data.get("lastResult") or "allocated"),
    }


def validate_state(state: dict, today: str) -> None:
    if not state:
        return
    missing = [key for key in REQUIRED_FIELDS if key not in state]
    if missing:
        raise StateError(f"build-state.json nie zawiera wymaganych pól: {', '.join(missing)}.")
    date = state["date"]
    if not isinstance(date, str) or not date:
        raise StateError("Pole 'date' musi być datą ISO YYYY-MM-DD.")
    try:
        dt.date.fromisoformat(date)
    except ValueError as exc:
        raise StateError(f"Nieprawidłowa data w build-state.json: {date!r}") from exc
    if date > today:
        raise StateError(f"Data w build-state.json ({date}) jest z przyszłości (dzisiaj {today}).")
    sequence = state["sequence"]
    if not isinstance(sequence, int) or sequence < 0 or sequence > MAX_SEQ:
        raise StateError(f"Nieprawidłowa sekwencja w build-state.json: {sequence!r}")
    version_code = state["versionCode"]
    if not isinstance(version_code, int) or version_code < 0:
        raise StateError(f"Nieprawidłowy versionCode w build-state.json: {version_code!r}")
    build_id = state["buildId"]
    if not isinstance(build_id, str):
        raise StateError("Pole 'buildId' musi być tekstem.")
    expected_prefix = date[2:4] + date[5:7] + date[8:10]
    expected_id = f"{expected_prefix}{sequence:03d}"
    if sequence and build_id != expected_id:
        raise StateError(f"buildId {build_id!r} nie zgadza się z date/sequence ({expected_id!r}).")
    if sequence == 0 and build_id:
        raise StateError("Niespójny build-state.json: sequence=0, ale buildId jest ustawione.")


def next_values(state: dict, today: str) -> tuple[int, str, int]:
    date = state.get("date")
    sequence = 1 if date != today else int(state.get("sequence", 0)) + 1
    if sequence > MAX_SEQ:
        raise OverflowError("daily sequence exhausted")
    compact = today[2:4] + today[5:7] + today[8:10]
    build_id = f"{compact}{sequence:03d}"
    version_code = int(state.get("versionCode", 0)) + 1
    return sequence, build_id, version_code


def atomic_write(path: Path, data: dict) -> None:
    temp_path = path.with_suffix(".json.tmp")
    temp_path.write_text(json.dumps(data, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    os.replace(temp_path, path)


def main() -> int:
    parser = argparse.ArgumentParser(description="Allocate PromptLama Build ID (YYMMDDNNN).")
    parser.add_argument("--phase", default="Beta", help="Release phase label for metadata (default: Beta)")
    parser.add_argument("--init", action="store_true", help="Create build-state.json if missing (first setup only)")
    parser.add_argument("--root", default=None, help="Project root containing build-state.json (default: parent of tools/)")
    parser.add_argument("--json", action="store_true", help="Print the full persisted state instead of only the Build ID")
    parser.add_argument("--dry-run", action="store_true", help="Compute the next ID without writing the state file")
    args = parser.parse_args()

    root = Path(args.root).resolve() if args.root else Path(__file__).resolve().parent.parent
    state_path = root / STATE_NAME
    lock_path = root / LOCK_NAME
    today = dt.date.today().isoformat()

    try:
        acquire_lock(lock_path)
        try:
            if state_path.exists():
                state = migrate_legacy(read_json(state_path))
            else:
                if not args.init:
                    raise StateError("Brak build-state.json. Użyj --init tylko przy pierwszej konfiguracji projektu.")
                state = {}
            validate_state(state, today)
            sequence, build_id, version_code = next_values(state, today)
            phase = args.phase or state.get("phase") or "Beta"
            updated = {
                "date": today,
                "sequence": sequence,
                "buildId": build_id,
                "versionCode": version_code,
                "phase": phase,
                "versionName": f"{phase}-{build_id}",
                "lastResult": "allocated",
            }
            if not args.dry_run:
                atomic_write(state_path, updated)
            output = updated
        finally:
            release_lock(lock_path)
    except StateError as exc:
        print(f"allocate_build_id: {exc}", file=sys.stderr)
        return 2
    except OverflowError:
        print("allocate_build_id: dzienny limit 999 Build ID wyczerpany; skontaktuj się z właścicielem.", file=sys.stderr)
        return 3
    except OSError as exc:
        print(f"allocate_build_id: błąd wejścia/wyjścia: {exc}", file=sys.stderr)
        return 4

    if args.json:
        print(json.dumps(output, indent=2, ensure_ascii=False))
    else:
        print(output["buildId"])
    return 0


if __name__ == "__main__":
    sys.exit(main())
