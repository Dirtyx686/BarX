#!/usr/bin/python3
"""Build the native DRM helper and original C# engine for Ubuntu."""
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path
root=Path(__file__).resolve().parent
shared=root/'MacTools-Ubuntu'
sys.path.insert(0,str(shared/'original'))
from bootstrap import BASE
from build_original import build
linux=root/'BarX/Linux'
with tempfile.TemporaryDirectory(dir=linux) as folder:
    library=Path(folder)/'libbarx.so'
    subprocess.run(['gcc','-std=gnu11','-shared','-fPIC','-O2','-Wall','-Wextra','-Werror','-o',str(library),str(linux/'native.c')],check=True)
    library.replace(linux/'libbarx.so')
build()
with tempfile.TemporaryDirectory(dir=linux) as folder:
    binary=Path(folder)/'BarX.dll'
    shutil.copy2(BASE/'apps/BarX/BarX.dll',binary)
    binary.replace(linux/'BarX.dll')
print('BarX Ubuntu build complete.')
