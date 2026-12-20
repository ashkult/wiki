(function () {
  const form = document.getElementById('editor-form');
  if (!form) return;
  const md = document.getElementById('md');
  const title = form.querySelector('input[name=Title]');
  const prev = document.getElementById('preview');
  const dirtyEl = document.getElementById('dirty');
  const cancel = document.getElementById('cancel');
  const status = document.getElementById('upload-status');
  const fileInput = document.getElementById('file');
  const token = form.querySelector('input[name=__RequestVerificationToken]').value;
  const projectId = form.querySelector('input[name=ProjectId]').value;
  const MAX = 20 * 1024 * 1024;
  // после неудачного сохранения считаем текст несохранённым
  const init = form.dataset.failed === '1' ? { t: null, c: null } : { t: title.value, c: md.value };
  let submitting = false, timer = null, seq = 0;

  const isDirty = () => title.value !== init.t || md.value !== init.c;
  const upd = () => { dirtyEl.hidden = !isDirty(); };
  // событие input запускает и предпросмотр, и автоподстройку высоты поля
  const changed = () => md.dispatchEvent(new Event('input', { bubbles: true }));

  async function render() {
    const my = ++seq;
    try {
      const r = await fetch('/api/preview', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token },
        body: JSON.stringify({ text: md.value })
      });
      if (!r.ok) throw new Error();
      const html = await r.text();       // уже очищено на сервере
      if (my === seq) prev.innerHTML = html;
    } catch { prev.textContent = 'Не удалось обновить предпросмотр.'; }
  }

  // ---- панель форматирования ----
  function wrap(before, after, placeholder) {
    const s = md.selectionStart, e = md.selectionEnd;
    const sel = md.value.slice(s, e) || placeholder;
    md.setRangeText(before + sel + after, s, e, 'end');
    md.setSelectionRange(s + before.length, s + before.length + sel.length);
    md.focus(); changed();
  }
  function linePrefix(prefix) {
    const start = md.value.lastIndexOf('\n', md.selectionStart - 1) + 1;
    md.setRangeText(prefix, start, start, 'preserve');
    md.focus(); changed();
  }
  const actions = {
    bold: () => wrap('**', '**', 'жирный текст'),
    italic: () => wrap('*', '*', 'курсив'),
    h2: () => linePrefix('## '),
    ul: () => linePrefix('- '),
    link: () => wrap('[', '](https://)', 'текст ссылки'),
    code: () => wrap('`', '`', 'код')
  };
  document.querySelectorAll('.toolbar [data-act]').forEach(b =>
    b.addEventListener('click', () => actions[b.dataset.act]()));

  // ---- загрузка файлов ----
  async function upload(file) {
    if (file.size > MAX) { status.textContent = 'Файл «' + file.name + '» больше 20 МБ.'; return; }
    status.textContent = 'Загрузка: ' + file.name + '…';
    const fd = new FormData();
    fd.append('file', file, file.name || 'image.png');
    try {
      const r = await fetch('/api/files?projectId=' + encodeURIComponent(projectId), {
        method: 'POST', headers: { 'RequestVerificationToken': token }, body: fd
      });
      let data = null;
      try { data = await r.json(); } catch { }
      if (!r.ok) { status.textContent = (data && data.error) || 'Не удалось загрузить файл.'; return; }
      const name = data.name.replace(/[\[\]]/g, '');
      md.setRangeText((data.isImage ? '!' : '') + '[' + name + '](' + data.url + ')\n', md.selectionStart, md.selectionEnd, 'end');
      status.textContent = 'Файл загружен: ' + data.name;
      changed();
    } catch { status.textContent = 'Не удалось загрузить файл.'; }
  }
  async function uploadAll(files) { for (const f of files) await upload(f); }

  document.getElementById('attach').addEventListener('click', () => fileInput.click());
  fileInput.addEventListener('change', async () => { await uploadAll(Array.from(fileInput.files)); fileInput.value = ''; });
  md.addEventListener('dragover', e => {
    if (e.dataTransfer && Array.from(e.dataTransfer.types).includes('Files')) e.preventDefault();
  });
  md.addEventListener('drop', e => {
    if (e.dataTransfer && e.dataTransfer.files.length) { e.preventDefault(); uploadAll(Array.from(e.dataTransfer.files)); }
  });
  md.addEventListener('paste', e => {
    const fs = e.clipboardData ? Array.from(e.clipboardData.files) : [];
    if (fs.length) { e.preventDefault(); uploadAll(fs); }
  });

  md.addEventListener('input', () => { upd(); clearTimeout(timer); timer = setTimeout(render, 300); });
  title.addEventListener('input', upd);
  form.addEventListener('submit', () => { submitting = true; });
  window.addEventListener('beforeunload', e => {
    if (isDirty() && !submitting) { e.preventDefault(); e.returnValue = ''; }
  });
  cancel.addEventListener('click', e => {
    if (isDirty() && !confirm('Несохранённые изменения будут потеряны. Выйти?')) { e.preventDefault(); return; }
    submitting = true;
  });
  render(); upd();
})();
