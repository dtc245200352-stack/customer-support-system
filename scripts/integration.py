#!/usr/bin/env python3
"""Day 2–5 acceptance tests against a dedicated PostgreSQL database and real HTTP.

Requires an existing database whose name ends in _tests, a built API, and psql.
Keeps test records for inspection; never drops databases or application tables.
"""
import http.cookiejar
import json
import os
import shutil
import socket
import subprocess
import tempfile
import time
import urllib.error
import urllib.parse
import urllib.request
import uuid
from settings import ROOT, api_environment, environment

values = environment()
database = values.get('TEST_DATABASE_NAME', 'support_integration_tests')
if not database.endswith('_tests') or database == values.get('POSTGRES_DB', 'support'):
    raise SystemExit('Refusing to test against a non-test or application database')
psql = values.get('PSQL') or shutil.which('psql')
if not psql:
    raise SystemExit('Install PostgreSQL client or set PSQL to its executable path')
env = api_environment(database)
env['ASPNETCORE_ENVIRONMENT'] = 'Development'
env['Logging__LogLevel__Default'] = 'Warning'
env['Seed__Password'] = 'Test7!' + uuid.uuid4().hex if not values.get('Seed__Password') else values['Seed__Password']
db_env = dict(env, PGHOST=values.get('POSTGRES_HOST', 'localhost'), PGPORT=values.get('POSTGRES_PORT', '5432'),
              PGDATABASE=database, PGUSER=values.get('POSTGRES_USER', 'support'), PGPASSWORD=values['POSTGRES_PASSWORD'])
project = ROOT / 'src/Support.Api'
dll = project / 'bin/Debug/net10.0/Support.Api.dll'
log = tempfile.TemporaryFile(mode='w+')
process = None
checks = 0


def sql(statement):
    result = subprocess.run([psql, '-X', '--no-password', '-v', 'ON_ERROR_STOP=1', '-At'],
                            input=statement, env=db_env, text=True, capture_output=True, check=True)
    return result.stdout.strip()


def check(condition, message):
    global checks
    if not condition:
        raise AssertionError(message)
    checks += 1
    print('PASS', message, flush=True)


with socket.socket() as sock:
    sock.bind(('127.0.0.1', 0))
    port = sock.getsockname()[1]
base = f'http://127.0.0.1:{port}'


class Client:
    def __init__(self):
        self.jar = http.cookiejar.CookieJar()
        self.opener = urllib.request.build_opener(urllib.request.HTTPCookieProcessor(self.jar))
        self.token = None

    def request(self, method, path, body=None, csrf=True):
        headers = {'Content-Type': 'application/json'}
        if self.token and csrf:
            headers['X-CSRF-TOKEN'] = self.token
        request = urllib.request.Request(base + path, data=json.dumps(body).encode() if body is not None else None,
                                         headers=headers, method=method)
        try:
            response = self.opener.open(request, timeout=10)
        except urllib.error.HTTPError as error:
            response = error
        with response:
            raw = response.read()
            return response.status, json.loads(raw) if raw else None, response.headers

    def csrf(self):
        status, result, _ = self.request('GET', '/auth/csrf')
        assert status == 200
        self.token = result['token']

    def login(self, email, password=None):
        self.csrf()
        status, result, headers = self.request('POST', '/auth/login', {'email': email, 'password': password or env['Seed__Password']})
        assert status == 200, (status, result)
        self.csrf()  # Antiforgery token must be renewed after the identity changes.
        return result, headers


def stop():
    global process
    if process and process.poll() is None:
        process.terminate()
        try:
            process.wait(timeout=8)
        except subprocess.TimeoutExpired:
            process.kill()
            process.wait()


def start():
    global process
    process = subprocess.Popen(['dotnet', str(dll), '--urls', base], cwd=project, env=env,
                               stdout=log, stderr=subprocess.STDOUT)
    deadline = time.monotonic() + 30
    while time.monotonic() < deadline:
        try:
            if Client().request('GET', '/health/ready')[0] == 200:
                return
        except (urllib.error.URLError, TimeoutError):
            pass
        if process.poll() is not None:
            break
        time.sleep(.2)
    log.seek(0)
    raise RuntimeError('API failed to become ready:\n' + log.read())


