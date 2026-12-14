#!/usr/bin/python3
"""Verify the bundled Ubuntu engine and build the machine-specific DRM helper."""
import hashlib
import subprocess
import tempfile
from pathlib import Path

linux = Path(__file__).resolve().parent / 'BarX/Linux'
engine = linux / 'BarX.dll'
expected = 'bbd2b6cb226cd29fbf4116e85d29fad834a873e6e6a17fcda0eb54a8c4875f37'
if hashlib.sha256(engine.read_bytes()).hexdigest() != expected:
    raise SystemExit('BarX.dll does not match the Ubuntu 0.2.2 package.')

with tempfile.TemporaryDirectory(dir=linux) as folder:
    library = Path(folder) / 'libbarx.so'
    subprocess.run(['gcc', '-std=gnu11', '-shared', '-fPIC', '-O2', '-Wall', '-Wextra',
                    '-Werror', '-o', str(library), str(linux / 'native.c')], check=True)
    library.replace(linux / 'libbarx.so')
print('BarX Ubuntu build complete.')
