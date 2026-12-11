"""GNOME panel and physical-device host for the native C# module engine."""
import argparse
import array
import base64
import datetime
import tempfile
import json
import os
import signal
import subprocess
import sys
import threading
import time
from pathlib import Path

import cairo
import gi
gi.require_version('Gtk','3.0')
gi.require_version('AyatanaAppIndicator3','0.1')
from gi.repository import AyatanaAppIndicator3 as AI, Gio, GLib, Gtk, Gdk

HERE=Path(__file__).resolve().parent
SHARED=HERE.parents[1]/'MacTools-Ubuntu'
sys.path[:0]=[str(SHARED),str(SHARED/'original')]
from common import SystemStats, autostart, setup_hardware
from bootstrap import BASE, runtime
from hardware import Native
from services import Desktop, Midi, Portal
from impress import Impress
from preferences import Preferences

WIDTH, HEIGHT=2170,60
KEYS={0x08:14,0x09:15,0x0d:28,0x10:42,0x11:29,0x12:56,0x1b:1,0x20:57,0x21:104,0x22:109,
      0x23:107,0x24:102,0x25:105,0x26:103,0x27:106,0x28:108,0x2d:110,0x2e:111,0x5b:125,
      0xad:113,0xae:114,0xaf:115,0xb0:163,0xb1:165,0xb2:166,0xb3:164,0xbc:51,0xbe:52,0xbd:12,0xbb:13}
for names, codes in [('QWERTYUIOP',range(16,26)),('ASDFGHJKL',range(30,39)),('ZXCVBNM',range(44,51)),('1234567890',range(2,12))]:
    KEYS.update(zip(map(ord,names),codes))
KEYS.update(zip(range(0x70,0x7c),[*range(59,69),87,88]))
VIRTUAL={code:vk for vk,code in KEYS.items()}


def config_dir():
    dest=Path(os.environ.get('XDG_CONFIG_HOME',Path.home()/'.config'))/'barx-native'
    dest.mkdir(parents=True,exist_ok=True,mode=0o700)
    target=dest/'settings.json'
    if not target.exists():
        previous=dest.parent/'barx-linux/settings.json'
        old=json.loads(previous.read_text()) if previous.is_file() else {}
        # The GTK configuration has a different schema. Import only matching original fields.
        same=['Language','Profile','LastMode','FavoriteModes','HideEscape','ControlStripOff','ControlStripButtons','InvertTouchX',
              'SharpOff','PetName','PetXp','MidiChannel','MidiVelocity','InstrumentsMuted','WordsToday','WordsDate',
              'PomodoroMinutes','BreakMinutes','TalkMinutes','AutoPresentation','AutoMeeting','Snippets','Citations','Projects',
              'WordGoal','PomodorosDone','Symbols','Markers','Deadlines','DayEvents','TrackedSeconds','City','AiModel',
              'DistractionSites','Crypto','Stocks','PollOptions','PinnedClips','GameBest','GamesOnlyInBreak']
        data={k:old[k] for k in same if k in old}
        data.setdefault('Language','de')
        data.setdefault('Profile','alles')
        data.setdefault('LastMode','system')
        data['Brightness']=min(2,round(old.get('Brightness',128)/127.5))
        data['ShowPreview']=False
        # Apply defaults for missing value-type properties before serializing a partial migration.
        data['AutoDjOff']=not old.get('AutoDj',True)
        tmp=dest/'settings.import'
        tmp.write_text(json.dumps(data,ensure_ascii=False))
        tmp.chmod(0o600)
        tmp.replace(target)
    return dest


