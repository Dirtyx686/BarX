"""Wayland-compatible audio, MIDI, media, clipboard, portal and network adapters."""
import array
import ctypes as C
import json
import math
import os
import re
import subprocess
import threading
import time
import urllib.request
import urllib.parse
from collections import Counter
from pathlib import Path
import gi
gi.require_version('Gtk','3.0')
gi.require_version('Gdk','3.0')
from gi.repository import Gio, GLib, Gdk, Gtk
import base64

def background(job,done):
    def worker():
        try: result,error=job(),None
        except Exception as e: result,error=None,str(e)
        GLib.idle_add(lambda:(done(result,error),False)[1])
    threading.Thread(target=worker,daemon=True).start()

def fetch(url,body=None,headers=None):
    req=urllib.request.Request(url,data=json.dumps(body).encode() if body is not None else None,headers={'User-Agent':'BarX-Linux/1.0',**(headers or {})})
    with urllib.request.urlopen(req,timeout=18) as response:
        data=response.read(4*1024*1024+1)
        if len(data)>4*1024*1024: raise RuntimeError('Antwort zu groß')
        return json.loads(data)

class Audio:
    def __init__(self):
        self.voices={}; self.phases={}; self.lock=threading.Lock(); self.stop=False; self.process=None; self.error=''; self.level=0; self.monitor=None; self.bands=[0]*48; self.muted=False; self.sustain=False; self.held=set()
        threading.Thread(target=self.worker,daemon=True).start()
    def on(self,token,note,velocity=100,wave='piano',freq=None):
        with self.lock:
            start=self.voices.get(token,(0,0,'',time.monotonic()))[3]
            self.voices[token]=(freq or 440*2**((note-69)/12),velocity/127,wave,start)
            self.held.add(token)
    def off(self,token):
        with self.lock:
            self.held.discard(token)
            if not self.sustain: self.voices.pop(token,None)
    def pedal(self,on):
        with self.lock:
            self.sustain=on
            if not on:
                for t in list(self.voices):
                    if t not in self.held: self.voices.pop(t,None)
    def clear(self):
        with self.lock: self.voices.clear(); self.held.clear(); self.sustain=False
    def tone(self,kind):
        notes={'ding':(84,.3),'pop':(96,.07),'tada':(76,.5),'fail':(38,.3),'clap':(72,.12),'laser':(100,.22),'bell':(88,.5),'kick':(28,.15),'snare':(55,.13),'hat':(112,.05)}
        n,d=notes.get(kind,(72,.2)); token=('sfx',time.monotonic()); self.on(token,n,wave='sine' if kind in ('ding','bell') else 'synth'); GLib.timeout_add(round(d*1000),lambda:(self.off(token),False)[1])
    def worker(self):
        rate=24000; frames=256; last_active=time.monotonic()
        try:
            while not self.stop:
                with self.lock: voices=dict(self.voices)
                samples=[0.0]*frames; now=time.monotonic()
                if voices and not self.muted: last_active=now
                if (not voices or self.muted) and (self.process is None or now-last_active>2):
                    if self.process:
                        self.process.terminate(); self.process.wait(timeout=1); self.process=None
                    time.sleep(.025); continue
                if self.process is None:
                    self.process=subprocess.Popen(['pw-cat','--playback','--properties','{ application.name = BarX node.name = barx-instruments }','--rate',str(rate),'--channels','1','--format','s16','--latency','256','-'],stdin=subprocess.PIPE,stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL)
                if not self.muted:
                    for token,(freq,velocity,wave,start) in voices.items():
                        phase=self.phases.get(token,0); step=math.tau*min(11000,freq)/rate
                        amp=.18*velocity/max(1,len(voices)**.5); attack=min(1,(now-start)*100)
                        decay=math.exp(-(now-start)*1.3) if wave=='piano' else 1
                        for k in range(frames):
                            v=math.sin(phase)
                            if wave=='piano': v=.72*v+.2*math.sin(2*phase)+.08*math.sin(3*phase)
                            elif wave=='synth': v=.75*v+.18*math.sin(2*phase)+.07*math.sin(4*phase)
                            elif wave=='square': v=1 if v>=0 else -1
                            elif wave=='saw': v=phase/math.pi-1
                            samples[k]+=v*amp*attack*decay; phase=(phase+step)%math.tau
                        self.phases[token]=phase
                self.phases={k:v for k,v in self.phases.items() if k in voices}
                self.level=sum(abs(v) for v in samples)/frames
                pcm=array.array('h',(round(max(-1,min(1,v))*26000) for v in samples))
                self.process.stdin.write(pcm.tobytes()); self.process.stdin.flush()
        except (OSError,BrokenPipeError) as e: self.error=str(e)
    def start_monitor(self):
        if self.monitor is not None: return
        try:
            self.monitor=subprocess.Popen(['pw-cat','--record','--target','@DEFAULT_AUDIO_SINK@','--properties','{ stream.capture.sink = true application.name = BarX node.name = barx-loopback }','--rate','12000','--channels','1','--format','s16','-'],stdout=subprocess.PIPE,stderr=subprocess.DEVNULL)
            def work():
                try:
                    while not self.stop and self.monitor is not None:
                        data=self.monitor.stdout.read(1024)
                        if len(data)<1024: break
                        samples=array.array('h'); samples.frombytes(data); values=[v/32768 for v in samples]
                        # 48 logarithmically spaced Goertzel bands, real loopback audio.
                        bands=[]
                        for i in range(48):
                            frequency=45*(5500/45)**(i/47); coeff=2*math.cos(math.tau*frequency/12000); q0=q1=0
                            for value in values: q=value+coeff*q0-q1; q1=q0; q0=q
                            magnitude=max(0,q0*q0+q1*q1-coeff*q0*q1)**.5/len(values)
                            bands.append(min(1,magnitude*14))
                        self.bands=[max(b,a*.7) for a,b in zip(self.bands,bands)]
                except (OSError,ValueError,AttributeError): pass
            threading.Thread(target=work,daemon=True).start()
        except OSError as e: self.error=str(e)
    def close(self):
        self.stop=True
        for p in (self.process,self.monitor):
            if p:
                p.terminate()
                try: p.wait(timeout=1)
                except subprocess.TimeoutExpired: p.kill()

