"""Native settings window backed by the running BarX engine's menu actions."""

import gi

gi.require_version("Gtk", "3.0")
from gi.repository import Gtk, Pango


class Preferences(Gtk.ApplicationWindow):
    def __init__(self, application, activate_item, create_menu):
        super().__init__(application=application, title="BarX · Einstellungen")
        self.activate_item = activate_item
        self.create_menu = create_menu
        self.set_default_size(660, 650)
        self.set_icon_name("barx-linux")
        self.connect("delete-event", self.on_close)
        header = Gtk.HeaderBar(title="BarX · Einstellungen", show_close_button=True)
        self.set_titlebar(header)
        scroll = Gtk.ScrolledWindow()
        scroll.set_policy(Gtk.PolicyType.NEVER, Gtk.PolicyType.AUTOMATIC)
        self.add(scroll)
        self.rows = Gtk.Box(orientation=Gtk.Orientation.VERTICAL, spacing=8, margin=18)
        scroll.add(self.rows)

    def on_close(self, window, event):
        self.hide()
        return True

    def update(self, entries):
        for child in self.rows.get_children():
            self.rows.remove(child)
            child.destroy()
        for node in entries:
            if node["role"] in ("preview", "mode", "about", "quit"):
                continue
            if node["separator"]:
                self.rows.pack_start(Gtk.Separator(), False, False, 4)
                continue
            if node["children"]:
                row = Gtk.Box(spacing=16)
                label = Gtk.Label(label=node["text"], xalign=0, hexpand=True)
                label.set_line_wrap(True)
                row.pack_start(label, True, True, 0)
                selected = [child["text"] for child in node["children"] if child["check"]]
                control = Gtk.MenuButton(label=", ".join(selected) or "Auswählen …")
                control.get_child().set_ellipsize(Pango.EllipsizeMode.END)
                control.get_child().set_max_width_chars(22)
                control.set_popup(self.create_menu(node["children"]))
                row.pack_end(control, False, False, 0)
            elif node["role"] == "toggle":
                row = Gtk.CheckButton(label=node["text"], active=node["check"])
                row.connect("toggled", lambda _, item_id=node["id"]: self.activate_item(item_id))
            else:
                row = Gtk.Button(label=node["text"])
                row.connect("clicked", lambda _, item_id=node["id"]: self.activate_item(item_id))
            row.set_sensitive(node["enabled"])
            self.rows.pack_start(row, False, False, 0)
        self.rows.show_all()
