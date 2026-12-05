/* staff.js – chấm công (P9), lịch làm việc (A16), chấm công của rạp (A17), kiểm tra mở và đóng rạp (A18).
   - form[data-api-form]: gửi bằng ui.api; lỗi theo ô hiện dưới ô, danh sách lý do (details.reasons) hiện trong [data-form-reasons];
     thành công thì máy chủ trả { url } ("reload" là tải lại trang).
   - Hộp thêm, sửa ca và hộp sửa, thêm lượt chấm công dùng chung một form, đổi action theo nút đã bấm. */
(function () {
  'use strict';
  const $ = (s, r = document) => r.querySelector(s);
  const $$ = (s, r = document) => Array.from(r.querySelectorAll(s));

  function showReasons(form, reasons) {
    const box = $('[data-form-reasons]', form);
    if (!box) return;
    const ul = $('ul', box);
    ul.replaceChildren(...(reasons || []).map((r) => { const li = document.createElement('li'); li.textContent = r; return li; }));
    box.hidden = !reasons || reasons.length === 0;
  }

  document.addEventListener('submit', async (e) => {
    const form = e.target.closest('form[data-api-form]');
    if (!form) return;
    e.preventDefault();
    if (form.dataset.sending) return;
    form.dataset.sending = '1';
    showReasons(form, null);
    try {
      const r = await ui.api(form.getAttribute('action'), { method: 'POST', body: new FormData(form), form, button: e.submitter || $('button[type=submit]', form), silent: true });
      if (!r || r.url === 'reload') location.reload(); else location.href = r.url;
    } catch (err) {
      // Form có khung lý do thì liệt kê ở đó; lỗi theo ô đã hiện dưới ô; lỗi khác báo bằng thông báo nổi
      if (err.details && Array.isArray(err.details.reasons) && $('[data-form-reasons]', form)) showReasons(form, err.details.reasons);
      else ui.toast.error(err.message);
    } finally {
      delete form.dataset.sending;
    }
  });

  const show = (modal) => bootstrap.Modal.getOrCreateInstance(modal).show();
  const set = (form, name, value) => { const el = form.querySelector(`[name="${name}"]`); if (el) { el.value = value ?? ''; el.dispatchEvent(new Event('change', { bubbles: true })); } };

  // ---------------------------------------------------------------- lịch làm việc (A16)
  const shiftModal = $('#shift-modal');
  document.addEventListener('click', async (e) => {
    const add = e.target.closest('[data-shift-new]');
    const edit = e.target.closest('[data-shift-edit]');
    const del = e.target.closest('[data-shift-delete]');
    if (!shiftModal && (add || edit)) return;
    if (add || edit) {
      const b = add || edit;
      if (edit && b.dataset.editable !== '1') { ui.toast.info('Ca này đã bắt đầu, đã qua hoặc đã có chấm công nên chỉ xem.'); return; }
      const form = $('form', shiftModal);
      form.reset();
      ui.clearFieldErrors(form);
      showReasons(form, null);
      set(form, 'id', edit ? b.dataset.shiftEdit : '');
      if (b.dataset.user) set(form, 'userId', b.dataset.user);
      if (b.dataset.position) set(form, 'position', b.dataset.position);
      set(form, 'date', b.dataset.date);
      set(form, 'startTime', b.dataset.start || '08:00');
      set(form, 'endTime', b.dataset.end || '16:00');
      $('[data-shift-title]', shiftModal).textContent = edit ? 'Sửa ca' : 'Thêm ca';
      $('[data-shift-delete]', shiftModal).hidden = !edit;
      show(shiftModal);
      return;
    }
    if (del) {
      const form = del.closest('form');
      const id = form.querySelector('[name="id"]').value;
      await new Promise((resolve) => { shiftModal.addEventListener('hidden.bs.modal', resolve, { once: true }); bootstrap.Modal.getOrCreateInstance(shiftModal).hide(); });
      const ok = await ui.confirm({ title: 'Xóa ca này?', message: 'Ca chưa bắt đầu và chưa có chấm công nên xóa được. Thao tác được ghi vào nhật ký.', confirmText: 'Xóa ca', cancelText: 'Không xóa', tone: 'danger' });
      if (!ok) return;
      try {
        const r = await ui.api(`/admin/work-shifts/${id}/delete`, { method: 'POST', body: {} });
        location.href = r.url;
      } catch { /* ui.api đã báo */ }
    }
  });

  // ---------------------------------------------------------------- chấm công của rạp (A17)
  const attModal = $('#attendance-modal');
  document.addEventListener('click', (e) => {
    const add = e.target.closest('[data-attendance-add]');
    const adj = e.target.closest('[data-adjust]');
    if (!attModal || !(add || adj)) return;
    const form = $('form', attModal);
    form.reset();
    ui.clearFieldErrors(form);
    const user = $('[data-attendance-user]', attModal);
    user.hidden = !!adj;
    $('select', user).disabled = !!adj;
    form.setAttribute('action', adj ? `/ops/attendance/${adj.dataset.adjust}/adjust` : '/ops/attendance/add');
    $('[data-attendance-title]', attModal).textContent = adj ? `Sửa chấm công · ${adj.dataset.name}` : 'Thêm lượt chấm công';
    set(form, 'clockInAt', adj ? adj.dataset.in : '');
    set(form, 'clockOutAt', adj ? adj.dataset.out : '');
    show(attModal);
  });

  // ---------------------------------------------------------------- kiểm tra mở, đóng rạp (A18)
  document.addEventListener('click', async (e) => {
    const b = e.target.closest('[data-checklist-complete]');
    if (!b) return;
    const ok = await ui.confirm({
      title: 'Hoàn tất kiểm tra?', message: 'Ghi tên bạn và giờ hoàn tất. Sau đó vẫn ghi thêm kết quả được nếu cần kiểm lại.',
      confirmText: 'Hoàn tất', cancelText: 'Để sau', tone: 'primary',
    });
    if (ok) $('form[data-checklist-complete-form]').requestSubmit();
  });
  // Bấm Không đạt thì đưa con trỏ vào ô ghi chú cùng dòng
  document.addEventListener('change', (e) => {
    if (e.target.matches('[data-checklist] input[type=radio][value=false]') && e.target.checked) e.target.closest('tr').querySelector('input[name$=".note"]')?.focus();
  });
})();
