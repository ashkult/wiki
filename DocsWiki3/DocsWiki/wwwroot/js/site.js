(function () {
  // Поле ввода подстраивается под длину текста; ручное растягивание отключено в CSS (resize: none)
  function fit(el) {
    const x = window.scrollX, y = window.scrollY;
    el.style.height = 'auto';
    const border = el.offsetHeight - el.clientHeight;
    el.style.height = (el.scrollHeight + border) + 'px';
    window.scrollTo(x, y);   // чтобы страница не «прыгала» при пересчёте высоты
  }
  const areas = Array.from(document.querySelectorAll('textarea[data-autogrow]'));
  areas.forEach(el => { el.addEventListener('input', () => fit(el)); fit(el); });
  window.addEventListener('resize', () => areas.forEach(el => fit(el)));
  window.addEventListener('load', () => areas.forEach(el => fit(el)));

  // Подтверждение действия: <form data-confirm="Вопрос?"> (inline-скрипты запрещены CSP)
  document.addEventListener('submit', e => {
    const m = e.target.dataset && e.target.dataset.confirm;
    if (m && !confirm(m)) e.preventDefault();
  });
})();
