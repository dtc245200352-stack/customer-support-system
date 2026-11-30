#!/usr/bin/env python3
"""Start API or apply migrations/reference data; .env is loaded automatically."""
import argparse
import subprocess
from settings import ROOT, api_environment

parser = argparse.ArgumentParser()
parser.add_argument('command', choices=['api', 'migrate', 'seed'])
parser.add_argument('--port', type=int, default=5080)
args = parser.parse_args()
project = ROOT / 'src/Support.Api'
dll = project / 'bin/Debug/net10.0/Support.Api.dll'
if not dll.exists():
    parser.error('Run dotnet build CustomerSupport.slnx first')
command = ['dotnet', str(dll)]
if args.command == 'api':
    command += ['--urls', f'http://localhost:{args.port}']
elif args.command == 'migrate':
    command += ['--migrate']
else:
    command += ['--migrate', '--seed']
raise SystemExit(subprocess.call(command, cwd=project, env=api_environment()))
