'use strict';

/*
 * Giao diện demo phụ cho eFiling API (không thuộc công nghệ của dự án): HTML + JavaScript thuần, không build.
 * core.js: tiện ích, trạng thái, gọi API, nạp dữ liệu. Mọi dữ liệu từ API đều qua esc() trước khi đưa vào HTML.
 * Các file nạp theo thứ tự core.js → views.js → actions.js (xem index.html) và dùng chung biến toàn cục.
 */

/* ======================= tiện ích ======================= */

const $ = (selector, root = document) => root.querySelector(selector);

const esc = value => String(value ?? '').replace(/[&<>"']/g, c =>
  ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' })[c]);

// DateTime từ API có thể thiếu hậu tố "Z" dù là giờ UTC, nên bổ sung trước khi đổi sang giờ máy.
const fmtDate = value => {
  if (!value) return '—';
  const iso = /(Z|[+-]\d\d:\d\d)$/i.test(value) ? value : value + 'Z';
  return new Date(iso).toLocaleString('vi-VN');
};

const fmtMoney = amount => Number(amount).toLocaleString('vi-VN') + ' đ';

const STATUS_LABEL = {
  Draft: 'Nháp',
  PendingPayment: 'Chờ thanh toán',
  Paid: 'Đã thanh toán',
  UnderReview: 'Đang thẩm định',
  Approved: 'Đã cấp',
  Rejected: 'Từ chối',
  Pending: 'Chưa thanh toán'
};
const STEPS = ['Draft', 'PendingPayment', 'Paid', 'UnderReview', 'Approved'];
const ROLE_CLAIM_URI = 'http://schemas.microsoft.com/ws/2008/06/identity/claims/role';

const badge = status => `<span class="badge st-${esc(status)}">${esc(STATUS_LABEL[status] ?? status)}</span>`;

/* ======================= trạng thái ======================= */

const emptyForm = () => ({ trademarkName: '', description: '', niceClasses: '', applicantName: '', applicantAddress: '' });

const state = {
  token: sessionStorage.getItem('token'),
  tab: 'citizen',
  auth: { email: '', password: '', fullName: '', mode: 'login' },
  citizen: { status: '', page: 1, list: null, selected: null, payment: null, history: null, bankResult: null, form: emptyForm(), editingId: null },
  officer: { status: '', page: 1, list: null, selected: null, note: '', reason: '' },
  pub: { number: '', result: null, error: null, verify: null }
};

const apiBase = () => $('#apiBase').value.trim().replace(/\/+$/, '');

function parseJwt(token) {
  try {
    const payload = token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/');
    const bytes = Uint8Array.from(atob(payload), c => c.charCodeAt(0));
    return JSON.parse(new TextDecoder().decode(bytes));
  } catch {
    return null;
  }
}

function currentUser() {
  const claims = state.token && parseJwt(state.token);
  if (!claims) return null;
  return { email: claims.email, role: claims.role ?? claims[ROLE_CLAIM_URI] };
}

// Input được nối với state theo đường dẫn, ví dụ "citizen.form.trademarkName".
function setPath(path, value) {
  const keys = path.split('.');
  let target = state;
  for (const key of keys.slice(0, -1)) target = target[key];
  target[keys.at(-1)] = value;
}

function getPath(path) {
  return path.split('.').reduce((o, k) => o[k], state);
}

/* ======================= gọi API ======================= */

class ApiError extends Error {}

const logEntries = [];

function addLog(method, path, status) {
  logEntries.unshift({ time: new Date().toLocaleTimeString('vi-VN'), method, path, status });
  logEntries.length = Math.min(logEntries.length, 40);
}

function problemMessage(res, data) {
  if (res.status === 401) return 'Chưa đăng nhập hoặc phiên đã hết hạn.';
  if (res.status === 403) return 'Tài khoản không đủ quyền cho thao tác này.';
  if (data && typeof data === 'object') {
    // Lỗi validation tự động của ASP.NET: { errors: { Field: ["..."] } }
    if (data.errors) return Object.values(data.errors).flat().join(' ');
    if (data.detail) return data.detail;
    if (data.title) return data.title;
  }
  return `Lỗi ${res.status}`;
}

async function api(method, path, body) {
  const headers = {};
  if (state.token) headers.Authorization = 'Bearer ' + state.token;
  if (body !== undefined) headers['Content-Type'] = 'application/json';

  let res;
  try {
    res = await fetch(apiBase() + path, {
      method,
      headers,
      body: body === undefined ? undefined : JSON.stringify(body)
    });
  } catch {
    addLog(method, path, 'lỗi mạng');
    throw new ApiError('Không gọi được API. Kiểm tra API đang chạy, địa chỉ API ở góc trên, và API chạy ở môi trường Development (có bật CORS).');
  }

  addLog(method, path, res.status);
  if (res.status === 204) return null;

  const isJson = (res.headers.get('content-type') || '').includes('json');
  const data = isJson ? await res.json() : null;

  if (!res.ok) {
    if (res.status === 401 && state.token) {
      logout();
    }
    throw new ApiError(`${res.status}: ${problemMessage(res, data)}`);
  }
  return data;
}

/* ======================= thông báo ======================= */

let toastTimer;
function toast(message, kind = 'info') {
  const el = $('#toast');
  el.textContent = message;
  el.className = 'toast' + (kind === 'error' ? ' error' : '');
  el.hidden = false;
  clearTimeout(toastTimer);
  toastTimer = setTimeout(() => { el.hidden = true; }, kind === 'error' ? 7000 : 3000);
}

/* ======================= nạp dữ liệu ======================= */

async function loadCitizenList() {
  const c = state.citizen;
  const query = new URLSearchParams({ page: c.page, size: 5 });
  if (c.status) query.set('status', c.status);
  c.list = await api('GET', `/api/applications?${query}`);
}

async function selectApp(id, keepBankResult = false) {
  const c = state.citizen;
  c.selected = await api('GET', `/api/applications/${id}`);
  c.payment = null;
  c.history = null;
  if (!keepBankResult) c.bankResult = null;

  const jobs = [api('GET', `/api/applications/${id}/history`).then(h => { c.history = h; })];
  if (c.selected.status !== 'Draft') {
    jobs.push(api('GET', `/api/applications/${id}/payment`).then(p => { c.payment = p; }));
  }
  await Promise.all(jobs);
}

async function loadReviewList() {
  const o = state.officer;
  const query = new URLSearchParams({ page: o.page, size: 8 });
  if (o.status) query.set('status', o.status);
  o.list = await api('GET', `/api/review/applications?${query}`);
}

async function loadTab() {
  const user = currentUser();
  if (!user) return;
  if (state.tab === 'citizen' && user.role === 'Citizen') await loadCitizenList();
  if (state.tab === 'officer' && user.role === 'Officer') await loadReviewList();
}

function logout() {
  state.token = null;
  sessionStorage.removeItem('token');
  state.citizen = { ...state.citizen, list: null, selected: null, payment: null, history: null, bankResult: null, form: emptyForm(), editingId: null, page: 1, status: '' };
  state.officer = { ...state.officer, list: null, selected: null, note: '', reason: '', page: 1, status: '' };
}
