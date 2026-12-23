// Menü, proje filtresi, pencereler, iletişim formu ve kaydırma hareketi
(() => {
  const $ = (s, r = document) => r.querySelector(s), $$ = (s, r = document) => [...r.querySelectorAll(s)];
  const text = JSON.parse(document.body.dataset.text);
  const calm = matchMedia('(prefers-reduced-motion: reduce)');

  function toast(message, bad) {
    const box = $('#toasts'), t = document.createElement('div');
    t.className = 'toast' + (bad ? ' bad' : ''); t.append(Object.assign(document.createElement('span'), { textContent: message }));
    box.replaceChildren(t);
    // Açık bir pencerenin üstünde de görünmesi için kutu yeniden en üst katmana alınır
    if (box.showPopover) { if (box.matches(':popover-open')) box.hidePopover(); box.showPopover(); }
    setTimeout(() => t.remove(), 4500);
  }
  async function copy(value) {
    try { await navigator.clipboard.writeText(value); toast(text.copied); } catch { toast(text.noCopy, true); }
  }

  // Parçalar görünür alana girince sırayla belirir (bir kez)
  let seen = null;
  function show(el, i = 0) {
    const delay = Math.min(i, 9) * 90;
    seen.unobserve(el); el.style.setProperty('--d', delay + 'ms'); el.classList.add('seen');
    setTimeout(() => { el.classList.remove('rv', 'seen'); el.style.removeProperty('--d'); }, 1000 + delay);
  }
  function reveal(els) {
    if (calm.matches || !('IntersectionObserver' in window)) return;
    seen ??= new IntersectionObserver((list) => {
      list.filter((e) => e.isIntersecting || e.boundingClientRect.bottom < 0).map((e) => e.target)
        .sort((a, b) => (a.compareDocumentPosition(b) & 4 ? -1 : 1)).forEach(show);
    }, { threshold: 0.12, rootMargin: '0px 0px -5% 0px' });
    els.forEach((el) => { el.classList.add('rv'); seen.observe(el); });
  }
  reveal($$('.band .head, .band h2, .proj, .time li, .skills>div, .edu>section, .two>div>*:not(h2), #contact')
    .filter((el) => !(el.matches('h2') && el.closest('.head'))));
  // Klavyeyle gelen odak, henüz belirmemiş bir parçada kalmasın
  document.addEventListener('focusin', (e) => { const el = e.target.closest('.rv:not(.seen)'); if (el) show(el); });
  // Yazdırırken gizli parça kalmasın
  addEventListener('beforeprint', () => $$('.rv').forEach((el) => el.classList.remove('rv')));

  const menu = $('#menu'), burger = $('.burger');
  const setMenu = (on) => { menu.classList.toggle('on', on); burger.setAttribute('aria-expanded', String(on)); };

  function filter(button) {
    $$('[data-cat]').forEach((b) => b.setAttribute('aria-pressed', String(b === button)));
    const cards = $$('.proj');
    cards.forEach((c) => { c.classList.remove('rv', 'seen'); c.hidden = button.dataset.cat && c.dataset.kind !== button.dataset.cat; });
    reveal(cards.filter((c) => !c.hidden));
  }

  document.addEventListener('click', (e) => {
    const el = e.target.closest('a,button');
    if (e.target.matches('dialog')) return e.target.close(); // pencerenin dışına tıklama
    if (!el) return;
    if (el === burger) return setMenu(!menu.classList.contains('on'));
    if (menu.contains(el)) setMenu(false);
    const d = el.dataset;
    if (el.matches('.langb') && location.hash) el.hash = location.hash;
    if (d.open) $('#' + d.open).showModal();
    if ('close' in d) el.closest('dialog').close();
    if ('cat' in d) filter(el);
    if (d.copy) copy(d.copy);
    if ('again' in d) { $('#sent').hidden = true; form.hidden = false; $('#c-name').focus(); }
    if ('still' in d) {
      const still = el.closest('.view').classList.toggle('still'), name = still ? text.play : text.stop;
      $('.i-stop', el).hidden = still; $('.i-play', el).hidden = !still;
      el.title = name; el.setAttribute('aria-label', name);
    }
  });
  document.addEventListener('keydown', (e) => { if (e.key === 'Escape' && menu.classList.contains('on')) { setMenu(false); burger.focus(); } });

  const form = $('#contact');

  // reCAPTCHA ancak ziyaretçi formu kullanmaya başlayınca yüklenir. Yalnızca siteyi gezenin bilgisi Google'a gitmez.
  const captcha = (() => {
    const area = $('#captcha');
    if (!area) return { token: () => '', reset() {}, missing: () => '' };
    const problem = $('.err', area), box = $('.box', area);
    let id = null, state = 'none';
    function load() {
      if (state !== 'none') return;
      state = 'loading'; problem.textContent = '';
      const script = document.createElement('script'), lang = document.documentElement.lang;
      window.captchaReady = () => {
        state = 'ready'; $('.hint', area).hidden = true;
        id = grecaptcha.render(box, {
          sitekey: area.dataset.key, size: box.clientWidth < 304 ? 'compact' : 'normal',
          callback: () => { problem.textContent = ''; }, 'error-callback': () => { problem.textContent = text.noCaptcha; },
        });
      };
      script.src = `https://www.recaptcha.net/recaptcha/api.js?onload=captchaReady&render=explicit&hl=${lang}`;
      script.onerror = () => { script.remove(); state = 'none'; problem.textContent = text.noCaptcha; };
      document.head.append(script);
    }
    for (const type of ['focusin', 'input']) form.addEventListener(type, (e) => { if (e.target.matches('input,textarea,button')) load(); });
    return {
      token: () => (id === null ? '' : grecaptcha.getResponse(id)),
      reset: () => { if (id !== null) grecaptcha.reset(id); }, // her yanıt bir kez kullanılır
      missing: () => { load(); return id === null && state === 'none' ? text.noCaptcha : text.robot; },
    };
  })();

  form?.addEventListener('submit', async (e) => {
    e.preventDefault();
    const fields = ['name', 'email', 'subject', 'body'], data = Object.fromEntries(new FormData(form)), errors = {};
    for (const k of fields) if (!data[k].trim()) errors[k] = text.required;
    if (!errors.email && !/^\S+@\S+\.\S{2,}$/.test(data.email.trim())) errors.email = text.badMail;
    if (!errors.body && data.body.trim().length < 20) errors.body = text.short;
    const captchaProblem = $('#c-captcha-e'), token = captcha.token();
    if (captchaProblem) captchaProblem.textContent = token ? '' : captcha.missing();
    if (showErrors(errors) || (captchaProblem && !token)) return;

    const button = $('[type=submit]', form), problem = $('.formerr', form);
    button.disabled = true; button.textContent = text.sending; problem.textContent = '';
    try {
      const response = await fetch('/api/contact', {
        method: 'POST', headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ ...data, captcha: token, language: document.documentElement.lang }),
      });
      if (response.ok) { form.reset(); form.hidden = true; $('#sent').hidden = false; $('#sent button').focus(); }
      else if (response.status === 400) {
        // Sunucunun alan adları büyük harfle başlar: Email -> email
        const { errors: list = {} } = await response.json();
        if (list.Captcha) captchaProblem.textContent = text.robot;
        else if (!showErrors(Object.fromEntries(Object.entries(list).map(([k, v]) => [k.toLowerCase(), v[0]])))) problem.textContent = text.fail;
      } else problem.textContent = response.status === 429 ? text.tooMany : text.fail;
    } catch { problem.textContent = text.fail; }
    captcha.reset();
    button.disabled = false; button.textContent = text.send;

    function showErrors(list) {
      for (const k of fields) { $(`#c-${k}-e`).textContent = list[k] || ''; $('#c-' + k).setAttribute('aria-invalid', String(!!list[k])); }
      const first = fields.find((k) => list[k]);
      if (first) $('#c-' + first).focus();
      return !!first;
    }
  });
})();