class Host(Gtk.Application):
    def __init__(self,args):
        os.umask(0o077)
        super().__init__(application_id='org.garagelab.BarXNative',flags=Gio.ApplicationFlags.NON_UNIQUE if args.check else Gio.ApplicationFlags.FLAGS_NONE)
        self.args=args
        self.proc=None
        self.frame=None
        self.last_surface=None
        self.hardware_status=None
        self.lock=threading.Lock()
        self.pending=False
        self.frames=0
        self.held=set()
        self.calendar={}
        self.current=None
        self.meter=None
        self.micpeak=0.0
        self.mics=[]
        self.ports=[]
        self.restart=False
        self.preferences=None
        self.menu_entries=[]
        self.start_time=time.monotonic()
        self.connect('activate',self.activate)
        self.connect('shutdown',self.cleanup)

    def send(self,op,**args):
        if self.proc and self.proc.poll() is None:
            try:
                self.proc.stdin.write(json.dumps(dict(op=op,**args),ensure_ascii=False).encode()+b'\n')
                self.proc.stdin.flush()
            except (BrokenPipeError,OSError): pass

    def activate(self,*_):
        if self.proc:
            self.send('preview')
            return
        self.hold()
        self.native=Native()
        self.desktop=Desktop()
        self.portal=Portal()
        self.impress=Impress()
        self.slides=dict(active=False,slide=0,total=0,name='',notes='')
        self.midi=None if self.args.check else Midi(lambda s,n,v:self.send('midi',status=s,note=n,velocity=v))
        self.sys=SystemStats()
        self.indicator=None
        if not self.args.check:
            self.indicator=AI.Indicator.new('barx-linux',str(HERE/'barx.png'),AI.IndicatorCategory.APPLICATION_STATUS)
            self.indicator.set_title('BarX')
            self.menu([])
            self.indicator.set_status(AI.IndicatorStatus.ACTIVE)
            self.desktop.clipboard.connect('owner-change',lambda *_:self.send('clipboard'))
        mono,refs,env=runtime()
        binary=HERE/'BarX.dll'
        if not binary.exists():binary=BASE/'apps/BarX/BarX.dll'
        if not binary.exists():
            from build_original import build
            build()
            mono,refs,env=runtime()
        self.config=Path(self.args.config) if self.args.config else config_dir()
        self.proc=subprocess.Popen([mono,str(binary)],stdin=subprocess.PIPE,stdout=subprocess.PIPE,env={
            **env,'BARX_SETTINGS':str(self.config),'BARX_FONTS':str(HERE/'fonts'),
            'BARX_AUTOSTART':'1' if (Path.home()/'.config/autostart/barx-linux.desktop').exists() else '0'})
        threading.Thread(target=self.reader,daemon=True).start()
        if not self.args.check:
            self.reconnect_hardware()
            GLib.timeout_add_seconds(2,self.reconnect_hardware)
        self.calendar_name='org.gnome.Shell.CalendarServer'
        self.calendar_path='/org/gnome/Shell/CalendarServer'
        self.desktop.bus.signal_subscribe(self.calendar_name,self.calendar_name,None,self.calendar_path,None,Gio.DBusSignalFlags.NONE,self.calendar_changed)
        GLib.timeout_add_seconds(1,self.state)
        GLib.timeout_add(95,self.screen_state)
        if self.args.check: GLib.timeout_add_seconds(10,self.quit)
        elif not self.args.tray: self.send('preview')

    def reader(self):
        stream=self.proc.stdout
        try:
            while True:
                tag=stream.read(1)
                if not tag: break
                if tag==b'F':
                    pixels=stream.read(WIDTH*HEIGHT*4)
                    if len(pixels)!=WIDTH*HEIGHT*4: break
                    with self.lock:
                        self.frame=bytearray(pixels)
                        if not self.pending:
                            self.pending=True
                            GLib.idle_add(self.present)
                elif tag==b'A':
                    action=json.loads(stream.readline())
                    GLib.idle_add(self.dispatch,action['op'],action['args'])
                else:
                    # Mono can write a native library diagnostic to stdout.
                    print((tag+stream.readline()).decode(errors='replace').strip(),file=sys.stderr)
        except (OSError,ValueError) as err: print(err,file=sys.stderr)
        finally: GLib.idle_add(self.quit)

    def present(self):
        with self.lock:
            data=self.frame
            self.pending=False
        surface=cairo.ImageSurface.create_for_data(data,cairo.FORMAT_ARGB32,WIDTH,HEIGHT,WIDTH*4)
        self.frames+=1
        if self.args.check:
            if self.frames==3:
                surface.write_to_png(self.args.check)
                self.send('quit')
        else:
            self.last_surface=surface
            self.native.present(surface)
        return False

    def reconnect_hardware(self):
        native=self.native
        if native.display and native.touch is not None and native.physical_keyboard is not None and native.keyboard>=0:
            return True
        was_connected=bool(native.display)
        native.connect(lambda i,x,y,p:self.send('touch',id=i,x=x,y=y,phase=p))
        native.connect_keyboard(self.key)
        if native.display and not was_connected and self.last_surface is not None:
            native.present(self.last_surface)
        if native.status!=self.hardware_status:
            self.hardware_status=native.status
            self.send('status',text=native.status)
            print(native.status,flush=True)
        return True

    def key(self,code,value):
        if value==2:return
        if value:self.held.add(code)
        else:self.held.discard(code)
        if code==464:self.send('fn',down=bool(value))
        elif value:self.send('key',vk=VIRTUAL.get(code,0),scan=code,ctrl=bool(self.held & {29,97}),alt=bool(self.held & {56,100}))

    def activate_menu_item(self,item_id):
        self.send('menu',id=item_id)

    def create_menu(self,nodes):
        menu=Gtk.Menu()
        for node in nodes:
            if node['separator']:
                menu.append(Gtk.SeparatorMenuItem())
                continue
            if node.get('role')=='toggle':
                it=Gtk.CheckMenuItem(label=node['text'])
                it.set_active(node['check'])
            else:
                it=Gtk.MenuItem(label=node['text'])
            it.set_sensitive(node['enabled'])
            if node['children']:
                it.set_submenu(self.create_menu(node['children']))
            else:
                it.connect('activate',lambda _,i=node['id']:self.activate_menu_item(i))
            menu.append(it)
        menu.show_all()
        return menu

    def open_preferences(self,*_):
        if self.preferences is None:
            self.preferences=Preferences(self,self.activate_menu_item,self.create_menu)
        self.preferences.update(self.menu_entries)
        self.preferences.show_all()
        self.preferences.present()

    def menu(self,entries):
        self.menu_entries=entries
        if self.preferences is not None and self.preferences.get_visible():
            self.preferences.update(entries)
        if self.indicator:
            menu=self.create_menu(entries)
            settings=Gtk.MenuItem(label='Einstellungen …')
            settings.connect('activate',self.open_preferences)
            menu.prepend(Gtk.SeparatorMenuItem())
            menu.prepend(settings)
            if entries:
                it=Gtk.MenuItem(label='Präsentation öffnen …')
                it.connect('activate',self.open_slides); menu.append(it)
            menu.show_all()
            self.indicator.set_menu(menu)
            self.root_menu=menu

    def open_slides(self,*_):
        dialog=Gtk.FileChooserDialog(title='Präsentation öffnen',action=Gtk.FileChooserAction.OPEN)
        dialog.add_buttons('Abbrechen',Gtk.ResponseType.CANCEL,'Öffnen',Gtk.ResponseType.OK)
        if dialog.run()==Gtk.ResponseType.OK:
            path=dialog.get_filename()
            def opened(data,error):
                if error:self.send('toast',text=error); return
                self.slides.update(active=True,slide=1,total=data['count'],name=Path(path).name)
                self.send('slides',presentation=dict(paths=data['paths']))
                self.impress.submit('start',None)
            self.impress.submit('open',path,opened)
        dialog.destroy()

    def calendar_changed(self,bus,sender,path,iface,signal,args):
        if self.current!='zeitstrahl':return
        values=args.unpack()[0]
        if signal=='EventsAddedOrUpdated':
            now=datetime.datetime.now().astimezone()
            today=now.replace(hour=0,minute=0,second=0,microsecond=0)
            for identity,title,start,end,_ in values:
                if start<(today+datetime.timedelta(days=1)).timestamp() and end>today.timestamp():
                    self.calendar[identity]=dict(title=title,start=start,end=end)
                else:self.calendar.pop(identity,None)
        elif signal=='EventsRemoved':
            for identity in values:self.calendar.pop(identity,None)
        elif signal=='ClientDisappeared':
            self.calendar={k:v for k,v in self.calendar.items() if not k.startswith(values)}

    def mode_changed(self,mode):
        if self.current==mode:return
        old=self.current
        self.current=mode
        if old in ('ambilight','pipette'):
            self.portal.close()
            self.portal=Portal()
        if mode in ('ambilight','pipette'):
            self.portal.start_screen(lambda error:self.send('toast',text=error) if error else None,precise=mode=='pipette')
        if mode=='zeitstrahl':
            self.calendar.clear()
            props=self.desktop.call(self.calendar_name,self.calendar_path,'org.freedesktop.DBus.Properties','GetAll',GLib.Variant('(s)',(self.calendar_name,)))[0]
            if props.get('HasCalendars'):
                # Refresh the shell's current calendar range without changing the displayed month.
                self.desktop.call(self.calendar_name,self.calendar_path,self.calendar_name,'SetTimeRange',GLib.Variant('(xxb)',(props['Since'],props['Until'],True)))

    def screen_state(self):
        if self.current not in ('ambilight','pipette') or not self.portal.row:return True
        if self.current=='pipette':
            state=self.desktop.state()
            if state.get('pointer'):self.portal.pointer=state['pointer']
            else:
                display=Gdk.Display.get_default()
                pointer=display.get_default_seat().get_pointer()
                _,x,y=pointer.get_position()
                monitor=display.get_monitor_at_point(x,y).get_geometry()
                self.portal.pointer=((x-monitor.x)/max(1,monitor.width),(y-monitor.y)/max(1,monitor.height))
        self.send('screen',row=base64.b64encode(self.portal.row).decode('ascii'),pointer=self.portal.pointer[0])
        return True

    def mic_apps_changed(self,apps):
        self.mics=apps
        if not apps and self.meter:
            self.meter.terminate(); self.meter=None; self.micpeak=0
        if apps and not self.meter:
            meter=subprocess.Popen(['pw-cat','--record','--target','@DEFAULT_AUDIO_SOURCE@','--properties','{ application.name = BarX node.name = barx-meter }','--rate','8000','--channels','1','--format','s16','-'],stdout=subprocess.PIPE,stderr=subprocess.DEVNULL)
            self.meter=meter
            def peaks():
                try:
                    while self.meter is meter:
                        data=meter.stdout.read(1024)
                        if not data:break
                        values=array.array('h');values.frombytes(data)
                        self.micpeak=max(abs(v) for v in values)/32768
                finally:
                    meter.stdout.close(); meter.wait()
                    if self.meter is meter:self.meter=None; self.micpeak=0
            threading.Thread(target=peaks,daemon=True).start()

    def state(self):
        if self.proc.poll() is not None:return False
        state=self.desktop.state()
        stats=self.sys.update()
        if self.impress.doc is not None and not getattr(self,'inspecting',False):
            self.inspecting=True
            def inspected(result,error):
                self.inspecting=False
                self.slides.update(result if result else dict(active=False,slide=0,notes=''))
            self.impress.submit('inspect',None,inspected)
        values=self.desktop.media_info()
        meta=values.get('Metadata',{})
        end=int(meta.get('mpris:length',0))*10
        media=dict(Title=meta.get('xesam:title',''),Artist=', '.join(meta.get('xesam:artist',[])),
                   SourceId=str(meta.get('mpris:trackid','')),Playing=values.get('PlaybackStatus')=='Playing',Available=bool(values),
                   CanSeek=bool(values.get('CanSeek')),End=end,MaxSeek=end,Position=int(values.get('Position',0))*10)
        self.track=media['SourceId']
        self.track_length=end//10
        battery=next(iter(stats['battery']),{})
        messages=[dict(App=n.get('app',''),Text=' · '.join(filter(None,[n.get('title'),n.get('body')])) ) for n in state.get('notifications',[])]
        if not self.args.check and time.monotonic()-getattr(self,'last_poll',0)>3:
            self.last_poll=time.monotonic()
            self.desktop.mic_apps(self.mic_apps_changed)
            self.ports=self.midi.ports()
        muted=subprocess.run(['wpctl','get-volume','@DEFAULT_AUDIO_SOURCE@'],capture_output=True,text=True).stdout
        self.send('state',cpu=stats['cpu'],ram=stats['memory'],battery=battery.get('capacity') or 0,charging=battery.get('status')!='Discharging',
                  title=state.get('title',''),app=state.get('app','').removesuffix('.desktop'),mic=self.mics,notifications=messages,
                  muted='MUTED' in muted,micpeak=self.micpeak,calendar=list(self.calendar.values())[:32],midiOutput=bool(self.midi and self.midi.handle),midiInput=bool(self.midi and self.midi.source),media=media,presentation=self.slides,ports=[p[0]+' '+p[1] for p in self.ports])
        return True

    def dispatch(self,op,args):
        try:
            if op=='menu':self.menu(args[0]); return False
            if self.args.check:return False
            if op=='current':self.mode_changed(args[0])
            elif op=='keys':
                codes=[KEYS[vk] for vk in args[0]]
                self.native.combo(*codes)
            elif op=='type':
                self.desktop.set_clip(args[0]); GLib.timeout_add(70,lambda:(self.native.combo(29,47),False)[1])
            elif op=='wheel':
                self.native.lib.keys_wheel(self.native.keyboard,1 if args[1] else 0,round(args[0]/120) or (1 if args[0]>0 else -1))
            elif op=='media':self.desktop.media({'previous':'Previous','next':'Next'}.get(args[0],'PlayPause'))
            elif op=='seek' and self.track:self.desktop.media('SetPosition',GLib.Variant('(ox)',(self.track,round(self.track_length*args[0]))))
            elif op=='micmute':subprocess.Popen(['wpctl','set-mute','@DEFAULT_AUDIO_SOURCE@','1' if args[0] else '0'])
            elif op=='midi':
                msg=args[0]; typ={0x80:7,0x90:6,0xb0:10}.get(msg&0xf0)
                if typ:self.midi.send(typ,msg&15,(msg>>8)&127,(msg>>16)&127)
            elif op=='route':
                def port(value):
                    return next((num for num,label in self.midi.ports() if value and (num==value or value==label or value.startswith(num+' '))), '')
                self.midi.route(port(args[0]),port(args[1]))
            elif op=='barlight' or op=='brightness':
                path=Path('/sys/class/backlight/appletb_backlight' if op=='barlight' else '/sys/class/backlight/gmux_backlight' if args[0]=='screen' else '/sys/class/leds/:white:kbd_backlight')
                maximum=int((path/'max_brightness').read_text())
                value=round(maximum*([0.35,0.65,1][args[0]] if op=='barlight' else int((path/'brightness').read_text())/maximum+args[1]/100))
                value=max(0,min(maximum,value))
                if args[0]=='screen':
                    if self.native.keyboard>=0:self.native.combo(225 if args[1]>0 else 224)
                else:(path/'brightness').write_text(str(value))
            elif op=='edit':subprocess.Popen(['xdg-open',args[0]])
            elif op=='setup':setup_hardware()
            elif op=='autostart':autostart('barx-linux',args[0])
            elif op=='restart':self.restart=True
            elif op=='presentation':
                command={'go':'goto','prev':'previous'}.get(args[0],args[0])
                if self.impress.doc is not None:
                    def updated(slide,error):
                        if error:self.send('toast',text=error)
                        elif slide:self.slides['slide']=slide
                    self.impress.submit(command,args[1]-1 if len(args)>1 else None,updated)
                elif command in ('next','previous','black'):self.native.combo({'next':106,'previous':105,'black':48}[command])
        except Exception as err:self.send('toast',text=str(err))
        return False

    def cleanup(self,*_):
        if self.proc:
            self.send('quit')
            try:self.proc.wait(timeout=2)
            except subprocess.TimeoutExpired:self.proc.terminate(); self.proc.wait(timeout=2)
        if self.meter:self.meter.terminate(); self.meter=None
        if hasattr(self,'native'):self.native.close()
        if getattr(self,'midi',None):self.midi.close()
        if hasattr(self,'impress'):self.impress.close()
        if hasattr(self,'portal'):self.portal.close()
        if self.restart:subprocess.Popen([sys.executable,__file__,'--tray'],start_new_session=True)


