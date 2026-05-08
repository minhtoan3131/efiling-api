'use strict';

/*
 * Giao diện demo phụ cho eFiling API (không thuộc công nghệ của dự án): HTML + JavaScript thuần, không build.
 * views.js: các hàm dựng HTML cho từng màn hình (chỉ đọc state, không gọi API).
 * Các file nạp theo thứ tự core.js → views.js → actions.js (xem index.html) và dùng chung biến toàn cục.
 */

/* ======================= giao diện ======================= */

function field(path, label, { type = 'text', area = false, placeholder = '' } = {}) {
  const value = esc(getPath(path));
  const control = area
    ? `<textarea data-bind="${path}" placeholder="${esc(placeholder)}">${value}</textarea>`
    : `<input type="${type}" data-bind="${path}" value="${value}" placeholder="${esc(placeholder)}">`;
  return `<label class="field">${esc(label)}${control}</label>`;
}

function statusSelect(path, changeAction) {
  const options = ['', 'Draft', 'PendingPayment', 'Paid', 'UnderReview', 'Approved', 'Rejected']
    .map(s => `<option value="${s}" ${getPath(path) === s ? 'selected' : ''}>${s ? esc(STATUS_LABEL[s]) : 'Tất cả trạng thái'}</option>`)
    .join('');
  return `<select data-bind="${path}" data-change="${changeAction}">${options}</select>`;
}

function stepper(status) {
  const index = status === 'Rejected' ? 4 : STEPS.indexOf(status);
  const items = STEPS.map((step, i) => {
    let label = STATUS_LABEL[step];
    let cls = i < index ? 'done' : i === index ? 'current' : '';
    if (i === 4 && status === 'Approved') cls = 'current approved';
    if (i === 4 && status === 'Rejected') { label = STATUS_LABEL.Rejected; cls = 'current rejected'; }
    return `<li class="${cls}"><span>${i + 1}</span>${esc(label)}</li>`;
  });
  return `<ol class="stepper">${items.join('')}</ol>`;
}

function appInfo(a) {
  return `
    <dl class="info">
      <dt>Số đơn</dt><dd>${a.applicationNumber ? `<strong>${esc(a.applicationNumber)}</strong>` : '<em>chưa có (đơn nháp)</em>'}</dd>
      <dt>Nhóm Nice</dt><dd>${esc(a.niceClasses)}</dd>
      <dt>Mô tả</dt><dd>${esc(a.description) || '—'}</dd>
      <dt>Chủ đơn</dt><dd>${esc(a.applicantName)}</dd>
      <dt>Địa chỉ</dt><dd>${esc(a.applicantAddress)}</dd>
      <dt>Tạo lúc</dt><dd>${fmtDate(a.createdAt)}</dd>
      <dt>Nộp lúc</dt><dd>${fmtDate(a.submittedAt)}</dd>
    </dl>`;
}

function pager(action, list) {
  if (!list || list.totalPages <= 1) return '';
  return `
    <div class="pager">
      <button class="btn small" data-action="${action}" data-delta="-1" ${list.page <= 1 ? 'disabled' : ''}>‹ Trước</button>
      Trang ${list.page}/${list.totalPages} · ${list.totalCount} đơn
      <button class="btn small" data-action="${action}" data-delta="1" ${list.page >= list.totalPages ? 'disabled' : ''}>Sau ›</button>
    </div>`;
}

function listTable(list, selectedId, pickAction) {
  if (!list) return '<p class="empty">Đang tải…</p>';
  if (!list.items.length) return '<p class="empty">Chưa có đơn nào.</p>';
  const rows = list.items.map(a => `
    <tr class="item ${a.id === selectedId ? 'selected' : ''}" data-action="${pickAction}" data-id="${a.id}">
      <td>${esc(a.applicationNumber) || '<em>nháp</em>'}</td>
      <td>${esc(a.trademarkName)}</td>
      <td>${badge(a.status)}</td>
    </tr>`).join('');
  return `<table class="list"><thead><tr><th>Số đơn</th><th>Nhãn hiệu</th><th>Trạng thái</th></tr></thead><tbody>${rows}</tbody></table>`;
}

/* ----- khung đăng nhập ----- */

