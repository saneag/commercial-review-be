import importlib.util
from pathlib import Path
import socket
import subprocess
import tempfile
import unittest
from unittest.mock import patch

spec = importlib.util.spec_from_file_location('launcher', Path(__file__).with_name('start-commercial-review.py'))
launcher = importlib.util.module_from_spec(spec)
spec.loader.exec_module(launcher)

class LauncherTests(unittest.TestCase):
    def test_skips_reserved_docker_port(self):
        with socket.socket() as sock:
            sock.bind(('127.0.0.1', 0))
            occupied = sock.getsockname()[1]
            if occupied < 65530:
                front, back = launcher.find_pair(occupied, {occupied + 1})
                self.assertGreater(front, occupied + 1)
                self.assertEqual(back, front + 1)

    def test_preflights_both_repositories_before_any_pull(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary) / 'backend'
            root.mkdir()
            (root.parent / 'ComercialReview').mkdir()
            with patch.object(launcher, 'ROOT', root), \
                 patch.object(launcher.subprocess, 'check_output', side_effect=['', ' M changed.cs']), \
                 patch.object(launcher.subprocess, 'run') as run:
                with self.assertRaisesRegex(RuntimeError, 'tracked local changes'):
                    launcher.pull_sources()
                run.assert_not_called()

    def test_failed_pull_stops_deployment(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary) / 'backend'
            root.mkdir()
            (root.parent / 'ComercialReview').mkdir()
            with patch.object(launcher, 'ROOT', root), \
                 patch.object(launcher.subprocess, 'check_output', return_value=''), \
                 patch.object(launcher.subprocess, 'run', side_effect=subprocess.CalledProcessError(1, 'git')) as run:
                with self.assertRaises(subprocess.CalledProcessError):
                    launcher.pull_sources()
                self.assertEqual(run.call_count, 1)

if __name__ == '__main__':
    unittest.main()
