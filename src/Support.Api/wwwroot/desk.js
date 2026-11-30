const byId = (id) => document.getElementById(id);
const statusLabel = { New: 'Mới tiếp nhận', Assigned: 'Đã phân công', InProgress: 'Đang xử lý', Resolved: 'Đã giải quyết' };
const priorityLabel = { Low: 'Thấp', Normal: 'Bình thường', High: 'Cao', Urgent: 'Khẩn cấp' };
const roleLabel = { Customer: 'Khách hàng', Agent: 'Nhân viên hỗ trợ', Admin: 'Quản trị viên' };
let csrfToken;
let user;
let page = 1;
let generation = 0;
let listRequest = 0;
let detailRequest = 0;

function notice(message = '', error = false) {
  byId('notice').textContent = message;
  byId('notice').classList.toggle('error', error);
}

function signedOut() {
  user = null; csrfToken = null; generation++; listRequest++; detailRequest++;
  byId('workspace').hidden = true;
  byId('auth-panel').hidden = false;
  byId('ticket-list').replaceChildren();
  byId('history').replaceChildren();
  for (const id of ['account-name', 'account-role', 'detail-title', 'detail-meta', 'detail-description', 'list-state', 'page-label']) byId(id).textContent = '';
  byId('detail-panel').hidden = true;
  byId('create-form').reset();
  byId('filters').reset();
}

async function api(path, method = 'GET', body) {
  if (method !== 'GET' && !csrfToken) csrfToken = (await api('/auth/csrf')).token;
  const response = await fetch(path, {
    method, credentials: 'same-origin', signal: AbortSignal.timeout(15000),
    headers: { 'Content-Type': 'application/json', ...(method === 'GET' ? {} : { 'X-CSRF-TOKEN': csrfToken }) },
    body: body === undefined ? undefined : JSON.stringify(body)
  });
  const result = response.status === 204 ? null : await response.json();
  if (!response.ok) {
    if (response.status === 401 && user) signedOut();
    if (result.code === 'invalid_csrf') csrfToken = null;
    const details = result.errors ? Object.values(result.errors).flat().join(' ') : '';
    throw new Error(details || result.title || 'Không thể thực hiện yêu cầu. Hãy thử lại.');
  }
  return result;
}

function formValues(form) { return Object.fromEntries(new FormData(form)); }

function submit(id, action) {
  byId(id).addEventListener('submit', async (event) => {
    event.preventDefault();
    const form = event.currentTarget;
    const button = form.querySelector('button[type="submit"]');
    button.disabled = true; notice();
    try { await action(form); }
    catch (error) { notice(error.message, true); }
    finally { button.disabled = false; }
  });
}

async function signedIn(account) {
  user = account; page = 1; generation++;
  csrfToken = null;
  byId('auth-panel').hidden = true;
  byId('workspace').hidden = false;
  byId('account-name').textContent = account.displayName;
  byId('account-role').textContent = account.roles.map(role => roleLabel[role] || role).join(' · ');
  byId('create-panel').hidden = !account.roles.includes('Customer');
  await loadTickets();
}