function loginCard(roleHint) {
  const a = state.auth;
  const registering = a.mode === 'register';
  return `
    <div class="card narrow">
      <h2>${registering ? 'Đăng ký công dân' : 'Đăng nhập'} <small class="hint">(${esc(roleHint)})</small></h2>
      <form data-action="${registering ? 'register' : 'login'}">
        ${field('auth.email', 'Email', { type: 'email' })}
        ${field('auth.password', 'Mật khẩu (tối thiểu 8 ký tự)', { type: 'password' })}
        ${registering ? field('auth.fullName', 'Họ và tên') : ''}
        <div class="row">
          <button class="btn primary" type="submit">${registering ? 'Đăng ký' : 'Đăng nhập'}</button>
          <button class="btn" type="button" data-action="toggleAuthMode">${registering ? 'Đã có tài khoản' : 'Tạo tài khoản mới'}</button>
        </div>
      </form>
      <h3>Điền nhanh để demo</h3>
      <div class="row">
        <button class="btn" data-action="quickCitizen">Tạo công dân demo</button>
        <button class="btn" data-action="quickOfficer">Đăng nhập chuyên viên mẫu</button>
      </div>
      <p class="hint">Chuyên viên mẫu do API tự tạo ở môi trường Development (xem README của API).</p>
    </div>`;
}

function roleMismatch(user, expected) {
  return `
    <div class="card narrow">
      <p>Bạn đang đăng nhập bằng <strong>${esc(user.email)}</strong> (${esc(user.role)}).
         Tab này dành cho <strong>${esc(expected)}</strong>.</p>
      <button class="btn primary" data-action="logout">Đăng xuất</button>
    </div>`;
}

/* ----- tab công dân ----- */

