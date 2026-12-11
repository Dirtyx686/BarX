import contextlib
import errno
import io
import tempfile
import unittest
from importlib.machinery import SourceFileLoader
from importlib.util import module_from_spec, spec_from_loader
from pathlib import Path
from unittest.mock import patch


loader = SourceFileLoader("barx_display_setup", str(Path(__file__).resolve().parents[1] / "barx-display-setup"))
setup = module_from_spec(spec_from_loader(loader.name, loader))
loader.exec_module(setup)


class DisplaySetupTests(unittest.TestCase):
    def setUp(self):
        directory = tempfile.TemporaryDirectory()
        self.addCleanup(directory.cleanup)
        self.sysfs = Path(directory.name)
        self.usb = self.sysfs / "bus/usb"
        self.device = self.usb / "devices/7-6"
        self.interface = self.device / "7-6:2.1"
        self.interface.mkdir(parents=True)
        self.driver = self.usb / "drivers/appletbdrm"
        self.driver.mkdir(parents=True)
        self.bind = self.driver / "bind"
        self.bind.touch()
        self.configuration = self.device / "bConfigurationValue"
        self.configuration.write_text("2")
        (self.device / "idVendor").write_text("05ac")
        (self.device / "idProduct").write_text("8302")
        (self.interface / "modalias").write_text("usb:v05ACp8302d0201dc00dsc00dp00ic10isc00ip00in01")
        self.writes = []

    def card_ready(self):
        (self.interface / "driver").symlink_to(self.driver)
        card = self.interface / "drm/card3"
        card.mkdir(parents=True)
        (card / "dev").touch()

    def run_setup(self, on_bind=None, on_sleep=None, timeout=30):
        elapsed = 0
        real_write = Path.write_text

        def write(path, value):
            self.writes.append((path, value.strip()))
            if path == self.bind and on_bind:
                on_bind()
            return real_write(path, value)

        def sleep(delay):
            nonlocal elapsed
            elapsed += delay
            if on_sleep:
                on_sleep(elapsed)

        with patch.object(Path, "write_text", write), patch.object(setup.time, "sleep", sleep), \
                patch.object(setup.time, "monotonic", lambda: elapsed), contextlib.redirect_stdout(io.StringIO()):
            return setup.bring_up(self.sysfs, timeout=timeout)

    def test_device_appears_then_first_bind_times_out(self):
        self.configuration.write_text("1")
        parked = self.sysfs / "waiting"
        self.device.rename(parked)

        def wake(elapsed):
            if parked.exists():
                parked.rename(self.device)

        def probe():
            if self.writes.count((self.bind, self.interface.name)) == 1:
                raise OSError(errno.ETIMEDOUT, "probe timeout")
            self.card_ready()

        self.assertTrue(self.run_setup(on_bind=probe, on_sleep=wake))
        self.assertEqual(self.writes, [(self.configuration, "0"), (self.configuration, "2"),
                                       (self.bind, self.interface.name), (self.bind, self.interface.name)])

    def test_failed_probes_cycle_once_and_stop(self):
        def fail():
            raise OSError(errno.ENODEV, "probe failed")

        self.assertFalse(self.run_setup(on_bind=fail))
        self.assertEqual(self.writes[:5], [(self.bind, self.interface.name)] * 3 +
                         [(self.configuration, "0"), (self.configuration, "2")])
        self.assertEqual(self.writes.count((self.configuration, "0")), 1)

    def test_healthy_display_needs_no_writes(self):
        self.card_ready()
        self.assertTrue(self.run_setup(timeout=0))
        self.assertEqual(self.writes, [])

    def test_claimed_interface_without_card_times_out(self):
        (self.interface / "driver").symlink_to(self.driver)
        self.assertFalse(self.run_setup())
        self.assertEqual(self.writes, [])

    def test_does_not_bind_hid_interface_or_configure_keyboard(self):
        (self.interface / "modalias").write_text("usb:v05ACp8302d0201dc00dsc00dp00ic03isc00ip00in00")
        self.assertFalse(self.run_setup())
        (self.device / "idProduct").write_text("8102")
        self.configuration.write_text("1")
        self.assertFalse(self.run_setup())
        self.assertEqual(self.writes, [])