async function loadTickets() {
  const request = ++listRequest;
  const currentGeneration = generation;
  const query = new URLSearchParams({ page, pageSize: 5 });
  for (const [key, value] of Object.entries(formValues(byId('filters')))) if (value.trim()) query.set(key, value.trim());
  byId('list-state').textContent = 'Đang tải yêu cầu…';
  byId('previous').disabled = true; byId('next').disabled = true;
  try {
    const result = await api('/tickets?' + query);
    if (request !== listRequest || currentGeneration !== generation) return;
    byId('ticket-list').replaceChildren();
    byId('list-state').textContent = result.total ? `${result.total} yêu cầu phù hợp` : 'Chưa có yêu cầu phù hợp. Bạn có thể tạo yêu cầu mới hoặc thay đổi bộ lọc.';
    for (const ticket of result.items) {
      const button = document.createElement('button'); button.type = 'button'; button.className = 'ticket-row';
      const title = document.createElement('strong'); title.textContent = ticket.title;
      const meta = document.createElement('small');
      meta.textContent = `${statusLabel[ticket.status]} · Ưu tiên ${priorityLabel[ticket.priority]} · ${new Date(ticket.createdAt).toLocaleString('vi-VN')}`;
      button.append(title, meta);
      button.addEventListener('click', () => showDetail(ticket.id).catch(error => notice(error.message, true)));
      byId('ticket-list').append(button);
    }
    byId('page-label').textContent = `Trang ${page} / ${Math.max(1, Math.ceil(result.total / 5))}`;
    byId('previous').disabled = page <= 1; byId('next').disabled = page * 5 >= result.total;
  } catch (error) {
    if (currentGeneration === generation && request === listRequest) {
      byId('ticket-list').replaceChildren();
      byId('list-state').textContent = 'Không tải được danh sách. Bấm Áp dụng để thử lại.';
      byId('page-label').textContent = '';
    }
    throw error;
  }
}

async function showDetail(id) {
  const request = ++detailRequest;
  const currentGeneration = generation;
  const [ticket, history] = await Promise.all([api(`/tickets/${id}`), api(`/tickets/${id}/history`)]);
  if (currentGeneration !== generation || request !== detailRequest) return;
  byId('detail-title').textContent = ticket.title;
  byId('detail-meta').textContent = `${ticket.code} · ${statusLabel[ticket.status]} · Ưu tiên ${priorityLabel[ticket.priority]}`;
  byId('detail-description').textContent = ticket.description;
  byId('history').replaceChildren();
  for (const item of history) {
    const line = document.createElement('li');
    line.textContent = `${new Date(item.occurredAt).toLocaleString('vi-VN')} — ${item.action === 'Created' ? 'Đã tiếp nhận yêu cầu' : item.action === 'DemoSnapshot' ? 'Dữ liệu mẫu' : item.action} · ${statusLabel[item.newStatus]}`;
    byId('history').append(line);
  }
  byId('detail-panel').hidden = false;
  byId('detail-panel').focus();
}

submit('login-form', async (form) => {
  const account = await api('/auth/login', 'POST', formValues(form));
  form.reset(); await signedIn(account); notice('Đăng nhập thành công.');
});
submit('register-form', async (form) => {
  const account = await api('/auth/register', 'POST', formValues(form));
  form.reset(); byId('login-form').elements.email.value = account.email;
  notice('Đã tạo tài khoản. Hãy đăng nhập để gửi yêu cầu.');
});
submit('create-form', async (form) => {
  const ticket = await api('/tickets', 'POST', formValues(form));
  form.reset(); byId('filters').reset(); page = 1;
  notice('Đã tiếp nhận yêu cầu của bạn.');
  await loadTickets(); await showDetail(ticket.id);
});
submit('filters', async () => { page = 1; await loadTickets(); });
byId('previous').addEventListener('click', () => { page--; loadTickets().catch(error => notice(error.message, true)); });
byId('next').addEventListener('click', () => { page++; loadTickets().catch(error => notice(error.message, true)); });
byId('logout').addEventListener('click', async () => {
  byId('logout').disabled = true;
  try { await api('/auth/logout', 'POST', {}); signedOut(); notice('Đã đăng xuất.'); }
  catch (error) { notice(error.message, true); }
  finally { byId('logout').disabled = false; }
});

(async () => {
  try {
    const response = await fetch('/auth/me', { credentials: 'same-origin', signal: AbortSignal.timeout(10000) });
    if (response.ok) await signedIn(await response.json());
    else if (response.status !== 401) notice('Chưa kiểm tra được phiên đăng nhập. Hãy thử đăng nhập lại.', true);
  } catch { notice('Chưa kết nối được server. Kiểm tra kết nối và tải lại trang.', true); }
})();