function renderCitizen() {
  const user = currentUser();
  if (!user) return loginCard('công dân');
  if (user.role !== 'Citizen') return roleMismatch(user, 'công dân');

  const c = state.citizen;
  const editing = c.editingId !== null;

  const left = `
    <div class="card">
      <div class="row spread">
        <h2>Đơn của tôi</h2>
        ${statusSelect('citizen.status', 'citizenFilter')}
      </div>
      ${listTable(c.list, c.selected?.id, 'pickApp')}
      ${pager('citizenPage', c.list)}
    </div>
    <div class="card">
      <div class="row spread">
        <h2>${editing ? `Sửa đơn nháp #${c.editingId}` : 'Tạo đơn mới'}</h2>
        <button class="btn small" type="button" data-action="fillSample">Điền mẫu</button>
      </div>
      <form data-action="saveForm">
        ${field('citizen.form.trademarkName', 'Tên nhãn hiệu')}
        ${field('citizen.form.niceClasses', 'Nhóm Nice (1–45, cách nhau bằng dấu phẩy)', { placeholder: '30,43' })}
        ${field('citizen.form.description', 'Mô tả (không bắt buộc)', { area: true })}
        ${field('citizen.form.applicantName', 'Tên chủ đơn')}
        ${field('citizen.form.applicantAddress', 'Địa chỉ chủ đơn')}
        <div class="row">
          <button class="btn primary" type="submit">${editing ? 'Cập nhật' : 'Lưu nháp'}</button>
          ${editing ? '<button class="btn" type="button" data-action="cancelEdit">Hủy sửa</button>' : ''}
        </div>
        <p class="hint">Bỏ trống trường bắt buộc rồi bấm lưu để thấy API trả lỗi validation.</p>
      </form>
    </div>`;

  return `<div class="cols"><div>${left}</div><div>${citizenDetail()}</div></div>`;
}

function citizenDetail() {
  const c = state.citizen;
  const a = c.selected;
  if (!a) return '<div class="card"><p class="empty">Chọn một đơn ở bên trái, hoặc tạo đơn mới.</p></div>';

  const isDraft = a.status === 'Draft';
  const actionsRow = isDraft
    ? `<button class="btn ok" data-action="submitApp">Nộp đơn (cấp số đơn)</button>
       <button class="btn" data-action="editApp">Sửa</button>
       <button class="btn danger" data-action="deleteApp">Xóa</button>`
    : '';

  const publicLink = a.applicationNumber
    ? `<button class="btn" data-action="goPublic" data-number="${esc(a.applicationNumber)}">Xem trang tra cứu công khai</button>`
    : '';

  return `
    <div class="card">
      <div class="row spread">
        <div><span class="big">${esc(a.trademarkName)}</span> ${badge(a.status)}</div>
        <button class="btn small" data-action="refreshApp">Làm mới</button>
      </div>
      ${stepper(a.status)}
      ${appInfo(a)}
      <div class="row" style="margin-top:14px">${actionsRow}${publicLink}</div>
    </div>
    ${paymentCard()}
    ${historyCard()}`;
}

function paymentCard() {
  const c = state.citizen;
  const p = c.payment;
  if (!p) return '';

  const paid = p.status === 'Paid';
  const bank = c.bankResult
    ? `<div class="result-box ${c.bankResult === 'Confirmed' ? 'good' : ''}">
         Ngân hàng giả lập trả về: <strong>${esc(c.bankResult)}</strong>
         ${c.bankResult === 'AlreadyProcessed' ? ' – gọi lặp cùng một giao dịch nên không ghi nhận thêm.' : ' – đã ghi nhận thanh toán.'}
       </div>`
    : '';

  return `
    <div class="card">
      <div class="row spread"><h2>Thu phí</h2>${badge(p.status)}</div>
      <dl class="info">
        <dt>Số tiền</dt><dd><strong>${fmtMoney(p.amount)}</strong></dd>
        <dt>Mã thanh toán</dt><dd class="mono">${esc(p.paymentCode)}</dd>
        <dt>Thanh toán lúc</dt><dd>${fmtDate(p.paidAt)}</dd>
      </dl>
      <h3>Chuỗi VietQR</h3>
      <div class="qr mono">${esc(p.qrContent)}</div>
      <p class="hint">Dán chuỗi này vào công cụ tạo mã QR bất kỳ để xem mã. Demo này không dùng thư viện QR.</p>
      <div class="row" style="margin-top:10px">
        <button class="btn small" data-action="copyQr">Sao chép</button>
        <button class="btn ok" data-action="simulatePay">${paid ? 'Giả lập ngân hàng gọi lặp' : 'Giả lập ngân hàng báo đã thanh toán'}</button>
      </div>
      ${bank}
    </div>`;
}

function historyCard() {
  const h = state.citizen.history;
  if (!h) return '';
  const items = h.map(x => `
    <li>
      <div>${x.fromStatus ? badge(x.fromStatus) + ' → ' : ''}${badge(x.toStatus)}</div>
      ${x.note ? `<div>${esc(x.note)}</div>` : ''}
      <div class="when">${fmtDate(x.createdAt)}</div>
    </li>`).join('');
  return `<div class="card"><h2>Lịch sử trạng thái</h2><ul class="timeline">${items || '<li>Chưa có.</li>'}</ul></div>`;
}

/* ----- tab chuyên viên ----- */

function renderOfficer() {
  const user = currentUser();
  if (!user) return loginCard('chuyên viên');
  if (user.role !== 'Officer') return roleMismatch(user, 'chuyên viên');

  const o = state.officer;
  const left = `
    <div class="card">
      <div class="row spread">
        <h2>Hàng đợi thẩm định</h2>
        ${statusSelect('officer.status', 'officerFilter')}
      </div>
      ${listTable(o.list, o.selected?.id, 'pickReview')}
      ${pager('officerPage', o.list)}
    </div>`;

  return `<div class="cols"><div>${left}</div><div>${officerDetail()}</div></div>`;
}

function officerDetail() {
  const o = state.officer;
  const a = o.selected;
  if (!a) return '<div class="card"><p class="empty">Chọn một đơn trong hàng đợi.</p></div>';

  return `
    <div class="card">
      <div><span class="big">${esc(a.trademarkName)}</span> ${badge(a.status)}</div>
      ${stepper(a.status)}
      ${appInfo(a)}
    </div>
    <div class="card">
      <h2>Thẩm định</h2>
      <div class="row">
        <button class="btn primary" data-action="startReview">Bắt đầu thẩm định</button>
      </div>
      <h3>Cấp văn bằng</h3>
      <label class="field">Ghi chú (không bắt buộc)
        <input type="text" data-bind="officer.note" value="${esc(o.note)}">
      </label>
      <button class="btn ok" data-action="approve">Cấp (sinh PDF và ký số)</button>
      <h3>Từ chối</h3>
      <label class="field">Lý do (bắt buộc)
        <input type="text" data-bind="officer.reason" value="${esc(o.reason)}">
      </label>
      <button class="btn danger" data-action="reject">Từ chối đơn</button>
      <p class="hint">Các nút luôn bấm được. Thử bấm sai thứ tự (ví dụ cấp khi đơn chưa thanh toán) để thấy API trả 409.</p>
      ${a.status === 'Approved' && a.applicationNumber
        ? `<div class="row" style="margin-top:12px"><button class="btn" data-action="goPublic" data-number="${esc(a.applicationNumber)}">Xem tra cứu công khai và xác minh chữ ký</button></div>`
        : ''}
    </div>`;
}

/* ----- tab tra cứu công khai ----- */

function renderPublic() {
  const p = state.pub;
  const base = apiBase();

  let result = '';
  if (p.error) {
    result = `<div class="result-box bad">${esc(p.error)}</div>`;
  } else if (p.result) {
    const r = p.result;
    const number = encodeURIComponent(r.applicationNumber);
    result = `
      <div class="result-box">
        <div><span class="big">${esc(r.trademarkName)}</span> ${badge(r.status)}</div>
        <dl class="info" style="margin-top:10px">
          <dt>Số đơn</dt><dd><strong>${esc(r.applicationNumber)}</strong></dd>
          <dt>Nhóm Nice</dt><dd>${esc(r.niceClasses)}</dd>
          <dt>Nộp lúc</dt><dd>${fmtDate(r.submittedAt)}</dd>
          <dt>Số quyết định</dt><dd>${esc(r.decisionNumber) || '—'}</dd>
          <dt>Ký lúc</dt><dd>${fmtDate(r.decisionSignedAt)}</dd>
        </dl>
        ${r.decisionNumber ? `
          <div class="row" style="margin-top:12px">
            <a class="btn" href="${esc(base)}/api/public/decisions/${number}/pdf" target="_blank" rel="noopener">Tải PDF quyết định</a>
            <button class="btn primary" data-action="verify">Xác minh chữ ký</button>
          </div>` : ''}
      </div>`;
  }

  let verify = '';
  if (p.verify) {
    const v = p.verify;
    verify = `
      <div class="result-box ${v.valid ? 'good' : 'bad'}">
        <div><span class="badge st-${v.valid ? 'valid' : 'invalid'}">${v.valid ? 'Chữ ký hợp lệ' : 'Chữ ký KHÔNG hợp lệ'}</span> ${esc(v.message)}</div>
        <dl class="info" style="margin-top:10px">
          <dt>SHA-256 của PDF</dt><dd class="mono">${esc(v.fileHash)}</dd>
          <dt>Chứng thư</dt><dd>${esc(v.certificateSubject)}</dd>
          <dt>Thumbprint</dt><dd class="mono">${esc(v.certificateThumbprint)}</dd>
          <dt>Ký lúc</dt><dd>${fmtDate(v.signedAt)}</dd>
        </dl>
      </div>`;
  }

  return `
    <div class="card narrow" style="max-width:640px">
      <h2>Tra cứu đơn theo số đơn <small class="hint">(không cần đăng nhập)</small></h2>
      <form data-action="lookup" class="row">
        <input class="inline-input" style="flex:1" data-bind="pub.number" value="${esc(p.number)}" placeholder="Ví dụ 4-2026-00001">
        <button class="btn primary" type="submit">Tra cứu</button>
      </form>
      ${result}
      ${verify}
    </div>`;
}

/* ----- vẽ lại toàn bộ ----- */

function render() {
  const user = currentUser();

  $('#session').innerHTML = user
    ? `<span>${esc(user.email)} · <strong>${esc(user.role)}</strong></span><button class="btn small" data-action="logout">Đăng xuất</button>`
    : '<span>Chưa đăng nhập</span>';

  const tabs = [['citizen', 'Công dân'], ['officer', 'Chuyên viên'], ['public', 'Tra cứu công khai']];
  $('#tabs').innerHTML = tabs
    .map(([id, label]) => `<button class="${state.tab === id ? 'active' : ''}" data-action="switchTab" data-tab="${id}">${label}</button>`)
    .join('');

  $('#app').innerHTML = { citizen: renderCitizen, officer: renderOfficer, public: renderPublic }[state.tab]();

  $('#log').innerHTML = logEntries.map(e => {
    const cls = typeof e.status === 'number' ? 's' + String(e.status)[0] : 'net';
    return `<li class="${cls}">${esc(e.time)}  ${esc(e.method)} ${esc(e.path)} → ${esc(e.status)}</li>`;
  }).join('');
}