class Midi:
    def __init__(self,received):
        self.received=received; self.notes={}; self.counts=Counter(); self.handle=C.c_void_p(); self.port=-1; self.error=''; self.stop=False; self.channel=0; self.velocity=100; self.destination=''; self.source=''
        self.lib=C.CDLL('libasound.so.2')
        for name,args in {'snd_seq_open':[C.POINTER(C.c_void_p),C.c_char_p,C.c_int,C.c_int], 'snd_seq_set_client_name':[C.c_void_p,C.c_char_p], 'snd_seq_create_simple_port':[C.c_void_p,C.c_char_p,C.c_uint,C.c_uint], 'snd_seq_event_output_direct':[C.c_void_p,C.c_void_p], 'snd_seq_event_input':[C.c_void_p,C.POINTER(C.c_void_p)],'snd_seq_close':[C.c_void_p],'snd_seq_connect_to':[C.c_void_p,C.c_int,C.c_int,C.c_int],'snd_seq_connect_from':[C.c_void_p,C.c_int,C.c_int,C.c_int], 'snd_seq_disconnect_to':[C.c_void_p,C.c_int,C.c_int,C.c_int], 'snd_seq_disconnect_from':[C.c_void_p,C.c_int,C.c_int,C.c_int]}.items(): getattr(self.lib,name).argtypes=args
        if self.lib.snd_seq_open(C.byref(self.handle),b'default',3,1)<0: self.error='ALSA-Sequencer nicht verfügbar'; self.handle=None; return
        self.lib.snd_seq_set_client_name(self.handle,b'BarX Linux')
        self.port=self.lib.snd_seq_create_simple_port(self.handle,b'Piano Synth DJ',1|2|32|64,2|(1<<20))
        if self.port<0: self.error='MIDI-Port konnte nicht angelegt werden'; return
        threading.Thread(target=self.reader,daemon=True).start()
    def ports(self):
        try:
            out=subprocess.run(['aconnect','-l'],capture_output=True,text=True,timeout=2).stdout
            result=[]; client=None; label=''
            for line in out.splitlines():
                match=re.match(r"client (\d+): '(.+)'",line)
                if match: client=int(match[1]); label=match[2]
                else:
                    match=re.match(r"\s+(\d+) '(.+)'",line)
                    if match and client not in (0,14) and label!='BarX Linux': result.append((f'{client}:{int(match[1])}',label+' · '+match[2].strip()))
            return result
        except (OSError,subprocess.TimeoutExpired): return []
    def route(self,destination='',source=''):
        if not self.handle: return
        for field,new,connect,disconnect in [('destination',destination,'snd_seq_connect_to','snd_seq_disconnect_to'),('source',source,'snd_seq_connect_from','snd_seq_disconnect_from')]:
            old=getattr(self,field)
            if old==new: continue
            self.clear()
            if old:
                a,b=map(int,old.split(':')); getattr(self.lib,disconnect)(self.handle,self.port,a,b)
            if new:
                a,b=map(int,new.split(':'))
                if getattr(self.lib,connect)(self.handle,self.port,a,b)<0: raise RuntimeError('MIDI-Verbindung fehlgeschlagen: '+new)
            setattr(self,field,new)
    def send(self,typ,ch,a,b):
        if not self.handle or self.port<0: return
        event=bytearray(32); event[0]=typ; event[3]=253; event[13]=self.port; event[14]=254
        event[16]=ch&15
        if typ in (6,7): event[17]=a&127; event[18]=b&127
        else:
            import struct
            struct.pack_into('Ii',event,20,a,b)
        buf=C.create_string_buffer(bytes(event)); self.lib.snd_seq_event_output_direct(self.handle,buf)
    def on(self,token,note):
        old=self.notes.get(token)
        key=(self.channel,max(0,min(127,note)))
        if old==key: return
        self.off(token); self.notes[token]=key; self.counts[key]+=1
        if self.counts[key]==1: self.send(6,*key,self.velocity)
    def off(self,token):
        if token not in self.notes: return
        ch,note=self.notes.pop(token); self.counts[(ch,note)]-=1
        if self.counts[(ch,note)]==0: self.send(7,ch,note,0); del self.counts[(ch,note)]
    def cc(self,cc,value,ch=None): self.send(10,self.channel if ch is None else ch,cc,max(0,min(127,value)))
    def clear(self):
        for token in list(self.notes): self.off(token)
        for ch in range(16): self.cc(64,0,ch); self.cc(123,0,ch)
    def reader(self):
        while not self.stop and self.handle:
            ptr=C.c_void_p(); n=self.lib.snd_seq_event_input(self.handle,C.byref(ptr))
            if n>=0 and ptr:
                e=C.string_at(ptr,32); typ,ch=e[0],e[16]
                if typ in (6,7): GLib.idle_add(self.received,0x90|ch if typ==6 else 0x80|ch,e[17],e[18])
                elif typ==10:
                    import struct
                    a,b=struct.unpack_from('Ii',e,20); GLib.idle_add(self.received,0xb0|ch,a,b)
            else: time.sleep(.005)
    def close(self):
        self.clear(); self.stop=True
        # Reader is nonblocking; allow it to leave before closing the ALSA handle.
        time.sleep(.01)
        if self.handle: self.lib.snd_seq_close(self.handle); self.handle=None

