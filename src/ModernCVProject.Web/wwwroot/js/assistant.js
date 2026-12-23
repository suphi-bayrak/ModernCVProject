// AI Career Assistant: düğme, sohbet penceresi ve mesaj akışı. Metinler ve hazır sorular sayfadan (_Assistant.cshtml), yanıtlar sunucudan gelir.
(() => {
  const data = document.getElementById('assistant').dataset;
  const LIMIT = 500, FIRST = 4;
  const lang = document.documentElement.lang, t = { ...JSON.parse(data.text), asks: JSON.parse(data.asks) };
  const phone = matchMedia('(max-width: 700px)');

  const ICON = { x: 'M6 6l12 12M18 6L6 18', again: 'M5 12a7 7 0 107-7c-2.500 0-4.500 1.200-6 3M5.500 4v4.500H10', send: 'M5 12h14M13 6l6 6-6 6', go: 'M5 12h14M13 6l6 6-6 6' };
  const icon = (n, c = '') => `<svg class="ic ${c}" viewBox="0 0 24 24" aria-hidden="true"><path d="${ICON[n]}"/></svg>`;
  // Konuşma balonunun içinde sitenin dağı, zirvesinde bayrak yerine yapay zekâ parıltısı
  const face = (bubble, hill, spark) => `<svg class="face" viewBox="0 0 36 36" aria-hidden="true"><path fill="${bubble}" d="M8 4h20a6 6 0 016 6v12a6 6 0 01-6 6H16l-7 6v-6H8a6 6 0 01-6-6V10a6 6 0 016-6z"/><path fill="${hill}" d="M6 24l9.500-12 4.500 5.500 2.500-2.500L30 24z"/><path class="spark" fill="${spark}" d="M25 5.500c.6 3 1.500 3.900 4.500 4.500-3 .6-3.900 1.500-4.500 4.500-.6-3-1.500-3.900-4.500-4.500 3-.6 3.900-1.500 4.500-4.500z"/></svg>`;
  const el = (tag, cls, html = '') => { const n = document.createElement(tag); if (cls) n.className = cls; n.innerHTML = html; return n; }; // yalnızca sabit HTML için

  // Arapça satırdaki C#, .NET gibi parçalar yön işaretleri arasına alınır (sunucudaki Bidi.cs ile aynı kural)
  const bidi = (s) => (lang === 'ar' ? s.replace(/\.?[A-Za-z\u00C0-\u024F](?:[A-Za-z0-9\u00C0-\u024F#+&/.’' -]*[A-Za-z0-9\u00C0-\u024F#+])?|\d[\d.,]*\+/g, '\u2066$&\u2069') : s);
  // Yanıt metni: boş satır paragraf, "- " liste, **kalın**. Metin hiçbir zaman HTML olarak işlenmez.
  function rich(box, text) {
    const inline = (n, s) => s.split('**').forEach((part, i) => { if (part) n.append(i % 2 ? Object.assign(document.createElement('b'), { textContent: bidi(part) }) : bidi(part)); });
    let list = null;
    for (const line of text.split('\n')) {
      if (line.startsWith('- ')) { if (!list) box.append(list = document.createElement('ul')); const li = document.createElement('li'); inline(li, line.slice(2)); list.append(li); }
      else { list = null; if (line.trim()) { const p = document.createElement('p'); inline(p, line); box.append(p); } }
    }
    return box;
  }

  const button = el('button', 'ask-ai', `<span class="say"><span></span></span>${face('#264b3a', '#8bb69e', '#ceec9b')}${icon('x', 'x')}`);
  button.type = 'button'; button.setAttribute('aria-expanded', 'false'); button.setAttribute('aria-controls', 'chat');
  button.querySelector('.say span').textContent = t.open; button.setAttribute('aria-label', t.open);

  const chat = el('dialog', 'chat', `
    <div class="chat-top">
      <svg class="hills" viewBox="0 0 230 74" preserveAspectRatio="xMaxYMax slice" aria-hidden="true"><path fill="#467a60" d="M0 74C40 60 66 40 92 30c30 12 54 30 80 44zM120 74c30-20 60-44 84-54 12 5 20 12 26 18v36z"/><path fill="#5a8f74" d="M60 74c34-16 52-32 68-48l12-14 14 18 10 8c18 16 38 28 60 36z"/><path stroke="#264b3a" stroke-width="1.600" stroke-linecap="round" d="M140 12V2"/><path fill="#ceec9b" d="M141 2c4-2 7 2 12 0v7c-5 2-8-2-12 0z"/></svg>
      ${face('#264b3a', '#8bb69e', '#ceec9b')}
      <div><h2 id="chat-h" tabindex="-1" autofocus>AI Career Assistant</h2><p></p></div>
      <button class="ib" type="button" data-chat="restart">${icon('again')}</button>
      <button class="ib" type="button" data-chat="close">${icon('x')}</button>
    </div>
    <div class="log" role="log" tabindex="0"></div>
    <form class="write" novalidate>
      <div class="line"><textarea id="chat-q" rows="1" enterkeyhint="send" autocomplete="off"></textarea><button class="ib send" type="submit" disabled>${icon('send')}</button></div>
      <p class="small"><span></span> <a></a><span class="count" aria-live="polite"></span></p>
    </form>`);
  chat.id = 'chat'; chat.setAttribute('aria-labelledby', 'chat-h');
  const $ = (s) => chat.querySelector(s);
  const log = $('.log'), field = $('#chat-q'), send = $('.send'), count = $('.count');
  $('.chat-top p').textContent = bidi(t.about); $('.small span').textContent = t.small; log.setAttribute('aria-label', t.log);
  Object.assign($('.small a'), { href: data.privacy, textContent: t.privacy });
  field.placeholder = t.hint; field.setAttribute('aria-label', t.field); send.setAttribute('aria-label', t.send);
  for (const [k, v] of [['restart', t.restart], ['close', t.close]]) { const b = $(`[data-chat=${k}]`); b.title = v; b.setAttribute('aria-label', v); }
  document.body.append(chat, button);

  // Sohbet yalnızca bu sekmede saklanır. Sayfa değişince sürer, sekme kapanınca silinir.
  const KEY = 'chat-' + lang;
  const store = { get(k) { try { return JSON.parse(sessionStorage.getItem(k)); } catch { return null; } }, set(k, v) { try { sessionStorage.setItem(k, JSON.stringify(v)); } catch { /* saklanamazsa sohbet sayfayla biter */ } } };
  let talk = store.get(KEY) ?? []; // [{ q, a: { text, see, write, state } }]
  let busy = false, turn = 0;

  const add = (node, isNew) => { if (isNew) node.classList.add('new'); log.append(node); return node; };
  function mine(q, isNew) { const m = el('div', 'msg me-says'); m.dir = 'auto'; m.textContent = bidi(q); return add(m, isNew); }
  function theirs(a, q, isNew) {
    const m = rich(el('div', 'msg ai'), a.text);
    if (a.see?.length) {
      const row = el('div', 'from');
      for (const id of a.see) { const b = el('button', 'link', icon('go')); b.type = 'button'; b.dataset.see = id; b.prepend(bidi(t[id])); row.append(b); }
      m.append(row);
    }
    if (a.write) { const b = el('button', 'btn main'); b.type = 'button'; b.dataset.write = q; b.textContent = t.write; m.append(b); }
    return add(m, isNew);
  }
  function suggest(isNew) {
    log.querySelector('.asks')?.remove();
    const left = t.asks.filter((q) => !talk.some((x) => x.q === q));
    if (!left.length) return;
    const box = el('div', 'asks'), first = !talk.length;
    if (!first) { const p = el('p'); p.textContent = t.next; box.append(p); }
    const chip = (q) => { const b = el('button'); b.type = 'button'; b.dataset.ask = q; b.textContent = bidi(q); return b; };
    const shown = first ? FIRST : 2;
    box.append(...left.slice(0, shown).map(chip));
    if (left.length > shown) {
      const more = el('button', 'more'); more.type = 'button'; more.textContent = t.more;
      more.onclick = () => { const rest = left.slice(shown).map(chip); more.replaceWith(...rest); rest[0].focus({ preventScroll: true }); if (first) return; log.scrollTo({ top: log.scrollHeight, behavior: 'smooth' }); };
      box.append(more);
    }
    add(box, isNew);
  }
  function draw() {
    log.replaceChildren(); rich(add(el('div', 'msg ai')), t.hello);
    for (const x of talk) { mine(x.q); theirs(x.a, x.q); }
    suggest(); log.scrollTop = talk.length ? log.scrollHeight : 0;
  }

  // state: sunucunun şifrelediği sohbet geçmişi, sonraki soruyla geri gider
  async function request(q) {
    let r;
    try { r = await fetch('/api/assistant/ask', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ question: q, language: lang, state: talk.at(-1)?.a.state }), signal: AbortSignal.timeout(60000) }); } catch { throw new Error('network'); }
    if (r.ok) return r.json();
    const { limitReached } = await r.json().catch(() => ({}));
    throw new Error(r.status === 429 ? 'limit' : limitReached ? 'full' : 'network');
  }

  async function ask(q, again) {
    q = q.trim();
    if (!q || busy || q.length > LIMIT) return;
    busy = true; check(); const mineTurn = ++turn;
    log.querySelectorAll('.asks,.note,.msg.bad').forEach((n) => n.remove());
    const question = again ? [...log.querySelectorAll('.me-says')].at(-1) : mine(q, true);
    const think = add(el('div', 'think', '<svg viewBox="0 0 58 26" aria-hidden="true"><path d="M3 23L17 9L25 16L38 3L55 23" fill="none" stroke="#8bb69e" stroke-width="3" stroke-linecap="round" stroke-linejoin="round"/><circle class="orb2" r="4.500" fill="#264b3a"/></svg><span></span>'), true);
    think.lastChild.textContent = t.think;
    log.scrollTo({ top: log.scrollHeight, behavior: 'smooth' });
    let a = null, problem = '';
    try { a = await request(q); } catch (e) { problem = t[e.message] ? e.message : 'network'; }
    if (mineTurn !== turn) return; // bu arada sohbet yeniden başlatıldı
    think.remove(); busy = false; check();
    if (a) { talk.push({ q, a }); store.set(KEY, talk); theirs(a, q, true); suggest(true); }
    else {
      const m = el('div', 'msg ai bad'); m.setAttribute('role', 'alert'); const p = el('p'); p.textContent = t[problem]; m.append(p);
      if (problem === 'network') { const b = el('button', 'btn'); b.type = 'button'; b.textContent = t.retry; b.onclick = () => ask(q, true); m.append(b); }
      if (problem === 'full') { const b = el('button', 'btn main'); b.type = 'button'; b.dataset.write = q; b.textContent = t.write; m.append(b); }
      add(m, true);
    }
    // Uzun yanıtta okuma sorudan başlasın
    log.scrollTo({ top: question.offsetTop - 12, behavior: 'smooth' });
  }

  function restart() {
    const old = talk, waiting = busy;
    if (!old.length && !waiting && !log.querySelector('.bad')) { draw(); return field.focus(); }
    turn++; busy = false; talk = []; store.set(KEY, talk); draw(); check();
    if (old.length) {
      const n = el('div', 'note'), s = el('span'), b = el('button', 'link'); s.textContent = t.cleared; b.type = 'button'; b.textContent = t.undo;
      b.onclick = () => { talk = old; store.set(KEY, talk); draw(); field.focus(); };
      n.append(s, b); log.prepend(n); n.setAttribute('role', 'status');
    }
    if (!phone.matches) field.focus();
  }

  function check() {
    const n = field.value.length;
    send.disabled = busy || !field.value.trim() || n > LIMIT;
    count.textContent = n > LIMIT - 100 ? `${n}/${LIMIT}` : ''; count.classList.toggle('over', n > LIMIT);
    $('.small span').textContent = n > LIMIT ? t.long.replace('{0}', LIMIT) : t.small;
    field.dir = field.value ? 'auto' : ''; field.style.height = 'auto'; field.style.height = field.scrollHeight + 2 + 'px';
  }

  function open(on, quiet) {
    if (on === chat.open) return;
    if (on) {
      if (phone.matches) chat.showModal(); else chat.show();
      if (!log.childElementCount) draw(); if (!phone.matches && !quiet) field.focus();
      check(); if (talk.length) log.scrollTop = log.scrollHeight;
    } else { chat.close(); sync(); button.focus({ preventScroll: true }); }
  }
  chat.addEventListener('close', () => sync()); // telefonda geri tuşu da kapatabilir
  const sync = () => { button.setAttribute('aria-expanded', String(chat.open)); button.setAttribute('aria-label', chat.open ? t.close : t.open); button.classList.remove('hello'); store.set('chat-open', chat.open); };
  // Telefonda klavye açılınca yazma alanı görünür kalsın
  const fit = () => { chat.style.setProperty('--seen', visualViewport.height + 'px'); if (phone.matches) chat.style.top = visualViewport.offsetTop + 'px'; else chat.style.removeProperty('top'); };
  if (window.visualViewport) { fit(); visualViewport.addEventListener('resize', fit); visualViewport.addEventListener('scroll', fit); }
  phone.addEventListener('change', () => { if (chat.open) { chat.close(); open(true, true); sync(); } });

  button.addEventListener('click', () => { open(!chat.open); sync(); });
  chat.addEventListener('keydown', (e) => { if (e.key === 'Escape' && !e.isComposing) { e.preventDefault(); open(false); } });
  field.addEventListener('input', check);
  field.addEventListener('keydown', (e) => { if (e.key === 'Enter' && !e.shiftKey && !e.isComposing) { e.preventDefault(); submit(); } });
  $('form').addEventListener('submit', (e) => { e.preventDefault(); submit(); });
  function submit() { if (send.disabled) return; const q = field.value; field.value = ''; check(); ask(q); }
  // Yanıtsız soru iletişim formuna taşınır. Ziyaretçinin forma yazdığı metnin üzerine yazılmaz.
  function write(q) {
    open(false);
    const form = document.getElementById('contact'), area = document.getElementById('iletisim');
    if (!area) { store.set('chat-draft', q); return go('iletisim'); }
    if (form?.hidden) document.querySelector('#sent [data-again]').click(); // önceki mesajın "ulaştı" ekranı
    if (form) {
      const { subject, body } = form.elements;
      if (!body.value.trim()) { body.value = t.draft + q; if (!subject.value.trim()) subject.value = t.subject; }
      form.elements.name.focus({ preventScroll: true });
    }
    (form && phone.matches ? form : area).scrollIntoView();
  }
  const go = (id) => { location.href = data.home + '#' + id; };
  chat.addEventListener('click', (e) => {
    const b = e.target.closest('button'); if (!b) return;
    if (b.dataset.chat === 'close') open(false);
    if (b.dataset.chat === 'restart') restart();
    if (b.dataset.ask) { ask(b.dataset.ask); if (!phone.matches) field.focus(); }
    if ('write' in b.dataset) write(b.dataset.write);
    if (b.dataset.see) {
      const target = document.getElementById(b.dataset.see);
      if (phone.matches || b.dataset.see === 'iletisim') open(false);
      if (target) target.scrollIntoView(); else go(b.dataset.see);
    }
  });

  // Masaüstünde ilk bakışta ne işe yaradığı okunsun, kaydırınca düğme küçülsün
  if (!phone.matches && !store.get('chat-met')) {
    button.classList.add('hello');
    addEventListener('scroll', () => { button.classList.remove('hello'); store.set('chat-met', true); }, { once: true, passive: true });
  }
  if (store.get('chat-open') && !phone.matches) { open(true, true); sync(); button.blur(); }

  const draft = store.get('chat-draft'); // başka sayfadan "Mesaj gönder" ile gelindi
  if (draft && document.getElementById('iletisim')) { store.set('chat-draft', null); addEventListener('load', () => setTimeout(() => write(draft))); }
})();
