"""Linux integration shared by the native BarX / MacBreeze ports."""
import copy
import json
import math
import os
import socket
import subprocess
import time
from pathlib import Path

ROOT = Path(__file__).resolve().parent
LANGUAGES = {'de':'Deutsch','en':'English','fr':'Français','es':'Español','it':'Italiano','pt':'Português','nl':'Nederlands','pl':'Polski','ro':'Română','cs':'Čeština','sk':'Slovenčina','sl':'Slovenščina','hr':'Hrvatski','hu':'Magyar','bg':'Български','el':'Ελληνικά','sv':'Svenska','da':'Dansk','fi':'Suomi','et':'Eesti','lv':'Latviešu','lt':'Lietuvių','mt':'Malti','ga':'Gaeilge'}

def read(path, default=''):
    try:
        return Path(path).read_text().strip()
    except OSError:
        return default

def number(path, default=None):
    try:
        value = float(read(path))
        return value if math.isfinite(value) else default
    except (ValueError, TypeError):
        return default

def run(args, timeout=4):
    p = subprocess.run(args, capture_output=True, text=True, timeout=timeout)
    if p.returncode:
        raise RuntimeError(p.stderr.strip() or ' '.join(args) + ' fehlgeschlagen')
    return p.stdout.strip()

class Config:
    def __init__(self, app, defaults):
        self.dir = Path(os.environ.get('XDG_CONFIG_HOME', str(Path.home()/'.config')))/app
        self.path = self.dir/'settings.json'
        self.data = copy.deepcopy(defaults)
        self.error = ''
        self.guarded = False
        if self.path.exists():
            try:
                obj = json.loads(self.path.read_text())
                if not isinstance(obj, dict):
                    raise ValueError('JSON-Objekt erwartet')
                self.data.update(obj)
            except (OSError, ValueError) as e:
                self.guarded = True
                self.error = str(e)
    def save(self):
        if self.guarded:
            raise RuntimeError('Fehlerhafte Einstellungen bleiben erhalten: '+str(self.path))
        self.dir.mkdir(parents=True, exist_ok=True, mode=0o700)
        tmp = self.path.with_suffix('.tmp')
        tmp.write_text(json.dumps(self.data, ensure_ascii=False, indent=2))
        tmp.chmod(0o600)
        if self.path.exists():
            backup = self.path.with_suffix('.json.bak')
            backup.write_bytes(self.path.read_bytes())
            backup.chmod(0o600)
        tmp.replace(self.path)

class Hardware:
    """Discover by driver/label rather than unstable hwmon numbers."""
    def __init__(self, root='/sys/class/hwmon'):
        self.root = Path(root)
    def chips(self):
        return [(p, read(p/'name')) for p in sorted(self.root.glob('hwmon*'))]
    def fans(self):
        result = []
        for chip, name in self.chips():
            if name not in ('macsmc_hwmon', 'applesmc'):
                continue
            for f in sorted(chip.glob('fan*_input')):
                stem = f.name[:-6]
                idx = int(stem[3:])
                result.append(dict(index=idx, chip=name, path=str(chip), label=read(chip/(stem+'_label'), 'Lüfter '+str(idx)), actual=number(f), minimum=number(chip/(stem+'_min')), maximum=number(chip/(stem+'_max')), target=number(chip/(stem+'_target'))))
        return result
    def sensors(self):
        result = []
        for chip, name in self.chips():
            for prefix, scale, unit in [('temp',1000,'°C'),('power',1e6,'W'),('in',1000,'V'),('curr',1000,'A')]:
                for f in sorted(chip.glob(prefix+'*_input')):
                    value = number(f)
                    if value is None:
                        continue
                    stem = f.name[:-6]
                    label = read(chip/(stem+'_label'), stem)
                    result.append(dict(key=name+'/'+stem, label=label, chip=name, kind=prefix, value=value/scale, unit=unit))
        return result
    def hottest(self):
        valid = [s['value'] for s in self.sensors() if s['kind']=='temp' and 0 < s['value'] < 130]
        return max(valid) if valid else None

def curve_rpm(temp, points, minimum, maximum):
    if not math.isfinite(temp) or not 0 <= temp <= 130:
        raise ValueError('Ungültige Sensortemperatur')
    pts = sorted((float(t),float(r)) for t,r in points)
    if len(pts)<2 or any(not math.isfinite(t+r) for t,r in pts) or any(b[0]<=a[0] for a,b in zip(pts,pts[1:])):
        raise ValueError('Mindestens zwei Punkte mit verschiedenen Temperaturen erforderlich')
    rpm = pts[0][1] if temp <= pts[0][0] else pts[-1][1]
    for (t0,r0),(t1,r1) in zip(pts,pts[1:]):
        if t0 <= temp <= t1:
            rpm = r0+(r1-r0)*(temp-t0)/(t1-t0)
            break
    return round(max(minimum,min(maximum,rpm)))

