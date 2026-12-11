import Gio from 'gi://Gio';
import GLib from 'gi://GLib';
import Shell from 'gi://Shell';
import St from 'gi://St';
import {Extension} from 'resource:///org/gnome/shell/extensions/extension.js';
import * as Main from 'resource:///org/gnome/shell/ui/main.js';

const XML = `<node><interface name="org.garagelab.BarX">
<method name="GetState"><arg type="s" direction="out"/></method>
<method name="GetClipboard"><arg type="s" direction="out"/></method>
<method name="GetClipboardImage"><arg type="s" direction="out"/></method>
<method name="SetClipboard"><arg type="s" direction="in"/></method>
<method name="SetClipboardImage"><arg type="s" direction="in"/></method>
<method name="FocusLast"/>
</interface></node>`;

export default class BarXBridge extends Extension {
    enable() {
        this._last = null;
        this._enabled = true;
        this._clipboard = St.Clipboard.get_default();
        this._focus = global.display.connect('notify::focus-window', () => this._remember());
        this._remember();
        this._object = Gio.DBusExportedObject.wrapJSObject(XML, this);
        this._object.export(Gio.DBus.session, '/org/garagelab/BarX');
        this._name = Gio.bus_own_name_on_connection(Gio.DBus.session, 'org.garagelab.BarX', Gio.BusNameOwnerFlags.NONE, null, null);
    }
    _remember() {
        const w = global.display.focus_window;
        if (!w) return;
        const app = Shell.WindowTracker.get_default().get_window_app(w);
        const id = app?.get_id() ?? '';
        const title = w.get_title() ?? '';
        if (!id.includes('BarX') && !id.includes('MacBreeze') && !title.startsWith('BarX') && !title.startsWith('MacBreeze')) this._last = w;
    }
    GetState() {
        this._remember();
        const w = this._last;
        const app = w ? Shell.WindowTracker.get_default().get_window_app(w) : null;
        const notifications = [];
        for (const source of Main.messageTray.getSources()) {
            for (const n of source.notifications ?? []) {
                notifications.push({title: String(n.title ?? ''), body: String(n.body ?? ''), app: String(source.title ?? '')});
            }
        }
        const [x, y] = global.get_pointer();
        const monitor = Main.layoutManager.monitors.find(m => x >= m.x && y >= m.y && x < m.x + m.width && y < m.y + m.height);
        const pointer = monitor ? [(x-monitor.x)/monitor.width, (y-monitor.y)/monitor.height] : [0.5, 0.5];
        return JSON.stringify({pointer, title: w?.get_title() ?? '', app: app?.get_id() ?? '', window_id: w ? String(w.get_stable_sequence()) : null, notifications: notifications.slice(-30).reverse()});
    }
    GetClipboardAsync(_params, invocation) {
        this._clipboard.get_text(St.ClipboardType.CLIPBOARD, (_clipboard, text) => {
            invocation.return_value(new GLib.Variant('(s)', [this._enabled ? (text ?? '').slice(0, 100000) : '']));
        });
    }
    GetClipboardImageAsync(_params, invocation) {
        if (!this._clipboard.get_mimetypes(St.ClipboardType.CLIPBOARD).includes('image/png')) {
            invocation.return_value(new GLib.Variant('(s)', ['']));
            return;
        }
        this._clipboard.get_content(St.ClipboardType.CLIPBOARD, 'image/png', (_clipboard, bytes) => {
            const data = bytes?.get_data();
            invocation.return_value(new GLib.Variant('(s)', [this._enabled && data && data.length <= 8 * 1024 * 1024 ? GLib.base64_encode(data) : '']));
        });
    }
    SetClipboard(text) { this._clipboard.set_text(St.ClipboardType.CLIPBOARD, text); }
    SetClipboardImage(data) {
        const bytes = GLib.base64_decode(data);
        if (bytes.length > 8 * 1024 * 1024) throw new Error('Bild zu groß');
        this._clipboard.set_content(St.ClipboardType.CLIPBOARD, 'image/png', new GLib.Bytes(bytes));
    }
    FocusLast() {
        if (this._last && !this._last.unmanaging) this._last.activate(global.get_current_time());
    }
    disable() {
        this._enabled = false;
        if (this._focus) global.display.disconnect(this._focus);
        this._focus = null;
        this._object?.unexport(); this._object = null;
        if (this._name) Gio.bus_unown_name(this._name);
        this._name = null; this._last = null; this._clipboard = null;
    }
}
