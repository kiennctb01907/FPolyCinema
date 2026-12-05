/* movie.js – chi tiết phim C2: nút "Nhắc tôi" của phim sắp chiếu (SPEC 3.15-11, UI C2-10). Bấm để bật hoặc tắt nhắc khi phim mở bán. */
(function () {
  'use strict';
  const btn = document.querySelector('[data-remind-url]');
  if (!btn) return;
  btn.addEventListener('click', async () => {
    try {
      const d = await ui.api(btn.dataset.remindUrl, { method: 'POST', body: {}, button: btn });
      btn.dataset.reminded = d.reminded ? '1' : '0';
      btn.setAttribute('aria-pressed', d.reminded ? 'true' : 'false');
      btn.querySelector('[data-remind-label]').textContent = d.reminded ? 'Đã bật nhắc' : 'Nhắc tôi';
      const icon = btn.querySelector('.bi');
      icon.classList.toggle('bi-bell-fill', d.reminded);
      icon.classList.toggle('bi-bell', !d.reminded);
      ui.toast.success(d.reminded ? 'Đã bật nhắc. Bạn sẽ nhận thông báo và email khi phim mở bán vé.' : 'Đã tắt nhắc phim này.');
    } catch { /* ui.api đã báo lỗi */ }
  });
})();
