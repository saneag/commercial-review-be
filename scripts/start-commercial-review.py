#!/usr/bin/env python3
"""Start Commercial Review on fixed loopback ports (frontend 5006, api 5007)."""
import argparse
import json
import os
from pathlib import Path
import pwd
import re
import socket
import shutil
import subprocess
import sys
import time
from datetime import datetime, timezone

ROOT = Path(__file__).resolve().parent.parent
FRONTEND_PORT = 5006
BACKEND_PORT = 5007
TUNNEL_UNIT = 'commercial-review-tunnel.service'


def pull_sources():
    repositories = [ROOT, ROOT.parent / 'ComercialReview']
    commands = []
    for repository in repositories:
        command = ['git', '-C', str(repository)]
        owner = repository.stat().st_uid
        if os.geteuid() == 0 and owner != 0:
            command = ['runuser', '-u', pwd.getpwuid(owner).pw_name, '--', *command]
        commands.append(command)
    for command in commands:
        git_env = {**os.environ, 'GIT_TERMINAL_PROMPT': '0'}
        subprocess.run([*command, 'fetch', '--prune', 'origin'], check=True, env=git_env)
        subprocess.run([*command, 'checkout', '--force', '-B', 'main', 'origin/main'], check=True, env=git_env)
        subprocess.run([*command, 'reset', '--hard', 'origin/main'], check=True, env=git_env)


def build_metadata(repositories=None):
    repositories = repositories or {
        'BACKEND_GIT_COMMIT': ROOT, 'FRONTEND_GIT_COMMIT': ROOT.parent / 'ComercialReview'}
    metadata = {'BUILT_AT': datetime.now(timezone.utc).strftime('%Y-%m-%dT%H:%M:%SZ')}
    for name, repository in repositories.items():
        command = ['git', '-C', str(repository)]
        owner = repository.stat().st_uid
        if os.geteuid() == 0 and owner != 0:
            command = ['runuser', '-u', pwd.getpwuid(owner).pw_name, '--', *command]
        metadata[name] = subprocess.check_output([*command, 'rev-parse', '--short', 'HEAD'], text=True).strip()
    return metadata


def busy_ports(ports, reserved=()):
    busy = []
    for port in ports:
        if port in reserved:
            busy.append(port)
            continue
        with socket.socket(socket.AF_INET, socket.SOCK_STREAM) as sock:
            try:
                sock.bind(('127.0.0.1', port))
            except OSError:
                busy.append(port)
    return busy


def require_free_ports(frontend, backend, reserved=()):
    busy = busy_ports((frontend, backend), reserved)
    if busy:
        raise RuntimeError('Required fixed port(s) busy: ' + ', '.join(map(str, busy))
                           + f' (frontend={frontend}, api={backend}); not choosing other ports')


def docker_reserved_ports():
    # Docker can reserve ports through NAT even when no socket listener is visible.
    ids = subprocess.check_output(['docker', 'ps', '-q'], text=True).split()
    if not ids:
        return set()
    containers = json.loads(subprocess.check_output(['docker', 'inspect', *ids], text=True))
    return {int(binding['HostPort']) for container in containers
            for bindings in (container.get('NetworkSettings', {}).get('Ports') or {}).values()
            for binding in (bindings or []) if binding.get('HostPort')}


def wait_tunnel_url(timeout=120):
    deadline = time.monotonic() + timeout
    try:
        while time.monotonic() < deadline:
            # An automatic restart after an API timeout creates a new invocation.
            invocation = subprocess.check_output([
                'systemctl', 'show', TUNNEL_UNIT, '--property=InvocationID', '--value',
            ], text=True, timeout=3).strip()
            if not re.fullmatch(r'[0-9a-f]{32}', invocation):
                return None
            logs = subprocess.check_output([
                'journalctl', '-b', '--no-pager', '-o', 'cat',
                '_SYSTEMD_INVOCATION_ID=' + invocation,
            ], text=True, timeout=max(0.1, min(3, deadline - time.monotonic())))
            # Do not mistake api.trycloudflare.com in an error for the website.
            urls = re.findall(r'https://[a-z0-9]+(?:-[a-z0-9]+)+\.trycloudflare\.com\b', logs)
            if urls:
                return urls[-1]
            time.sleep(max(0, min(1, deadline - time.monotonic())))
    except (OSError, subprocess.SubprocessError):
        return None
    return None


