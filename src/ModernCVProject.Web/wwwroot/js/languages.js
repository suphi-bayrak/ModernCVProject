// Dil menüsü tarayıcının kendi açılır öğesidir. Burada yalnızca dışarı tıklayınca, odak çıkınca ve Escape ile kapanır.
(() => {
  const menu = document.querySelector('details.langs');
  document.addEventListener('click', (e) => { if (!menu.contains(e.target)) menu.open = false; });
  menu.addEventListener('focusout', (e) => { if (e.relatedTarget && !menu.contains(e.relatedTarget)) menu.open = false; });
  menu.addEventListener('keydown', (e) => {
    if (e.key !== 'Escape' || !menu.open) return;
    e.stopPropagation(); // telefonda önce dil listesi, sonra menü kapanır
    menu.open = false;
    menu.querySelector('summary').focus();
  });
})();
