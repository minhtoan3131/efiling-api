'use strict';

/*
 * Giao diện demo phụ cho eFiling API (không thuộc công nghệ của dự án): HTML + JavaScript thuần, không build.
 * actions.js: các hành động của người dùng (gọi API, cập nhật state) và gắn sự kiện.
 * Các file nạp theo thứ tự core.js → views.js → actions.js (xem index.html) và dùng chung biến toàn cục.
 */

/* ======================= hành động ======================= */

const actions = {
  /* ----- đăng nhập ----- */
  async login() {
    const { email, password } = state.auth;
    const token = await api('POST', '/api/auth/login', { email, password });
    state.token = token.accessToken;
    sessionStorage.setItem('token', state.token);
    state.auth.password = '';
    state.tab = currentUser()?.role === 'Officer' ? 'officer' : 'citizen';
    toast('Đăng nhập thành công');
    await loadTab();
  },

  async register() {
    const { email, password, fullName } = state.auth;
    await api('POST', '/api/auth/register', { email, password, fullName });
    toast('Đã tạo tài khoản, đang đăng nhập…');
    await actions.login();
  },

  async quickCitizen() {
    state.auth = { email: `demo${Date.now().toString(36)}@example.com`, password: 'MatKhau123', fullName: 'Nguyễn Thị Mai', mode: 'login' };
    await actions.register();
  },

  async quickOfficer() {
    // Tài khoản chuyên viên mẫu do DevDataSeeder tạo ở môi trường Development.
    state.auth = { email: 'officer@example.com', password: 'MatKhauChuyenVien1', fullName: '', mode: 'login' };
    await actions.login();
  },

  toggleAuthMode() {
    state.auth.mode = state.auth.mode === 'login' ? 'register' : 'login';
  },

  logout() {
    logout();
  },

  async switchTab(el) {
    state.tab = el.dataset.tab;
    await loadTab();
  },

  /* ----- công dân ----- */
  async citizenFilter() {
    state.citizen.page = 1;
    await loadCitizenList();
  },

  async citizenPage(el) {
    state.citizen.page += Number(el.dataset.delta);
    await loadCitizenList();
  },

  async pickApp(el) {
    await selectApp(el.dataset.id);
  },

  async refreshApp() {
    const c = state.citizen;
    await loadCitizenList();
    await selectApp(c.selected.id, true);
  },

  fillSample() {
    state.citizen.form = {
      trademarkName: 'Sen Vàng',
      description: 'Hình bông sen màu vàng trên nền xanh',
      niceClasses: '30,43',
      applicantName: 'Nguyễn Thị Mai',
      applicantAddress: 'Cầu Giấy, Hà Nội'
    };
  },

  async saveForm() {
    const c = state.citizen;
    const f = c.form;
    const body = {
      trademarkName: f.trademarkName,
      description: f.description || null,
      niceClasses: f.niceClasses,
      applicantName: f.applicantName,
      applicantAddress: f.applicantAddress
    };

    let id = c.editingId;
    if (id) {
      await api('PUT', `/api/applications/${id}`, body);
      toast('Đã cập nhật đơn nháp');
    } else {
      id = (await api('POST', '/api/applications', body)).id;
      toast('Đã lưu đơn nháp');
    }
    c.form = emptyForm();
    c.editingId = null;
    await loadCitizenList();
    await selectApp(id);
  },

  editApp() {
    const c = state.citizen;
    const a = c.selected;
    c.editingId = a.id;
    c.form = {
      trademarkName: a.trademarkName,
      description: a.description ?? '',
      niceClasses: a.niceClasses,
      applicantName: a.applicantName,
      applicantAddress: a.applicantAddress
    };
  },

  cancelEdit() {
    state.citizen.form = emptyForm();
    state.citizen.editingId = null;
  },

  async deleteApp() {
    const c = state.citizen;
    if (!confirm('Xóa đơn nháp này?')) return;
    await api('DELETE', `/api/applications/${c.selected.id}`);
    c.selected = null;
    toast('Đã xóa đơn nháp');
    await loadCitizenList();
  },

  async submitApp() {
    const c = state.citizen;
    const submitted = await api('POST', `/api/applications/${c.selected.id}/submit`);
    toast(`Đã nộp đơn, số đơn ${submitted.applicationNumber}`);
    await loadCitizenList();
    await selectApp(submitted.id);
  },

  async simulatePay() {
    const c = state.citizen;
    // Gọi lần đầu: Confirmed. Gọi lại với cùng mã giao dịch mặc định: AlreadyProcessed.
    const result = await api('POST', `/api/dev/bank-simulator/${c.selected.id}/pay`, {});
    c.bankResult = result.result;
    await loadCitizenList();
    await selectApp(c.selected.id, true);
  },

  async copyQr() {
    await navigator.clipboard.writeText(state.citizen.payment.qrContent);
    toast('Đã sao chép chuỗi QR');
  },

  async goPublic(el) {
    state.pub = { number: el.dataset.number, result: null, error: null, verify: null };
    state.tab = 'public';
    await actions.lookup();
  },

  /* ----- chuyên viên ----- */
  async officerFilter() {
    state.officer.page = 1;
    await loadReviewList();
  },

  async officerPage(el) {
    state.officer.page += Number(el.dataset.delta);
    await loadReviewList();
  },

  pickReview(el) {
    const o = state.officer;
    o.selected = o.list.items.find(a => String(a.id) === el.dataset.id) ?? null;
  },

  async startReview() {
    const o = state.officer;
    o.selected = await api('POST', `/api/review/applications/${o.selected.id}/start`);
    toast('Đã bắt đầu thẩm định');
    await loadReviewList();
  },

  async approve() {
    const o = state.officer;
    o.selected = await api('POST', `/api/review/applications/${o.selected.id}/approve`, { note: o.note || null });
    o.note = '';
    toast('Đã cấp văn bằng, quyết định đã được ký số');
    await loadReviewList();
  },

  async reject() {
    const o = state.officer;
    o.selected = await api('POST', `/api/review/applications/${o.selected.id}/reject`, { reason: o.reason });
    o.reason = '';
    toast('Đã từ chối đơn');
    await loadReviewList();
  },

  /* ----- tra cứu công khai ----- */
  async lookup() {
    const p = state.pub;
    p.result = null;
    p.verify = null;
    p.error = null;
    const number = p.number.trim();
    if (!number) return;
    try {
      p.result = await api('GET', `/api/public/applications/${encodeURIComponent(number)}`);
    } catch (err) {
      p.error = err.message;
    }
  },

  async verify() {
    const p = state.pub;
    try {
      p.verify = await api('GET', `/api/public/decisions/${encodeURIComponent(p.result.applicationNumber)}/verify`);
    } catch (err) {
      p.verify = null;
      toast(err.message, 'error');
    }
  }
};

/* ======================= gắn sự kiện ======================= */

async function run(task) {
  try {
    await task();
  } catch (err) {
    toast(err.message, 'error');
  }
  render();
}

document.addEventListener('click', event => {
  const el = event.target.closest('[data-action]');
  if (!el || el.tagName === 'FORM' || el.tagName === 'SELECT') return;
  if (el.tagName === 'A') return;
  event.preventDefault();
  run(() => actions[el.dataset.action](el));
});

document.addEventListener('submit', event => {
  const form = event.target.closest('form[data-action]');
  if (!form) return;
  event.preventDefault();
  run(() => actions[form.dataset.action](form));
});

document.addEventListener('input', event => {
  const path = event.target.dataset.bind;
  if (path) setPath(path, event.target.value);
});

document.addEventListener('change', event => {
  const action = event.target.dataset.change;
  if (action) run(() => actions[action](event.target));
});

$('#apiBase').value = localStorage.getItem('apiBase') || $('#apiBase').value;
$('#apiBase').addEventListener('change', event => {
  localStorage.setItem('apiBase', event.target.value.trim());
  run(loadTab);
});

run(loadTab);
