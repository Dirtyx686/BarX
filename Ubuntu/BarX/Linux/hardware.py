import ctypes as C
import fcntl
import os
import struct
from pathlib import Path
from gi.repository import GLib

def missing_display_status():
    for product in Path('/sys/bus/usb/devices').glob('*/idProduct'):
        try:
            device=product.parent
            if product.read_text().strip()!='8302' or (device/'idVendor').read_text().strip()!='05ac':
                continue
            configuration=(device/'bConfigurationValue').read_text().strip()
        except OSError:
            continue
        if configuration=='1':
            return 'Touch Bar im Standardmodus – Hardware einrichten'
        if configuration=='2':
            return 'Touch Bar erkannt · warte auf den Anzeigetreiber appletbdrm'
    return 'Warte auf die Touch Bar'

class Native:
    def __init__(self):
        self.lib=C.CDLL(str(Path(__file__).with_name('libbarx.so')))
        l=self.lib
        l.bar_error.restype=C.c_char_p
        l.bar_open.argtypes=[C.c_char_p]; l.bar_open.restype=C.c_void_p
        l.bar_close.argtypes=[C.c_void_p]
        l.bar_width.argtypes=[C.c_void_p]; l.bar_width.restype=C.c_int
        l.bar_present.argtypes=[C.c_void_p,C.c_void_p,C.c_int,C.c_int,C.c_int]
        l.keys_open.restype=C.c_int
        l.keys_event.argtypes=[C.c_int,C.c_int,C.c_int]
        l.keys_close.argtypes=[C.c_int]
        self.display=None; self.keyboard=-1; self.touch=None; self.watch=None
        self.status='Hardware noch nicht eingerichtet'; self.active={}; self.slots={}; self.slot=0
        self.physical_keyboard=None; self.keyboard_watch=None
    def connect_keyboard(self,callback):
        if self.physical_keyboard is not None: return
        for event in Path('/sys/class/input').glob('event*'):
            try:
                if (event/'device/name').read_text().strip()!='Apple Inc. Apple Internal Keyboard / Trackpad': continue
                # Both interfaces emit EV_KEY, but only the keyboard has KEY_A (30).
                keys=(event/'device/capabilities/key').read_text().split()
                if not keys or not (int(keys[-1],16)&(1<<30)): continue
                self.physical_keyboard=os.open('/dev/input/'+event.name,os.O_RDONLY|os.O_NONBLOCK|os.O_CLOEXEC)
                def key_read(fd,condition):
                    if condition & (GLib.IO_HUP|GLib.IO_ERR):
                        os.close(self.physical_keyboard); self.physical_keyboard=None; self.keyboard_watch=None; return False
                    try: data=os.read(fd,24*128)
                    except BlockingIOError: return True
                    for off in range(0,len(data)-23,24):
                        _,_,typ,code,value=struct.unpack_from('llHHi',data,off)
                        if typ==1: callback(code,value)
                    return True
                self.keyboard_watch=GLib.io_add_watch(self.physical_keyboard,GLib.IO_IN|GLib.IO_HUP|GLib.IO_ERR,key_read)
                return
            except OSError: continue
    def error(self): return self.lib.bar_error().decode(errors='replace')
    def connect(self, callback):
        if self.keyboard<0: self.keyboard=self.lib.keys_open()
        if not self.display:
            cards=[card for card in Path('/sys/class/drm').glob('card[0-9]*')
                   if '-' not in card.name and (card/'device/driver').resolve().name=='appletbdrm']
            if not cards:
                self.status=missing_display_status()
                return
            for card in cards:
                d=self.lib.bar_open(str(Path('/dev/dri')/card.name).encode())
                if d:
                    self.display=d
                    break
                self.status=self.error()
            if not self.display: return
        self.status=f'Touch Bar verbunden · {self.lib.bar_width(self.display)} × 60'
        if self.touch is None:
            for event in Path('/sys/class/input').glob('event*'):
                try:
                    name=(event/'device/name').read_text()
                except OSError:
                    continue
                if 'Touch Bar Display Touchpad' not in name: continue
                try:
                    self.touch=os.open('/dev/input/'+event.name,os.O_RDONLY|os.O_NONBLOCK|os.O_CLOEXEC)
                    def axis(code):
                        buf=bytearray(24); fcntl.ioctl(self.touch,0x80184540+code,buf,True)
                        return struct.unpack('6i',buf)[1:3]
                    self.xr=axis(0x35); self.yr=axis(0x36)
                    self.callback=callback
                    self.watch=GLib.io_add_watch(self.touch,GLib.IO_IN|GLib.IO_HUP|GLib.IO_ERR,self.read_touch)
                    break
                except OSError as e:
                    if self.touch is not None: os.close(self.touch)
                    self.touch=None; self.status+=' · Touch: '+str(e)
    def read_touch(self, fd, condition):
        if condition & (GLib.IO_HUP|GLib.IO_ERR):
            for slot,prev in list(self.active.items()): self.callback(slot,*prev,'up')
            self.active.clear(); self.slots.clear(); os.close(self.touch); self.touch=None; self.watch=None
            return False
        try: data=os.read(fd,24*128)
        except BlockingIOError: return True
        for off in range(0,len(data)-23,24):
            _,_,typ,code,value=struct.unpack_from('llHHi',data,off)
            if typ==0 and code==3:
                # Lost sync: release held notes/controls instead of retaining a stuck key.
                for slot,prev in list(self.active.items()): self.callback(slot,*prev,'up')
                self.active.clear(); self.slots.clear()
            elif typ==3:
                if code==0x2f: self.slot=value
                else:
                    slot=self.slots.setdefault(self.slot,{'id':-1,'x':0,'y':0})
                    if code==0x39: slot['id']=value
                    elif code==0x35: slot['x']=value
                    elif code==0x36: slot['y']=value
            elif typ==0 and code==0:
                for token,slot in self.slots.items():
                    prev=self.active.get(token)
                    x=max(0,min(2169,(slot['x']-self.xr[0])*2170/max(1,self.xr[1]-self.xr[0])))
                    y=max(0,min(59,(slot['y']-self.yr[0])*60/max(1,self.yr[1]-self.yr[0])))
                    if slot['id']>=0:
                        if prev is None: self.callback(token,x,y,'down')
                        elif prev!=(x,y): self.callback(token,x,y,'move')
                        self.active[token]=(x,y)
                    elif prev is not None:
                        self.callback(token,*prev,'up'); self.active.pop(token,None)
        return True
    def present(self,surface):
        if not self.display: return
        surface.flush(); view=surface.get_data(); buf=(C.c_ubyte*len(view)).from_buffer(view)
        if self.lib.bar_present(self.display,buf,surface.get_width(),60,surface.get_stride())<0:
            self.status=self.error(); self.lib.bar_close(self.display); self.display=None
    def key(self, code, value):
        if self.keyboard<0: raise RuntimeError('Tastaturzugriff fehlt. Hardware einrichten.')
        if self.lib.keys_event(self.keyboard,code,value)<0: raise RuntimeError(self.error())
    def combo(self,*codes):
        for code in codes: self.key(code,1)
        def release():
            for code in reversed(codes): self.key(code,0)
            return False
        GLib.timeout_add(45,release)
    def close(self):
        if self.keyboard_watch: GLib.source_remove(self.keyboard_watch)
        if self.physical_keyboard is not None: os.close(self.physical_keyboard)
        if self.watch: GLib.source_remove(self.watch)
        if self.touch is not None: os.close(self.touch)
        self.lib.keys_close(self.keyboard); self.keyboard=-1
        if self.display: self.lib.bar_close(self.display); self.display=None
