/* Zapatería — main.js (vanilla JS, asılılıq yoxdur)
   Mətn və məlumatlar HTML-dədir; bu fayl yalnız davranışı idarə edir.
   Hər blok öz data-* atributunu axtarır, səhifədə yoxdursa heç nə etmir. */
(function () {
  'use strict';

  const $ = (sel, root = document) => root.querySelector(sel);
  const $$ = (sel, root = document) => Array.from(root.querySelectorAll(sel));
  const on = (el, type, fn, opts) => el && el.addEventListener(type, fn, opts);
  const lockScroll = (locked) => { document.body.style.overflow = locked ? 'hidden' : ''; };
  // Açıq panelin içində Tab: fokus paneldən çıxıb arxadakı səhifəyə keçməsin
  const trapTab = (panel, e) => {
    const items = $$('a[href], button, input:not([type="hidden"]), select', panel).filter((el) => el.offsetParent);
    const first = items[0];
    const last = items[items.length - 1];
    if (e.shiftKey && document.activeElement === first) { e.preventDefault(); last.focus(); }
    if (!e.shiftKey && document.activeElement === last) { e.preventDefault(); first.focus(); }
  };

  /* ───────── fetch: formanı səhifəni yeniləmədən göndərmək ─────────
     Forma məlumatı (antiforgery token daxil) FormData ilə göndərilir.
     "X-Requested-With: fetch" başlığını görən controller redirect əvəzinə JSON qaytarır.
     Cavab JSON deyilsə (şəbəkə xətası, token vaxtı bitib və s.) xəta atılır —
     çağıran tərəf onda formanı adi qaydada göndərir (form.submit()). */
  const postForm = async (form) => {
    const res = await fetch(form.action, {
      method: 'POST',
      body: new FormData(form),
      headers: { 'X-Requested-With': 'fetch', Accept: 'application/json' },
      credentials: 'same-origin',
    });
    return res.json();
  };

  // Header-dəki səbət sayğacı
  const setCartCount = (n) => {
    $$('[data-cart-count]').forEach((el) => {
      el.textContent = n > 99 ? '99+' : n;
      el.hidden = !n;
    });
    $$('[data-cart-link]').forEach((a) => a.setAttribute('aria-label', `Səbət (${n})`));
  };

  /* ───────── Şəkil tapılmadıqda placeholder ───────── */
  const placeholder = new URL('../images/placeholder-shoe.svg', document.currentScript.src).href;
  const usePlaceholder = (img) => {
    if (img.src !== placeholder) img.src = placeholder;
  };
  document.addEventListener('error', (e) => e.target.tagName === 'IMG' && usePlaceholder(e.target), true);
  $$('img').forEach((img) => img.complete && img.getAttribute('src') && !img.naturalWidth && usePlaceholder(img));

  /* ───────── Header: sürüşdürəndə alt xətt ───────── */
  const header = $('[data-header]');
  if (header) {
    const onScroll = () => header.toggleAttribute('data-scrolled', window.scrollY > 8);
    onScroll();
    on(window, 'scroll', onScroll, { passive: true });
  }

  /* ───────── Mobil menyu ───────── */
  const menu = $('[data-menu]');
  const menuBtn = $('[data-menu-open]');
  const setMenu = (open) => {
    if (!menu || menu.hasAttribute('data-open') === open) return;
    menu.toggleAttribute('data-open', open);
    menu.inert = !open;
    menuBtn.setAttribute('aria-expanded', open);
    lockScroll(open);
    (open ? $('button[data-menu-close]', menu) : menuBtn).focus();
  };
  on(menuBtn, 'click', () => setMenu(true));
  $$('[data-menu-close]').forEach((el) => on(el, 'click', () => setMenu(false)));
  if (menu) $$('a', menu).forEach((a) => on(a, 'click', () => setMenu(false)));

  /* ───────── Axtarış paneli ───────── */
  const searchPanel = $('[data-search-panel]');
  const searchBtn = $('[data-search-toggle]');
  const setSearch = (open) => {
    if (!searchPanel) return;
    searchPanel.hidden = !open;
    searchBtn.setAttribute('aria-expanded', open);
    (open ? $('input[name="q"]', searchPanel) : searchBtn).focus();
  };
  on(searchBtn, 'click', () => setSearch(searchPanel.hidden));
  on($('[data-search-close]'), 'click', () => setSearch(false));

  /* ───────── Kataloq: mobil filtr paneli ─────────
     Filtrləmə adi GET forması ilədir; JS yalnız paneli açıb-bağlayır. */
  const filterPanel = $('[data-filter-panel]');
  const filterBtn = $('[data-filter-open]');
  const setFilter = (open) => {
    if (!filterPanel || filterPanel.hasAttribute('data-open') === open) return;
    filterPanel.toggleAttribute('data-open', open);
    filterBtn.setAttribute('aria-expanded', open);
    lockScroll(open);
    (open ? $('button[data-filter-close]', filterPanel) : filterBtn).focus();
  };
  on(filterBtn, 'click', () => setFilter(true));
  $$('[data-filter-close]').forEach((el) => on(el, 'click', () => setFilter(false)));

  // Sıralama dəyişəndə formanı göndər
  $$('[data-auto-submit]').forEach((el) => on(el, 'change', () => el.form.requestSubmit()));

  // Ekran böyüyəndə (telefonu çevirəndə) mobil panellər bağlansın, yoxsa səhifənin sürüşməsi kilidli qalır
  on(matchMedia('(min-width: 64rem)'), 'change', (e) => {
    if (!e.matches) return;
    setMenu(false);
    setFilter(false);
  });

  on(document, 'keydown', (e) => {
    if (e.key === 'Tab') {
      const panel = [menu, filterPanel].find((el) => el && el.hasAttribute('data-open'));
      if (panel) trapTab(panel, e);
    }
    if (e.key !== 'Escape') return;
    setMenu(false);
    setFilter(false);
    if (searchPanel && !searchPanel.hidden) setSearch(false);
  });

  /* ───────── Hero slayder ───────── */
  $$('[data-slider]').forEach((slider) => {
    const slides = $$('[data-slide]', slider);
    const dotsBox = $('[data-slider-dots]', slider);
    if (!slides.length) return;
    let current = 0;
    let timer;

    const dots = slides.map((_, i) => {
      const b = document.createElement('button');
      b.type = 'button';
      b.className = 'hero-dot';
      b.setAttribute('aria-label', `Slayd ${i + 1}`);
      on(b, 'click', () => { go(i); start(); });
      dotsBox.append(b);
      return b;
    });
    const go = (i) => {
      current = (i + slides.length) % slides.length;
      slides.forEach((s, k) => s.toggleAttribute('data-active', k === current));
      dots.forEach((d, k) => d.setAttribute('aria-current', k === current));
    };
    const stop = () => clearInterval(timer);
    const inUse = () => (matchMedia('(hover: hover)').matches && slider.matches(':hover')) || $(':focus-visible', slider);
    const start = () => {
      stop();
      if (slides.length > 1 && !inUse() && !matchMedia('(prefers-reduced-motion: reduce)').matches) {
        timer = setInterval(() => go(current + 1), 7000);
      }
    };

    on($('[data-slider-prev]', slider), 'click', () => { go(current - 1); start(); });
    on($('[data-slider-next]', slider), 'click', () => { go(current + 1); start(); });
    on(slider, 'mouseenter', stop);
    on(slider, 'mouseleave', start);
    on(slider, 'focusin', stop);
    on(slider, 'focusout', () => setTimeout(start));
    // Mobil: barmaqla sürüşdürmə
    let startX = 0;
    let startY = 0;
    on(slider, 'touchstart', (e) => { startX = e.touches[0].clientX; startY = e.touches[0].clientY; }, { passive: true });
    on(slider, 'touchend', (e) => {
      const dx = e.changedTouches[0].clientX - startX;
      const dy = e.changedTouches[0].clientY - startY;
      if (Math.abs(dx) > 50 && Math.abs(dx) > Math.abs(dy)) { go(current + (dx < 0 ? 1 : -1)); start(); }
    }, { passive: true });

    if (slides.length < 2) dotsBox.parentElement.hidden = true;
    go(0);
    slider.setAttribute('data-ready', '');
    start();
  });

  /* ───────── Məhsul qalereyası ───────── */
  $$('[data-gallery]').forEach((gallery) => {
    const images = $$('[data-gallery-image]', gallery);
    const thumbs = $$('[data-gallery-thumb]', gallery);
    let current = 0;
    const show = (i) => {
      current = (i + images.length) % images.length;
      images.forEach((img, k) => {
        img.classList.toggle('opacity-100', k === current);
        img.classList.toggle('opacity-0', k !== current);
        img.setAttribute('aria-hidden', k !== current);
      });
      thumbs.forEach((t, k) => t.setAttribute('aria-current', k === current));
    };
    thumbs.forEach((t, i) => on(t, 'click', () => show(i)));
    on(gallery, 'keydown', (e) => {
      if (e.key === 'ArrowRight') show(current + 1);
      if (e.key === 'ArrowLeft') show(current - 1);
    });
    show(0);
  });

  /* ───────── Modal (<dialog>) ───────── */
  $$('[data-modal-open]').forEach((btn) => on(btn, 'click', () => document.getElementById(btn.dataset.modalOpen).showModal()));
  $$('dialog').forEach((dialog) => {
    on(dialog, 'click', (e) => e.target === dialog && dialog.close());
    $$('[data-modal-close]', dialog).forEach((b) => on(b, 'click', () => dialog.close()));
  });

  /* ───────── WhatsApp ─────────
     Nömrə: <body data-whatsapp="994554423293"> */
  const whatsappUrl = (text) => `https://wa.me/${document.body.dataset.whatsapp}?text=${encodeURIComponent(text)}`;

  // Məhsul kartı: "WhatsApp ilə soruş"
  $$('[data-whatsapp-ask]').forEach((a) => {
    const url = new URL(a.dataset.url, location.href).href;
    a.href = whatsappUrl(`Salam! Bu məhsul haqqında məlumat almaq istəyirəm:\n${a.dataset.name}\n${url}`);
  });

  /* ───────── Məhsul səhifəsi: rəng, ölçü, say, sifariş ───────── */
  const form = $('[data-order-form]');
  if (form) {
    const MAX_QTY = Number(form.elements.quantity.dataset.max) || 10; // serverdəki CartService.MaxQuantity
    const qty = form.elements.quantity;
    const message = $('[data-order-message]', form);
    const orderBtn = $('[data-whatsapp-order]', form);
    const picked = (name) => $(`input[name="${name}"]:checked`, form);
    const sizeInput = (value) => $(`input[name="size"][value="${CSS.escape(value)}"]`, form);

    // Rəng/ölçü seçimi yoxlaması: məhsulda rəng yoxdursa rəng tələb olunmur
    const hasColors = () => $$('input[name="color"]', form).length > 0;
    const hasSizes = () => $$('input[name="size"]', form).length > 0;
    // ok=true: yaşıl mesaj + "Səbətə bax" linki; ok=false: qırmızı xəta mətni
    const setMessage = (text, ok = false) => {
      message.textContent = text;
      message.classList.toggle('text-sale', !ok);
      message.classList.toggle('text-emerald-700', ok);
      if (ok && text) {
        const link = document.createElement('a');
        link.href = ($('[data-cart-link]') || {}).href || '/cart';
        link.className = 'underline underline-offset-4';
        link.textContent = 'Səbətə bax';
        message.append(' · ', link);
      }
    };
    const checkChoice = () => {
      setMessage('');
      const d = orderBtn ? orderBtn.dataset : {};
      if (hasSizes() && !picked('size')) { message.textContent = d.msgSize || 'Zəhmət olmasa ölçü seçin'; return false; }
      if (hasColors() && !picked('color')) { message.textContent = d.msgColor || 'Zəhmət olmasa rəng seçin'; return false; }
      message.textContent = '';
      return true;
    };
    // "Səbətə əlavə et": seçim yoxdursa forma göndərilmir (server də yoxlayır).
    // Seçim düzgündürsə məhsul fetch ilə əlavə olunur, səhifə yenilənmir.
    const addBtn = $('[data-add-to-cart]', form);
    on(form, 'submit', async (e) => {
      e.preventDefault();
      if (!checkChoice() || addBtn.disabled) return;
      addBtn.disabled = true;
      addBtn.setAttribute('aria-busy', 'true');
      try {
        const data = await postForm(form);
        setMessage(data.message || '', data.ok);
        if (typeof data.count === 'number') setCartCount(data.count);
      } catch {
        form.submit(); // fetch alınmadısa (şəbəkə, vaxtı keçmiş token) adi göndərmə
      } finally {
        addBtn.disabled = false;
        addBtn.removeAttribute('aria-busy');
      }
    });

    $$('input[name="color"]', form).forEach((input) => on(input, 'change', () => {
      $('[data-color-label]', form).textContent = input.dataset.name || input.value;
      message.textContent = '';
    }));
    $$('input[name="size"]', form).forEach((input) => on(input, 'change', () => {
      message.textContent = '';
    }));
    const pickSize = (value) => {
      const input = sizeInput(value);
      if (!input || input.disabled) return false;
      input.checked = true;
      input.dispatchEvent(new Event('change'));
      return true;
    };

    // Kartdakı ölçüyə klik: product-details.html?id=1&size=42
    const preset = new URLSearchParams(location.search).get('size');
    if (preset) pickSize(preset);

    // Say −/+ (1-dən MAX_QTY-yə qədər)
    $$('[data-qty]', form).forEach((btn) => on(btn, 'click', () => {
      qty.value = Math.min(MAX_QTY, Math.max(1, Number(qty.value) + Number(btn.dataset.qty)));
    }));

    // WhatsApp ilə sifariş
    on(orderBtn, 'click', () => {
      if (!checkChoice()) return;
      const size = picked('size');
      const color = picked('color');
      const d = orderBtn.dataset;
      const text = [
        'Salam! Bu məhsulu sifariş etmək istəyirəm:',
        `Məhsul: ${d.name}`,
        `Brend: ${d.brand}`,
        `Kod: ${d.sku}`,
        size ? `Ölçü: ${size.value}` : '',
        color ? `Rəng: ${color.dataset.name || color.value}` : '',
        `Say: ${qty.value}`,
        `Qiymət: ${d.price} ₼`,
        `Link: ${location.href}`,
      ].filter(Boolean).join('\n');
      window.open(whatsappUrl(text), '_blank', 'noopener');
    });
  }

  /* ───────── Səbət səhifəsi: say dəyişmə və silmə (fetch) ─────────
     Əməliyyatdan sonra /cart yenidən fetch ilə alınır və yalnız [data-cart-page] hissəsi dəyişdirilir —
     məbləğlər, çatdırılma və xəbərdarlıqlar serverdəki eyni Razor şablonundan gəlir. */
  const cartPage = $('[data-cart-page]');
  if (cartPage) {
    let busy = false;
    const refreshCart = async (form) => {
      if (busy) return;
      busy = true;
      const focusId = document.activeElement && document.activeElement.id;
      cartPage.setAttribute('aria-busy', 'true');
      cartPage.style.opacity = '.6';
      try {
        const data = await postForm(form);
        if (typeof data.count === 'number') setCartCount(data.count);
        const html = await (await fetch(location.href, { credentials: 'same-origin' })).text();
        const fresh = new DOMParser().parseFromString(html, 'text/html').querySelector('[data-cart-page]');
        if (!fresh) { location.reload(); return; }
        cartPage.replaceChildren(...fresh.childNodes);
        const focusEl = focusId && document.getElementById(focusId);
        if (focusEl) focusEl.focus();
      } catch {
        form.submit();
      } finally {
        busy = false;
        cartPage.removeAttribute('aria-busy');
        cartPage.style.opacity = '';
      }
    };
    // Hadisələr cartPage-ə bağlanır (delegation): içindəki HTML dəyişəndə də işləməyə davam edir
    on(cartPage, 'submit', (e) => {
      const f = e.target.closest('[data-cart-form]');
      if (!f) return;
      e.preventDefault();
      refreshCart(f);
    });
    on(cartPage, 'change', (e) => {
      if (e.target.matches('[data-cart-qty]')) refreshCart(e.target.form);
    });
  }

  /* ───────── İstək siyahısı ─────────
     Yalnız məhsul id-ləri saxlanılır: localStorage + "wishlist" cookie ("1-4-7").
     MVC-də controller cookie-ni oxuyub wishlist səhifəsini çap edə bilər. */
  const WISH_KEY = 'wishlist';
  const readWish = () => {
    try { return localStorage.getItem(WISH_KEY); } catch { return null; }
  };
  // Yalnız rəqəm id-lər, ən çox 100 (server də bu qədər oxuyur)
  const getWish = () => (readWish() || '').split('-').filter((id) => /^\d{1,9}$/.test(id)).slice(0, 100);
  const renderWish = () => {
    const ids = getWish();
    $$('[data-wishlist-count]').forEach((el) => {
      el.textContent = ids.length > 99 ? '99+' : ids.length;
      el.hidden = !ids.length;
    });
    $$('[data-wishlist-toggle]').forEach((b) => b.setAttribute('aria-pressed', ids.includes(b.dataset.id)));
    const list = $('[data-wishlist-list]');
    if (list) {
      const items = $$('[data-wishlist-item]', list);
      items.forEach((li) => { li.hidden = !ids.includes(li.dataset.id); });
      list.hidden = !items.some((li) => !li.hidden);
      $('[data-wishlist-empty]').hidden = !list.hidden;
    }
  };
  const saveWish = (ids) => {
    const value = ids.slice(0, 100).join('-');
    const secure = location.protocol === 'https:' ? '; secure' : '';
    try { localStorage.setItem(WISH_KEY, value); } catch { /* gizli rejim */ }
    document.cookie = `${WISH_KEY}=${value}; path=/; max-age=31536000; samesite=lax${secure}`;
    renderWish();
  };
  const toggleWish = (id) => {
    const ids = getWish();
    saveWish(ids.includes(id) ? ids.filter((x) => x !== id) : [id, ...ids]);
  };
  $$('[data-wishlist-toggle]').forEach((b) => on(b, 'click', () => toggleWish(b.dataset.id)));
  $$('[data-wishlist-remove]').forEach((b) => on(b, 'click', () => toggleWish(b.closest('[data-wishlist-item]').dataset.id)));
  on(window, 'pageshow', (e) => e.persisted && renderWish());
  renderWish();

  /* ───────── FAQ: faq.html#slug həmin sualı açır ───────── */
  const openFaq = () => {
    let id;
    try { id = decodeURIComponent(location.hash.slice(1)); } catch { return; }
    const item = id && document.getElementById(id);
    if (!item || item.tagName !== 'DETAILS') return;
    item.open = true;
    // Sual yapışqan header-in altında qalmasın (brauzerin öz #keçidi də bu boşluğa riayət edir)
    const header = $('header');
    item.style.scrollMarginTop = `${(header ? header.getBoundingClientRect().bottom : 0) + 16}px`;
    item.scrollIntoView();
  };
  on(window, 'hashchange', openFaq);
  openFaq();

  /* ───────── İkiqat göndərmənin qarşısı ─────────
     POST forması göndərilən kimi düymələri söndürülür; "geri" ilə qayıdanda yenidən aktiv olur. */
  const submitButtons = (f) => Array.from(f.elements).filter((el) => el.type === 'submit');
  on(document, 'submit', (e) => {
    const f = e.target;
    if (e.defaultPrevented || f.method !== 'post') return;
    setTimeout(() => submitButtons(f).forEach((b) => { b.disabled = true; b.dataset.sent = ''; }));
  });
  on(window, 'pageshow', () => $$('[data-sent]').forEach((b) => { b.disabled = false; delete b.dataset.sent; }));

  /* ───────── Admin ───────── */
  // Silmə təsdiqi: <form data-confirm="Silinsin?">
  $$('form[data-confirm]').forEach((f) => on(f, 'submit', (e) => {
    if (!confirm(f.dataset.confirm)) e.preventDefault();
  }));
  // Ölkələr: Materiallar bölməsi ilə eyni qayda
  const countryDialog = document.getElementById('country-dialog');
  if (countryDialog) {
    const f = $('form', countryDialog);
    const open = (data) => {
      $$('.field-error', countryDialog).forEach((el) => { el.textContent = ''; });
      f.elements.Id.value = data.id || 0;
      f.elements.Name.value = data.name || '';
      f.elements.Code.value = data.code || '';
      $('input[type="checkbox"][name="IsActive"]', f).checked = data.active !== 'false';
      $('[data-country-form-title]', countryDialog).textContent = data.id ? 'Ölkəni redaktə et' : 'Yeni ölkə';
      countryDialog.showModal();
      f.elements.Name.focus();
    };
    on($('[data-country-new]'), 'click', () => open({}));
    $$('[data-country-edit]').forEach((b) => on(b, 'click', () => open(b.dataset)));
    if (countryDialog.dataset.openOnLoad) countryDialog.showModal();
  }
  // Materiallar: "Yeni" boş forma ilə, "Redaktə" sətirdəki data-* ilə modalı açır
  // (skript CSP-yə görə səhifənin içində yox, buradadır)
  const materialDialog = document.getElementById('material-dialog');
  if (materialDialog) {
    const f = $('form', materialDialog);
    const open = (data) => {
      $$('.field-error', materialDialog).forEach((el) => { el.textContent = ''; });
      f.elements.Id.value = data.id || 0;
      f.elements.Name.value = data.name || '';
      f.elements.Description.value = data.description || '';
      $('input[type="checkbox"][name="IsActive"]', f).checked = data.active !== 'false';
      $('[data-material-form-title]', materialDialog).textContent = data.id ? 'Materialı redaktə et' : 'Yeni material';
      materialDialog.showModal();
      f.elements.Name.focus();
    };
    on($('[data-material-new]'), 'click', () => open({}));
    $$('[data-material-edit]').forEach((b) => on(b, 'click', () => open(b.dataset)));
    if (materialDialog.dataset.openOnLoad) materialDialog.showModal();
  }
  // Telefon şəkilləri 3–8 MB olur: göndərməzdən əvvəl brauzerdə ən çox 1600 px WebP-ə çevrilir
  // (sayt sürətli açılır, 2 MB həddi maneə olmur, şəkildəki GPS məlumatı da silinir). GIF olduğu kimi qalır.
  const MAX_SIDE = 1600;
  const shrinkImage = async (file) => {
    if (!/^image\/(jpeg|png|webp)$/.test(file.type)) return file;
    try {
      const bmp = await createImageBitmap(file);
      const k = Math.min(1, MAX_SIDE / Math.max(bmp.width, bmp.height));
      const canvas = document.createElement('canvas');
      canvas.width = Math.round(bmp.width * k);
      canvas.height = Math.round(bmp.height * k);
      canvas.getContext('2d').drawImage(bmp, 0, 0, canvas.width, canvas.height);
      bmp.close();
      const encode = (type) => new Promise((done) => { canvas.toBlob(done, type, 0.82); });
      let blob = await encode('image/webp');
      // Safari WebP yaza bilmir və PNG qaytarır: foto üçün JPEG istifadə olunur
      if ((!blob || blob.type !== 'image/webp') && file.type === 'image/jpeg') blob = await encode('image/jpeg');
      if (!blob || blob.size >= file.size) return file;
      const ext = { 'image/webp': 'webp', 'image/jpeg': 'jpg', 'image/png': 'png' }[blob.type];
      return new File([blob], `${file.name.replace(/\.[^.]+$/, '')}.${ext}`, { type: blob.type });
    } catch {
      return file; // brauzer oxuya bilmirsə server özü yoxlayacaq
    }
  };
  const shrinking = new Map(); // input → hazırlanan şəkillər
  const shrinkInput = (input) => {
    const files = Array.from(input.files);
    if (!files.length || !window.DataTransfer || !window.createImageBitmap) return;
    const job = (async () => {
      const list = new DataTransfer();
      for (const f of files) list.items.add(await shrinkImage(f));
      if (shrinking.get(input) === job) input.files = list.files; // bu arada başqa fayl seçilməyibsə
    })().catch(() => {}).finally(() => { if (shrinking.get(input) === job) shrinking.delete(input); });
    shrinking.set(input, job);
  };
  // Şəkil hələ hazırlanırsa forma onu gözləyib sonra göndərilir
  on(document, 'submit', (e) => {
    const jobs = Array.from(shrinking).filter(([input]) => input.form === e.target).map(([, job]) => job);
    if (!jobs.length) return;
    e.preventDefault();
    e.stopImmediatePropagation();
    const { target, submitter } = e;
    Promise.all(jobs).then(() => target.requestSubmit(submitter));
  }, true);

  // Şəkil önizləməsi: <input type="file" data-preview="element-id">
  $$('input[type="file"][data-preview]').forEach((input) => {
    const box = document.getElementById(input.dataset.preview);
    const saved = Array.from(box.children); // serverdəki mövcud şəkillər: seçim ləğv olunanda geri qayıdır
    on(input, 'change', () => {
      box.replaceChildren(...(input.files.length ? Array.from(input.files).map((file) => {
        const img = document.createElement('img');
        img.src = URL.createObjectURL(file);
        img.onload = () => URL.revokeObjectURL(img.src);
        img.alt = '';
        img.className = 'h-20 w-20 shrink-0 rounded-lg bg-mist object-cover';
        return img;
      }) : saved));
      shrinkInput(input);
    });
  });
})();
