// Blazor'ın kendi başına yapamadığı tarayıcı işleri: pencere, odak, bildirim katmanı ve yeniden bağlanma
window.adminUi = (() => {
  const origins = [];
  document.addEventListener('mousedown', (e) => {
    // Pencerenin dışına tıklama, Esc ile aynı yoldan kapatır
    if (e.target instanceof HTMLDialogElement && e.target.id !== 'components-reconnect-modal') {
      const r = e.target.getBoundingClientRect();
      const inside = e.clientX >= r.left && e.clientX <= r.right && e.clientY >= r.top && e.clientY <= r.bottom;
      if (!inside) e.target.dispatchEvent(new Event('cancel', { cancelable: true }));
    }
  });

  return {
    openModal(dialog) {
      if (!dialog?.isConnected || dialog.open) return;
      if (!dialog.dataset.opened) { dialog.dataset.opened = '1'; origins.push(document.activeElement); }
      dialog.showModal();
      dialog.querySelector('.body input:not([disabled]), .body textarea:not([disabled])')?.focus();
    },
    restoreFocus() { const el = origins.pop(); if (el?.isConnected) el.focus(); },
    focusInvalid() { document.querySelector('[aria-invalid="true"]')?.focus(); },
    focus(id) { document.getElementById(id)?.focus(); },
    showToasts(on) {
      // Açık bir pencerenin üstünde de görünmesi için kutu yeniden en üst katmana alınır
      const box = document.getElementById('toasts');
      if (!box?.showPopover) return;
      if (box.matches(':popover-open')) box.hidePopover();
      if (on) box.showPopover();
    },
    submit(id) { document.getElementById(id).submit(); },
  };
})();

(() => {
  const dialog = document.getElementById('components-reconnect-modal');
  const retryWhenVisible = () => { if (document.visibilityState === 'visible') retry(); };
  async function retry() {
    document.removeEventListener('visibilitychange', retryWhenVisible);
    try { if (!(await Blazor.reconnect())) location.reload(); } catch { document.addEventListener('visibilitychange', retryWhenVisible); }
  }
  dialog.addEventListener('components-reconnect-state-changed', (e) => {
    const { state } = e.detail;
    if (state === 'show') { if (!dialog.open) dialog.showModal(); }
    else if (state === 'hide') dialog.close();
    else if (state === 'failed') document.addEventListener('visibilitychange', retryWhenVisible);
    else if (state === 'rejected') location.reload();
  });
  document.getElementById('reconnect-retry').addEventListener('click', retry);
})();