class Desktop:
    def __init__(self):
        self.bus=Gio.bus_get_sync(Gio.BusType.SESSION,None); self.clipboard=Gtk.Clipboard.get(Gdk.SELECTION_CLIPBOARD); self.bridge=False
    def call(self,name,path,interface,method,args=None,timeout=1000):
        return self.bus.call_sync(name,path,interface,method,args,None,Gio.DBusCallFlags.NONE,timeout,None).unpack()
    def state(self):
        try:
            value=self.call('org.garagelab.BarX','/org/garagelab/BarX','org.garagelab.BarX','GetState')[0]; self.bridge=True; return json.loads(value)
        except GLib.Error: self.bridge=False; return dict(title='',app='',notifications=[])
    def get_clip(self,done):
        if self.bridge:
            try: done(self.call('org.garagelab.BarX','/org/garagelab/BarX','org.garagelab.BarX','GetClipboard')[0]); return
            except GLib.Error: pass
        self.clipboard.request_text(lambda cb,text,data:done(text or ''),None)
    def set_clip(self,text):
        if self.bridge:
            try: self.call('org.garagelab.BarX','/org/garagelab/BarX','org.garagelab.BarX','SetClipboard',GLib.Variant('(s)',(text,))); return
            except GLib.Error: pass
        self.clipboard.set_text(text,-1)
    def get_image(self,done):
        if self.bridge:
            try:
                value=self.call('org.garagelab.BarX','/org/garagelab/BarX','org.garagelab.BarX','GetClipboardImage')[0]
                if value:
                    from gi.repository import GdkPixbuf
                    loader=GdkPixbuf.PixbufLoader(); loader.write(base64.b64decode(value)); loader.close(); done(loader.get_pixbuf()); return
            except (GLib.Error,ValueError): pass
        self.clipboard.request_image(lambda cb,image,data:done(image),None)
    def set_image(self,pixbuf):
        if self.bridge:
            try:
                ok,data=pixbuf.save_to_bufferv('png',[],[])
                if ok:
                    self.call('org.garagelab.BarX','/org/garagelab/BarX','org.garagelab.BarX','SetClipboardImage',GLib.Variant('(s)',(base64.b64encode(data).decode(),))); return
            except GLib.Error: pass
        self.clipboard.set_image(pixbuf)
    def focus_last(self):
        if self.bridge:
            try: self.call('org.garagelab.BarX','/org/garagelab/BarX','org.garagelab.BarX','FocusLast')
            except GLib.Error: pass
    def players(self):
        names=self.call('org.freedesktop.DBus','/org/freedesktop/DBus','org.freedesktop.DBus','ListNames')[0]
        return [n for n in names if n.startswith('org.mpris.MediaPlayer2.')]
    def media(self,method,argument=None):
        players=self.players()
        if not players: raise RuntimeError('Kein MPRIS-Medienplayer aktiv')
        self.call(players[0],'/org/mpris/MediaPlayer2','org.mpris.MediaPlayer2.Player',method,argument)
    def media_info(self):
        try:
            players=self.players()
            if not players: return {}
            values=self.call(players[0],'/org/mpris/MediaPlayer2','org.freedesktop.DBus.Properties','GetAll',GLib.Variant('(s)',('org.mpris.MediaPlayer2.Player',)))[0]
            return {k:v.unpack() if isinstance(v,GLib.Variant) else v for k,v in values.items()}
        except GLib.Error: return {}
    def mic_apps(self,done):
        def job():
            data=json.loads(subprocess.run(['pw-dump'],capture_output=True,text=True,timeout=3).stdout)
            return list({v['info']['props'].get('application.name','Mikrofon') for v in data if v.get('info',{}).get('props',{}).get('media.class')=='Stream/Input/Audio' and v.get('info',{}).get('state')=='running' and v['info']['props'].get('application.name')!='BarX' and not v['info']['props'].get('stream.capture.sink')})
        background(job,lambda value,error:done(value or []))

