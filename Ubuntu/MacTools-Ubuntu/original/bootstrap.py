"""Install the Ubuntu Mono packages privately when Mono is absent."""
import fcntl
import os
import shutil
import subprocess
import tempfile
from pathlib import Path

BASE = Path.home()/'.local/share/mactools-native'
MONO = BASE/'mono'
PACKAGES = ['mono-runtime','mono-mcs','libmono-system-windows-forms4.0-cil','libmono-system-web-extensions4.0-cil','libmono-microsoft-csharp4.0-cil','libgdiplus']


def prepare():
    if shutil.which('mono') and shutil.which('mcs') and Path('/usr/lib/mono/4.5/System.Web.Extensions.dll').exists():
        return
    if (MONO/'.ready').exists():
        return
    BASE.mkdir(parents=True, exist_ok=True)
    with (BASE/'.bootstrap.lock').open('w') as lock:
        fcntl.flock(lock,fcntl.LOCK_EX)
        if not (MONO/'.ready').exists():
            extract_packages()


def extract_packages():
    with tempfile.TemporaryDirectory(dir=BASE) as folder:
        folder = Path(folder)
        # Overlay the distro-provided Mono DLLs if the system has a partial installation.
        output = subprocess.check_output(['apt-get','-s','--no-install-recommends','install',*PACKAGES],text=True)
        packages = set(PACKAGES)|{'mono-runtime-sgen','mono-runtime-common','libmono-corlib4.5-dll'}
        packages.update(line.split()[1] for line in output.splitlines() if line.startswith('Inst '))
        subprocess.run(['apt','download',*sorted(packages)],cwd=folder,check=True)
        tree=folder/'mono'
        for deb in folder.glob('*.deb'):
            subprocess.run(['dpkg-deb','-x',str(deb),str(tree)],check=True)
        refs=tree/'usr/lib/mono/4.5'
        for system in Path('/usr/lib/mono/4.5').glob('*.dll'):
            private=refs/system.name
            if system.exists() and not private.exists():
                private.unlink(missing_ok=True)
                private.symlink_to(system.resolve())
        (tree/'.ready').touch()
        tree.rename(MONO)


def runtime():
    if not (MONO/'.ready').exists() and not shutil.which('mono'):
        prepare()
    if (MONO/'.ready').exists():
        lib=MONO/'usr/lib'
        env={**os.environ,'MONO_PATH':str(lib/'mono/4.5'),'MONO_CFG_DIR':str(MONO/'etc'),
             'LD_LIBRARY_PATH':os.pathsep.join([str(lib),str(lib/'x86_64-linux-gnu'),os.environ.get('LD_LIBRARY_PATH','')])}
        return str(MONO/'usr/bin/mono-sgen'),lib/'mono/4.5',env
    return 'mono',Path('/usr/lib/mono/4.5'),os.environ.copy()

if __name__=='__main__':
    prepare()
