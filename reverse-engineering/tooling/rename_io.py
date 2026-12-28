"""Shared serialization of map edits and atomic file replacement."""
import os
from pathlib import Path
import sys
import tempfile
import time

LOCK = Path(__file__).resolve().parent.parent / "work" / "renames.lock"

# Whole-file advisory locking, spelled differently on each platform: fcntl.flock on POSIX,
# msvcrt.locking on Windows, which has no flock. Windows is not a footnote here -- the ported Unity
# project in ../public/unity/ is worked on from one, so a naming session runs there too, and an
# unconditional `import fcntl` made this module (the *only* sanctioned writer) fail at import.
# The temptation then is to hand-edit the JSON, which is exactly the lost-write failure the lock
# exists to prevent.
if sys.platform == "win32":
    import msvcrt

    def _lock(handle, blocking: bool):
        # msvcrt locks a byte range rather than the file, so every holder must agree on the same
        # range: byte 0, even on an empty file. LK_NBLCK fails immediately;
        # LK_LOCK retries for ~10s and then raises, so blocking mode loops.
        if blocking:
            while True:
                try:
                    msvcrt.locking(handle.fileno(), msvcrt.LK_LOCK, 1)
                    return
                except OSError:
                    continue
        msvcrt.locking(handle.fileno(), msvcrt.LK_NBLCK, 1)

    def _unlock(handle):
        handle.seek(0)
        msvcrt.locking(handle.fileno(), msvcrt.LK_UNLCK, 1)
else:
    import fcntl

    def _lock(handle, blocking: bool):
        fcntl.flock(handle, fcntl.LOCK_EX if blocking else fcntl.LOCK_EX | fcntl.LOCK_NB)

    def _unlock(handle):
        fcntl.flock(handle, fcntl.LOCK_UN)


class MapLock:
    """Exclusive lock over every map. Waits for its turn instead of giving up."""

    def __init__(self, quiet=False):
        self.quiet = quiet
        self.handle = None

    def acquire(self):
        LOCK.parent.mkdir(parents=True, exist_ok=True)
        # Writing byte zero before acquisition fails when another Windows writer owns it.
        self.handle = open(LOCK, "a+b")
        self.handle.seek(0)
        try:
            _lock(self.handle, blocking=False)
        except OSError:
            if not self.quiet:
                print("waiting for the rename lock ...", file=sys.stderr)
            start = time.monotonic()
            _lock(self.handle, blocking=True)  # blocks until the holder is done
            if not self.quiet:
                print(f"acquired after {time.monotonic() - start:.1f}s", file=sys.stderr)
        return self

    def release(self):
        if self.handle is None:
            return
        _unlock(self.handle)
        self.handle.close()
        self.handle = None

    def __enter__(self):
        return self.acquire()

    def __exit__(self, *exc):
        self.release()
        return False


def replace_map(path: Path, text: str) -> None:
    """Atomically publish a complete map while the caller holds MapLock."""
    fd, tmp = tempfile.mkstemp(dir=str(path.parent), prefix=path.name, suffix=".tmp")
    try:
        with os.fdopen(fd, "w", encoding="utf-8") as fh:
            fh.write(text)
        os.replace(tmp, path)
    finally:
        Path(tmp).unlink(missing_ok=True)
