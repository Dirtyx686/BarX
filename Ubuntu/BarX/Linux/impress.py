"""LibreOffice Impress equivalent of BarX's PowerPoint COM adapter.

All UNO work is confined to one worker thread. Connection is opt-in by opening
a presentation from BarX; the listener is bound only to localhost.
"""
import queue
import subprocess
import tempfile
import threading
import time
from pathlib import Path
from gi.repository import GLib

class Impress:
    def __init__(self):
        self.jobs=queue.Queue(); self.doc=None; self.context=None; self.tmp=tempfile.TemporaryDirectory(prefix='barx-slides-'); self.stop=False
        threading.Thread(target=self.worker,daemon=True).start()
    def submit(self,command,value=None,done=None): self.jobs.put((command,value,done))
    def worker(self):
        while not self.stop:
            item=self.jobs.get()
            if item is None: return
            command,value,done=item
            try: result=self.execute(command,value); error=None
            except Exception as e: result=None; error=str(e)
            if done: GLib.idle_add(lambda result=result,error=error,done=done:(done(result,error),False)[1])
    def execute(self,command,value):
        import uno
        from com.sun.star.beans import PropertyValue
        def prop(name,value):
            p=PropertyValue(); p.Name=name; p.Value=value; return p
        if command=='open':
            subprocess.Popen(['libreoffice','--impress','--norestore','--accept=socket,host=localhost,port=2002;urp;StarOffice.ServiceManager'],stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL)
            local=uno.getComponentContext(); resolver=local.ServiceManager.createInstanceWithContext('com.sun.star.bridge.UnoUrlResolver',local)
            last=None
            for _ in range(50):
                try: self.context=resolver.resolve('uno:socket,host=localhost,port=2002;urp;StarOffice.ComponentContext'); break
                except Exception as e: last=e; time.sleep(.2)
            if not self.context: raise RuntimeError('Impress-Verbindung fehlgeschlagen: '+str(last))
            desktop=self.context.ServiceManager.createInstanceWithContext('com.sun.star.frame.Desktop',self.context)
            self.doc=desktop.loadComponentFromURL(uno.systemPathToFileUrl(str(Path(value).resolve())),'_blank',0,())
            pages=self.doc.getDrawPages(); count=pages.getCount(); paths=[]
            export=self.context.ServiceManager.createInstanceWithContext('com.sun.star.drawing.GraphicExportFilter',self.context)
            for i in range(min(count,200)):
                path=Path(self.tmp.name)/(str(i)+'.png'); export.setSourceDocument(pages.getByIndex(i)); export.filter((prop('URL',uno.systemPathToFileUrl(str(path))),prop('MediaType','image/png'),prop('FilterData',uno.Any('[]com.sun.star.beans.PropertyValue',(prop('PixelWidth',192),prop('PixelHeight',108)))))); paths.append(str(path))
            return dict(count=count,paths=paths)
        if self.doc is None: raise RuntimeError('Präsentation zuerst über BarX öffnen')
        presentation=self.doc.getPresentation()
        if command=='inspect':
            if not presentation.isRunning():
                return dict(active=False,slide=0,notes='')
            controller=presentation.getController()
            index=controller.getCurrentSlideIndex()
            notes=self.doc.getDrawPages().getByIndex(index).getNotesPage()
            lines=[]
            for i in range(notes.getCount()):
                shape=notes.getByIndex(i)
                if shape.supportsService('com.sun.star.presentation.NotesShape') and hasattr(shape,'String'):
                    lines.append(shape.String)
            return dict(active=True,slide=index+1,notes='\n'.join(lines))
        if command=='start': presentation.start(); return 0
        if command=='end': presentation.end(); return None
        controller=presentation.getController()
        if controller is None: presentation.start(); controller=presentation.getController()
        if command=='next': controller.gotoNextSlide()
        elif command=='previous': controller.gotoPreviousSlide()
        elif command=='goto': controller.gotoSlideIndex(int(value))
        elif command=='black': controller.blankScreen(0)
        elif command=='unblank': controller.resume()
        return controller.getCurrentSlideIndex()+1
    def close(self): self.stop=True; self.jobs.put(None); self.tmp.cleanup()