try:
    subprocess.run(['dotnet', str(dll), '--migrate', '--seed'], cwd=project, env=env,
                   stdout=log, stderr=subprocess.STDOUT, check=True)
    first_counts = sql('SELECT (SELECT count(*) FROM "AspNetUsers"), (SELECT count(*) FROM "Tickets"), (SELECT count(*) FROM "Teams");')
    subprocess.run(['dotnet', str(dll), '--migrate', '--seed'], cwd=project, env=env,
                   stdout=log, stderr=subprocess.STDOUT, check=True)
    check(first_counts == sql('SELECT (SELECT count(*) FROM "AspNetUsers"), (SELECT count(*) FROM "Tickets"), (SELECT count(*) FROM "Teams");'), 'migration + seed can run twice without duplicating data')
    start()
    anon = Client()
    check(anon.request('GET', '/tickets')[0] == 401, 'anonymous ticket access returns 401, not redirect')
    check(anon.request('POST', '/auth/login', {'email': 'alice@example.test', 'password': env['Seed__Password']})[0] == 400, 'login without CSRF rejected')
    anon.csrf()
    check(anon.request('POST', '/auth/login', {'email': 'alice@example.test', 'password': 'WrongPassword123'})[0] == 401, 'wrong password rejected')
    alice, bob, tech, billing, admin = [Client() for _ in range(5)]
    alice_user, headers = alice.login('alice@example.test')
    bob_user, _ = bob.login('bob@example.test')
    tech.login('tech@example.test'); billing.login('billing@example.test'); admin.login('admin@example.test')
    check('httponly' in headers.get('Set-Cookie', '').lower() and 'samesite=strict' in headers.get('Set-Cookie', '').lower(), 'session cookie is HttpOnly and SameSite=Strict')
    check(alice.request('GET', '/auth/me')[1]['roles'] == ['Customer'], 'session contains server-assigned customer role')
    marker = uuid.uuid4().hex
    payload = {'title': f'Kiểm thử {marker}', 'description': 'Yêu cầu kiểm thử tích hợp với database thật.', 'category': 'Technical', 'priority': 'High'}
    status, ticket, headers = alice.request('POST', '/tickets', payload)
    check(status == 201 and headers['Location'] == '/tickets/' + ticket['id'], 'create ticket returns 201 + Location')
    check(ticket['requesterId'] == alice_user['id'] and ticket['status'] == 'New' and ticket['teamId'] is None, 'requester taken from session; New ticket is not assigned prematurely')
    ticket_path = '/tickets/' + ticket['id']
    check(alice.request('GET', ticket_path)[1]['title'] == payload['title'], 'owner reads persisted detail')
    check(bob.request('GET', ticket_path)[0] == 404, 'other customer cannot read ticket')
    check(bob.request('GET', ticket_path + '/history')[0] == 404, 'other customer cannot read history')
    check(bob.request('GET', '/users/' + alice_user['id'] + '/tickets')[0] == 403, 'cannot enumerate another customer through user endpoint')
    check(tech.request('GET', ticket_path)[0] == 404, 'agent cannot read unassigned customer ticket')
    check(admin.request('GET', ticket_path)[0] == 200, 'admin reads ticket')
    check(alice.request('GET', ticket_path + '/history')[1][0]['action'] == 'Created', 'creation history is persisted')
    check(sql(f'''SELECT count(*) FROM "OutboxMessages" WHERE "Payload"->>'ticketId' = '{ticket['id']}' AND "PublishedAt" IS NULL;''') == '1', 'exactly one pending creation event stored (not yet published)')
    for client, expected in [(tech, '30000000-0000-0000-0000-000000000003'), (billing, '30000000-0000-0000-0000-000000000004')]:
        listing = client.request('GET', '/tickets')[1]
        check({t['id'] for t in listing['items']} == {expected}, 'agent list respects team membership')
    check(tech.request('GET', '/tickets/30000000-0000-0000-0000-000000000004')[0] == 404, 'agent cannot read another team ticket by ID')
    check(admin.request('GET', '/users/' + alice_user['id'] + '/tickets')[0] == 200, 'admin may use customer-specific list')
    filtered = alice.request('GET', '/tickets?search=' + marker + '&status=New&priority=High&pageSize=1')[1]
    check(filtered['total'] == 1 and filtered['items'][0]['id'] == ticket['id'], 'search, status, priority and pagination compose correctly')
    check(bob.request('GET', '/tickets?search=' + marker)[1]['total'] == 0, 'search counts do not leak other customer tickets')
    check(alice.request('GET', '/tickets?search=' + marker + '&page=2&pageSize=1')[1]['items'] == [], 'out-of-range page is empty')
    for query in ['page=0', 'pageSize=101', 'page=oops', 'status=Unknown', 'priority=99', 'category=Invalid']:
        check(alice.request('GET', '/tickets?' + query)[0] == 400, 'invalid filter rejected: ' + query)
    for change in [{'title': '  '}, {'description': 'short'}, {'category': 'Unknown'}, {'priority': '0'}, {'title': 'x' * 201}, {'description': 'x' * 5001}, {'requesterId': bob_user['id']}, {'status': 'Resolved'}]:
        check(alice.request('POST', '/tickets', payload | change)[0] == 400, 'invalid or overposted ticket field rejected: ' + next(iter(change)))
    check(alice.request('POST', '/tickets', payload, csrf=False)[0] == 400, 'authenticated mutation without CSRF rejected')
    check(tech.request('POST', '/tickets', payload)[0] == 403, 'staff cannot use customer-only create endpoint')
    fresh = Client(); fresh.csrf()
    email = marker + '@example.test'
    registration = {'email': email, 'password': 'LocalTest9!' + marker, 'displayName': 'Người kiểm thử'}
    check(fresh.request('POST', '/auth/register', registration | {'role': 'Admin'})[0] == 400, 'registration cannot overpost administrator role')
    check(fresh.request('POST', '/auth/register', registration | {'password': 'short'})[0] == 400, 'weak password rejected')
    status, registered, _ = fresh.request('POST', '/auth/register', registration)
    check(status == 201 and registered['role'] == 'Customer', 'public registration creates only Customer')
    check(fresh.request('POST', '/auth/register', registration | {'email': email.upper()})[0] in (400, 409), 'case-insensitive duplicate email rejected')
    fresh.login(email, registration['password'])
    check(sql(f'''SELECT CASE WHEN length("PasswordHash") > 40 AND "PasswordHash" <> '{registration['password']}' THEN 'hashed' ELSE 'bad' END FROM "AspNetUsers" WHERE "Id" = '{registered['id']}';''') == 'hashed', 'password is hashed in PostgreSQL')
    check(fresh.request('GET', ticket_path)[0] == 404, 'new account cannot read existing private ticket')

    # Force the last insert of creation to fail, then verify the whole transaction rolled back.
    sql('''CREATE OR REPLACE FUNCTION support_test_reject_outbox() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'Injected test failure'; END $$;
           CREATE TRIGGER support_test_reject_outbox BEFORE INSERT ON "OutboxMessages" FOR EACH ROW EXECUTE FUNCTION support_test_reject_outbox();''')
    before = sql('SELECT (SELECT count(*) FROM "Tickets"), (SELECT count(*) FROM "TicketHistory");')
    try:
        status, error, _ = alice.request('POST', '/tickets', payload | {'title': 'Atomic rollback ' + marker})
        check(status == 500 and error['code'] == 'server_error' and 'traceId' in error, 'database failure returns safe Problem Details with traceId')
        check(before == sql('SELECT (SELECT count(*) FROM "Tickets"), (SELECT count(*) FROM "TicketHistory");'), 'outbox failure rolls back ticket AND history')
    finally:
        sql('DROP TRIGGER IF EXISTS support_test_reject_outbox ON "OutboxMessages"; DROP FUNCTION IF EXISTS support_test_reject_outbox();')
    stop(); start()
    check(alice.request('GET', ticket_path)[1]['id'] == ticket['id'], 'ticket and authenticated session survive API restart')
    check(alice.request('POST', '/auth/logout', {})[0] == 204 and alice.request('GET', '/auth/me')[0] == 401, 'logout clears session')
    locked = Client(); locked.csrf()
    for _ in range(5):
        locked.request('POST', '/auth/login', {'email': email, 'password': 'WrongPassword123'})
    check(locked.request('POST', '/auth/login', {'email': email, 'password': registration['password']})[0] == 401, 'five failed logins lock the account, even with correct password afterwards')
    codes = []
    for _ in range(31):
        codes.append(locked.request('POST', '/auth/login', {'email': 'absent@example.test', 'password': 'WrongPassword123'})[0])
        if codes[-1] == 429:
            break
    check(429 in codes, 'authentication rate limit returns 429')
    print(f'PASS: {checks} acceptance checks; PostgreSQL persistence, access control and rollback verified.', flush=True)
except Exception:
    log.seek(0)
    # Application logs do not log credentials. Keep detailed evidence locally for diagnosis.
    target = ROOT / 'artifacts/integration-error.log'
    target.parent.mkdir(exist_ok=True)
    target.write_text(log.read())
    print('Failure details saved to ignored artifacts/integration-error.log')
    raise
finally:
    stop()
    log.close()
