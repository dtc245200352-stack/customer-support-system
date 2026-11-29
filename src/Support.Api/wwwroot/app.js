const state = document.getElementById('api-state');
const retry = document.getElementById('retry');
async function checkApi() {
  retry.disabled = true;
  state.textContent = 'Đang kiểm tra…';
  try {
    const response = await fetch('/api/project', { signal: AbortSignal.timeout(5000) });
    if (!response.ok) throw new Error('API unavailable');
    const project = await response.json();
    state.textContent = `Đã kết nối · ${project.milestone}`;
  } catch {
    state.textContent = 'Chưa kết nối được API. Hãy kiểm tra server và thử lại.';
  } finally {
    retry.disabled = false;
  }
}
retry.addEventListener('click', checkApi);
checkApi();