def start_tunnel(frontend):
    cloudflared = shutil.which('cloudflared')
    if not cloudflared:
        print('App is running; install cloudflared to enable the public tunnel.', file=sys.stderr)
        return
    # A separate systemd unit survives logout and the end of the boot launcher.
    # Restart only our own tunnel, leaving other Cloudflare services untouched.
    subprocess.run(['systemctl', 'stop', TUNNEL_UNIT], check=False,
                   stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    try:
        subprocess.run([
            'systemd-run', '--unit=' + TUNNEL_UNIT, '--collect',
            '--property=Restart=on-failure', '--property=RestartSec=5',
            '--', cloudflared, 'tunnel', '--url', f'http://127.0.0.1:{frontend}',
        ], check=True)
    except subprocess.CalledProcessError:
        print('App is running, but its Cloudflare tunnel could not start. Check systemd logs.', file=sys.stderr)
        return
    print('Public tunnel started in the background. Its temporary URL may change after restart.')
    print('Waiting up to 120 seconds for the public URL...', flush=True)
    url = wait_tunnel_url()
    if url:
        print(f'Public website: {url}', flush=True)
        return
    print('The public URL is not available yet. Check the tunnel logs for connection errors.', file=sys.stderr)
    print('Find the public URL: sudo journalctl -u commercial-review-tunnel -b --no-pager -o cat | '
          "grep -oE 'https://[a-z0-9-]+\\.trycloudflare\\.com' | tail -1")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--frontend-port', type=int,
                        default=int(os.environ.get('FRONTEND_PORT', FRONTEND_PORT)))
    parser.add_argument('--api-port', type=int,
                        default=int(os.environ.get('BACKEND_PORT', BACKEND_PORT)))
    args = parser.parse_args()
    for port in (args.frontend_port, args.api_port):
        if not 1 <= port <= 65535:
            parser.error('ports must be between 1 and 65535')
    if not (ROOT / '.env').is_file():
        raise RuntimeError('Configure the backend .env before starting Commercial Review')
    os.chdir(ROOT)
    pull_sources()
    build_env = {**os.environ, **build_metadata()}
    # Validate and build before stopping the current application.
    subprocess.run(['docker', 'compose', 'config', '--quiet'], check=True, env=build_env)
    subprocess.run(['docker', 'compose', 'build', 'migrate', 'api', 'frontend'], check=True, env=build_env)
    subprocess.run(['docker', 'compose', 'stop', 'frontend', 'api'], check=True)
    frontend, backend = args.frontend_port, args.api_port
    require_free_ports(frontend, backend, docker_reserved_ports())
    env = {**build_env, 'FRONTEND_PORT': str(frontend), 'BACKEND_PORT': str(backend)}
    subprocess.run(['docker', 'compose', 'up', '-d', '--wait', '--wait-timeout', '180'], env=env, check=True)
    import urllib.request
    for attempt in range(90):
        try:
            with urllib.request.urlopen(f'http://127.0.0.1:{backend}/health', timeout=3) as response:
                if response.status == 200:
                    break
        except (OSError, TimeoutError):
            time.sleep(2)
    else:
        raise RuntimeError('API health check failed; inspect docker compose logs api')
    # Refresh the frontend proxy after recreating the API.
    subprocess.run(['docker', 'compose', 'restart', 'frontend'], env=env, check=True)
    # start_tunnel(frontend)  # Temporary quick tunnel; replaced by the named tunnel.
    print('Commercial Review: https://intercon.sanea.dev')


if __name__ == '__main__':
    try:
        main()
    except (RuntimeError, OSError, subprocess.CalledProcessError) as error:
        print(f'Commercial Review startup failed: {error}', file=sys.stderr)
        sys.exit(1)
