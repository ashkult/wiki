(function () {
  // Открытый пароль не отправляется: считаем PBKDF2-HMAC-SHA256(пароль, "docswiki:" + email, 100000) и шлём hex.
  // Параметры обязаны совпадать с Services/ClientHash.cs.
  const ITER = 100000;

  async function clientHash(email, password) {
    const enc = new TextEncoder();
    const key = await crypto.subtle.importKey('raw', enc.encode(password), 'PBKDF2', false, ['deriveBits']);
    const bits = await crypto.subtle.deriveBits(
      { name: 'PBKDF2', hash: 'SHA-256', iterations: ITER, salt: enc.encode('docswiki:' + email.trim().toLowerCase()) },
      key, 256);
    return Array.from(new Uint8Array(bits)).map(b => b.toString(16).padStart(2, '0')).join('');
  }

  // Правила состава пароля проверяем здесь, до хеширования: после хеширования сервер их проверить уже не может.
  function policyError(p) {
    if (p.length < 8) return 'Пароль: минимум 8 символов.';
    if (!/\p{Ll}/u.test(p) || !/\p{Lu}/u.test(p)) return 'Пароль: нужны строчная и заглавная буквы.';
    if (!/\d/.test(p)) return 'Пароль: нужна хотя бы одна цифра.';
    if (!/[^\p{L}\p{N}]/u.test(p)) return 'Пароль: нужен хотя бы один специальный символ (например, !).';
    return null;
  }

  document.querySelectorAll('form[data-pwhash]').forEach(form => {
    form.addEventListener('submit', async e => {
      e.preventDefault();
      const pw = form.querySelector('[data-pw]');
      const out = form.querySelector('[data-pw-out]');
      const err = form.querySelector('[data-pw-error]');
      const show = m => { if (err) { err.textContent = m; err.hidden = false; } else { alert(m); } };
      if (err) err.hidden = true;

      if (!(window.crypto && crypto.subtle)) {
        show('Браузер не может защитить пароль: откройте сайт по HTTPS или по адресу http://localhost.');
        return;
      }
      const emailInput = form.querySelector('[name=Email],[name=email]');
      const email = form.dataset.email || (emailInput ? emailInput.value : '');
      if (!email.trim()) { show('Укажите email.'); return; }
      if (form.hasAttribute('data-pwpolicy')) {
        const m = policyError(pw.value);
        if (m) { show(m); return; }
      }
      out.value = await clientHash(email, pw.value);
      pw.value = '';
      form.submit();   // submit() не вызывает обработчик повторно
    });
  });
})();
