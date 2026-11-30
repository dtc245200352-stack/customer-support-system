#!/usr/bin/env python3
"""Generate local credentials. Never overwrite an existing .env."""
import secrets
from settings import ROOT

path = ROOT / '.env'
if path.exists():
    raise SystemExit('.env already exists; keep it or edit it yourself.')
with path.open('x') as file:
    file.write('POSTGRES_HOST=localhost\nPOSTGRES_PORT=5432\nPOSTGRES_DB=support\nPOSTGRES_USER=support\n'
               'POSTGRES_PASSWORD=' + secrets.token_urlsafe(32) + '\n'
               'RABBITMQ_DEFAULT_USER=support\nRABBITMQ_DEFAULT_PASS=' + secrets.token_urlsafe(32) + '\n'
               'Seed__Password=Demo7!' + secrets.token_urlsafe(20) + '\n'
               'ASPNETCORE_ENVIRONMENT=Development\n')
path.chmod(0o600)
print('Created .env. Demo password is Seed__Password in that file; do not commit it.')