def fan_request(payload, path='/run/macbreeze/control.sock'):
    with socket.socket(socket.AF_UNIX) as s:
        s.settimeout(1)
        s.connect(path)
        s.sendall(json.dumps(payload).encode()+b'\n')
        buf = b''
        while b'\n' not in buf:
            chunk = s.recv(65536)
            if not chunk:
                raise RuntimeError('Hardwaredienst hat die Verbindung geschlossen')
            buf += chunk
            if len(buf)>65536:
                raise RuntimeError('Ungültige Antwort')
        obj = json.loads(buf)
        if not obj.get('ok'):
            raise RuntimeError(obj.get('error','Hardwarefehler'))
        return obj

class SystemStats:
    def __init__(self):
        self.prev = None
        self.net = None
        self.proc = {}
    def update(self):
        now = time.monotonic()
        nums = list(map(int, read('/proc/stat').splitlines()[0].split()[1:]))
        total, idle = sum(nums[:8]), nums[3]+nums[4]
        cpu = 0
        if self.prev:
            delta = total-self.prev[0]
            cpu = 100*(1-(idle-self.prev[1])/delta) if delta else 0
        self.prev = (total,idle)
        mem = {p.split(':')[0]:int(p.split()[1]) for p in read('/proc/meminfo').splitlines() if ':' in p}
        memory = 100*(1-mem.get('MemAvailable',0)/max(1,mem.get('MemTotal',1)))
        rx=tx=0
        for line in read('/proc/net/dev').splitlines()[2:]:
            dev, values = line.split(':')
            if dev.strip()=='lo': continue
            v=values.split(); rx+=int(v[0]); tx+=int(v[8])
        down=up=0
        if self.net:
            dt=max(.01, now-self.net[0]); down=max(0,(rx-self.net[1])/dt); up=max(0,(tx-self.net[2])/dt)
        self.net=(now,rx,tx)
        battery=[]
        for p in Path('/sys/class/power_supply').glob('*'):
            if read(p/'type')=='Battery':
                battery.append(dict(name=p.name,capacity=number(p/'capacity'),status=read(p/'status'),energy=number(p/'energy_now'),full=number(p/'energy_full'),design=number(p/'energy_full_design'),cycles=number(p/'cycle_count')))
        disk=os.statvfs(str(Path.home()))
        return dict(cpu=max(0,min(100,cpu)),memory=memory,memory_total=mem.get('MemTotal',0)*1024,down=down,up=up,battery=battery,disk_free=disk.f_bavail*disk.f_frsize,disk_total=disk.f_blocks*disk.f_frsize,load=read('/proc/loadavg').split()[:3])
    def processes(self):
        now=time.monotonic(); result=[]; current={}
        for p in Path('/proc').glob('[0-9]*'):
            try:
                text=(p/'stat').read_text(); end=text.rindex(')'); v=text[end+2:].split()
                ticks=int(v[11])+int(v[12]); key=p.name; current[key]=(now,ticks)
                old=self.proc.get(key)
                cpu=100*(ticks-old[1])/os.sysconf('SC_CLK_TCK')/max(.01,now-old[0]) if old else 0
                result.append((cpu,int(key),text[text.index('(')+1:end],int(v[21])*os.sysconf('SC_PAGE_SIZE')))
            except (OSError,ValueError,IndexError): pass
        self.proc=current
        return sorted(result,reverse=True)[:12]

def autostart(app, enabled):
    dst = Path.home()/'.config/autostart'/f'{app}.desktop'
    if enabled:
        dst.parent.mkdir(parents=True,exist_ok=True)
        src=Path.home()/'.local/share/applications'/f'{app}.desktop'
        dst.write_text('\n'.join(line+' --tray' if line.startswith('Exec=') else line for line in src.read_text().splitlines())+'\n')
    else:
        dst.unlink(missing_ok=True)

def setup_hardware():
    script=ROOT/'setup-hardware.sh'
    subprocess.Popen(['gnome-terminal','--','bash','-c','sudo "$1"; rc=$?; echo; read -r -p "Eingabetaste zum Schließen …"; exit "$rc"','mac-tools',str(script)],start_new_session=True)