class Portal:
    def __init__(self):
        self.bus=Gio.bus_get_sync(Gio.BusType.SESSION,None); self.session=None; self.pipeline=None; self.colors=[]; self.fd=None; self.row=b""; self.pointer=(.5,.5); self.closed=False
    def request(self,interface,method,args,done):
        path=self.bus.call_sync('org.freedesktop.portal.Desktop','/org/freedesktop/portal/desktop',interface,method,args,GLib.VariantType.new('(o)'),Gio.DBusCallFlags.NONE,2000,None).unpack()[0]
        watch=None
        def response(conn,sender,path,iface,signal,params):
            self.bus.signal_unsubscribe(watch); code,result=params.unpack(); done(result,None) if code==0 else done(None,'Freigabe abgebrochen')
        watch=self.bus.signal_subscribe('org.freedesktop.portal.Desktop','org.freedesktop.portal.Request','Response',path,None,Gio.DBusSignalFlags.NONE,response)
    def pick(self,done):
        self.request('org.freedesktop.portal.Screenshot','PickColor',GLib.Variant('(sa{sv})',('',{})),lambda result,error:done(result.get('color') if result else None,error))
    def start_screen(self,done,precise=False):
        interface='org.freedesktop.portal.ScreenCast'
        def created(result,error):
            if error: done(error); return
            self.session=result['session_handle']
            if self.closed:self.close(); return
            self.request(interface,'SelectSources',GLib.Variant('(oa{sv})',(self.session,{'types':GLib.Variant('u',1),'multiple':GLib.Variant('b',False),'cursor_mode':GLib.Variant('u',1)})),selected)
        def selected(result,error):
            if error: done(error); return
            self.request(interface,'Start',GLib.Variant('(osa{sv})',(self.session,'',{})),started)
        def started(result,error):
            if error: done(error); return
            try:
                node=result['streams'][0][0]
                reply,fds=self.bus.call_with_unix_fd_list_sync('org.freedesktop.portal.Desktop','/org/freedesktop/portal/desktop',interface,'OpenPipeWireRemote',GLib.Variant('(oa{sv})',(self.session,{})),GLib.VariantType.new('(h)'),Gio.DBusCallFlags.NONE,2000,None,None)
                self.fd=fds.get(reply.unpack()[0])
                import gi; gi.require_version('Gst','1.0'); from gi.repository import Gst
                Gst.init(None)
                caps='format=RGB' if precise else 'format=RGB,width=217,height=60'
                self.pipeline=Gst.parse_launch(f'pipewiresrc fd={self.fd} path={node} do-timestamp=true ! videoconvert ! videoscale ! videorate drop-only=true ! video/x-raw,{caps},framerate=12/1 ! appsink name=screen emit-signals=true max-buffers=1 drop=true')
                sink=self.pipeline.get_by_name('screen')
                def sample(sink):
                    sample=sink.emit('pull-sample'); buf=sample.get_buffer(); ok,mapping=buf.map(Gst.MapFlags.READ)
                    if ok:
                        caps=sample.get_caps().get_structure(0)
                        width,height=caps.get_value('width'),caps.get_value('height')
                        stride=((width*3+3)//4)*4
                        y=max(0,min(height-1,int(self.pointer[1]*height)))
                        if precise:self.row=bytes(mapping.data[y*stride:y*stride+width*3])
                        else:self.row=bytes(mapping.data[(height-1)*stride:(height-1)*stride+width*3])
                        buf.unmap(mapping)
                    return Gst.FlowReturn.OK
                sink.connect('new-sample',sample); self.pipeline.set_state(Gst.State.PLAYING); done(None)
            except Exception as e: done(str(e))
        self.request(interface,'CreateSession',GLib.Variant('(a{sv})',({},)),created)
    def close(self):
        self.closed=True
        if self.pipeline:
            from gi.repository import Gst
            self.pipeline.set_state(Gst.State.NULL); self.pipeline=None
        if self.fd is not None: os.close(self.fd); self.fd=None
        if self.session:
            try: self.bus.call_sync('org.freedesktop.portal.Desktop',self.session,'org.freedesktop.portal.Session','Close',None,None,Gio.DBusCallFlags.NONE,1000,None)
            except GLib.Error: pass
            self.session=None

def secret(value=None):
    import gi
    gi.require_version('Secret','1')
    from gi.repository import Secret
    schema=Secret.Schema.new('org.garagelab.BarX',Secret.SchemaFlags.NONE,{'service':Secret.SchemaAttributeType.STRING})
    attrs={'service':'anthropic'}
    if value is not None:
        if value: Secret.password_store_sync(schema,attrs,Secret.COLLECTION_DEFAULT,'BarX Anthropic API',value,None)
        else: Secret.password_clear_sync(schema,attrs,None)
    return Secret.password_lookup_sync(schema,attrs,None) or ''
