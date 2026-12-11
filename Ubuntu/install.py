#!/usr/bin/python3
"""Register the Ubuntu app and its panel integration for the current user."""
import shutil
import subprocess
from pathlib import Path
from gi.repository import Gio
root=Path(__file__).resolve().parent
app='BarX'
label='barx-linux'
linux=root/app/'Linux'
applications=Path.home()/'.local/share/applications'
applications.mkdir(parents=True,exist_ok=True)
icons=Path.home()/'.local/share/icons'
icons.mkdir(parents=True,exist_ok=True)
shutil.copy2(linux/(app.lower()+'.png'),icons/(label+'.png'))
entry=applications/(label+'.desktop')
entry.write_text(f'[Desktop Entry]\nType=Application\nName={app} · Ubuntu\nExec=/usr/bin/python3 "{linux/(app.lower()+".py")}"\nIcon={icons/(label+".png")}\nTerminal=false\nCategories=Utility;\nNoDisplay=false\nStartupNotify=false\n')
entry.chmod(0o755)
extension=Path.home()/'.local/share/gnome-shell/extensions/barx@garagelab.local'
shutil.copytree(linux/'gnome-extension',extension,dirs_exist_ok=True)
try:
    settings=Gio.Settings.new('org.gnome.shell')
    enabled=list(settings.get_strv('enabled-extensions'))
    if extension.name not in enabled: settings.set_strv('enabled-extensions',enabled+[extension.name])
    disabled=list(settings.get_strv('disabled-extensions'))
    if extension.name in disabled: settings.set_strv('disabled-extensions',[name for name in disabled if name!=extension.name])
    Gio.Settings.sync()
except RuntimeError:
    pass
mixxx=Path.home()/'.mixxx/controllers'
mixxx.mkdir(parents=True,exist_ok=True)
for path in (linux/'mixxx').glob('*'): shutil.copy2(path,mixxx/path.name)
subprocess.run(['update-desktop-database',str(applications)],check=True)
print(app+' is available in Applications.')