def main():
    parser=argparse.ArgumentParser()
    parser.add_argument('--tray',action='store_true')
    parser.add_argument('--smoke-test',action='store_true')
    parser.add_argument('--render-all',type=Path)
    parser.add_argument('--screenshot',type=Path)
    parser.add_argument('--check',metavar='PNG')
    parser.add_argument('--config')
    args=parser.parse_args()
    if args.smoke_test:
        with tempfile.TemporaryDirectory() as temp:
            folder=Path(temp)
            settings=folder/'config'
            settings.mkdir()
            (settings/'settings.json').write_text('{"Language":"de","Profile":"alles","LastMode":"system"}')
            render=(args.render_all or folder/'frames').resolve()
            render.mkdir(parents=True,exist_ok=True)
            binary=HERE/'BarX.dll'
            if not binary.exists():
                from build_original import build
                build()
                binary=BASE/'apps/BarX/BarX.dll'
            mono,refs,env=runtime()
            subprocess.run([mono,str(binary),'--verify',str(render)],env={**env,'BARX_SETTINGS':str(settings),'BARX_FONTS':str(HERE/'fonts')},stdout=subprocess.DEVNULL,check=True)
            args.config=str(settings)
            args.check=str(args.screenshot or folder/'current.png')
            result=run_host(args)
            print(json.dumps(dict(app='BarX',engine='Mono',modes=31,check=result==0)))
            return result
    return run_host(args)


def run_host(args):
    app=Host(args)
    for sig in (signal.SIGINT,signal.SIGTERM): GLib.unix_signal_add(GLib.PRIORITY_DEFAULT,sig,lambda:(app.quit(),False)[1])
    app.run([])
    return 1 if args.check and app.frames<3 else 0

if __name__=='__main__':sys.exit(main())
