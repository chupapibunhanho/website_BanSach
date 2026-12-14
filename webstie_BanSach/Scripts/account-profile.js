(function () {
    'use strict';
    var form = document.getElementById('profile-form');
    if (!form) return;
    var input = document.getElementById('FullName'), save = document.getElementById('profile-save');
    var cancel = document.getElementById('profile-cancel'), notice = document.getElementById('profile-dirty');
    var original = form.dataset.original || '', submitting = false;
    function normalize(value) { return value.trim().replace(/\s+/g, ' '); }
    function dirty() { return normalize(input.value) !== normalize(original); }
    function update() { var changed = dirty(); notice.hidden = !changed; cancel.disabled = !changed; save.disabled = !changed || !normalize(input.value) || !input.validity.valid; }
    input.addEventListener('input', update);
    cancel.addEventListener('click', function () { input.value = original; update(); input.focus(); });
    form.addEventListener('submit', function (event) {
        if (submitting || !dirty() || !input.validity.valid || !normalize(input.value)) { event.preventDefault(); return; }
        submitting = true; save.disabled = true; save.textContent = 'Đang lưu…';
    });
    window.addEventListener('beforeunload', function (event) { if (!submitting && dirty()) { event.preventDefault(); event.returnValue = ''; } });
    window.addEventListener('pageshow', function () { submitting = false; save.textContent = 'Lưu thay đổi'; update(); });
    update();
    var modal = document.getElementById('profile-saved-modal');
    if (modal && modal.dataset.show === 'true' && window.bootstrap) bootstrap.Modal.getOrCreateInstance(modal).show();
})();
