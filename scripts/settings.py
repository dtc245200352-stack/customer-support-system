"""Load local .env without executing shell code or printing secrets."""
import os
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


def environment():
    values = {}
    path = ROOT / '.env'
    if path.exists():
        for line in path.read_text().splitlines():
            if line.strip() and not line.lstrip().startswith('#'):
                key, separator, value = line.partition('=')
                if not separator:
                    raise ValueError('Invalid .env line; expected KEY=value')
                values[key.strip()] = value.strip()
    values.update(os.environ)  # Explicit environment overrides file settings.
    values.setdefault('ASPNETCORE_ENVIRONMENT', 'Development')
    return values


def connection(values, database=None):
    if database is None and values.get('ConnectionStrings__Support'):
        return values['ConnectionStrings__Support']
    parts = {
        'Host': values.get('POSTGRES_HOST', 'localhost'),
        'Port': values.get('POSTGRES_PORT', '5432'),
        'Database': database or values.get('POSTGRES_DB', 'support'),
        'Username': values.get('POSTGRES_USER', 'support'),
        'Password': values.get('POSTGRES_PASSWORD', ''),
    }
    if not parts['Password']:
        raise ValueError('Set POSTGRES_PASSWORD in .env or environment first')
    return ';'.join(key + '="' + value.replace('"', '""') + '"' for key, value in parts.items())


def api_environment(database=None):
    values = environment()
    values['ConnectionStrings__Support'] = connection(values, database)
    return values
