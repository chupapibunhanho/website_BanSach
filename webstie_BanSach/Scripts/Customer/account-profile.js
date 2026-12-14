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
        event.preventDefault();
        submitting = true; save.disabled = true; save.textContent = 'Đang lưu…';
        CustomerAjax.submit(form, function(doc) {
            const next = doc.getElementById('profile-form');
            if (!next) return false;
            original = next.dataset.original || '';
            input.value = next.querySelector('#FullName').value;
            form.querySelectorAll('.profile-errors').forEach(el => el.remove());
            const validation = next.querySelector('.profile-errors');
            if (validation) form.prepend(validation);
            for (const selector of ['.customer-account', '.profile-person', '.account-sidebar']) {
                const current = document.querySelector(selector), fresh = doc.querySelector(selector);
                if (current && fresh) current.replaceWith(fresh);
            }
            if (doc.getElementById('profile-saved-modal')?.dataset.show === 'true' && modal && window.bootstrap)
                bootstrap.Modal.getOrCreateInstance(modal).show();
            return true;
        }).always(function() { submitting = false; save.textContent = 'Lưu thay đổi'; update(); });
    });
    window.addEventListener('beforeunload', function (event) { if (!submitting && dirty()) { event.preventDefault(); event.returnValue = ''; } });
    window.addEventListener('pageshow', function () { submitting = false; save.textContent = 'Lưu thay đổi'; update(); });
    update();
    var modal = document.getElementById('profile-saved-modal');
    if (modal && modal.dataset.show === 'true' && window.bootstrap) bootstrap.Modal.getOrCreateInstance(modal).show();
})();
