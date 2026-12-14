(function () {
    'use strict';
    var form = document.getElementById('otp-form'), digits = Array.prototype.slice.call(document.querySelectorAll('.otp-digit')), code = document.getElementById('otp-code'), group = document.querySelector('.otp-digits'), submit = form.querySelector('button'), resend = document.getElementById('resend-button'), resendForm = document.getElementById('resend-form');
    var server = Date.parse(form.dataset.server), start = Date.now(), expiry = Date.parse(form.dataset.expires), next = Date.parse(form.dataset.resend), available = form.dataset.available === 'true', submitting = false;
    code.disabled = false;
    function update() { code.value = digits.map(function (d) { d.classList.toggle('has-value', !!d.value); return d.value; }).join(''); }
    function fill(text, index) { var values = text.replace(/[^0-9]/g, '').slice(0, 6); if (!values) return; if (values.length === 6) index = 0; for (var j = 0; j < values.length && index + j < 6; j++) digits[index + j].value = values.charAt(j); group.classList.remove('is-invalid'); update(); digits[Math.min(5, index + values.length)].focus(); }
    digits.forEach(function (d, i) {
        d.addEventListener('input', function () { var v = d.value.replace(/[^0-9]/g, ''); if (v.length > 1) { d.value = ''; fill(v, i); } else { d.value = v; group.classList.remove('is-invalid'); update(); if (v && i < 5) digits[i + 1].focus(); } });
        d.addEventListener('paste', function (e) { var text = (e.clipboardData || window.clipboardData).getData('text'); e.preventDefault(); fill(text, i); });
        d.addEventListener('keydown', function (e) { if (e.key === 'Backspace' && !d.value && i > 0) { e.preventDefault(); digits[i - 1].value = ''; digits[i - 1].focus(); update(); } else if (e.key === 'ArrowLeft' && i > 0) { e.preventDefault(); digits[i - 1].focus(); } else if (e.key === 'ArrowRight' && i < 5) { e.preventDefault(); digits[i + 1].focus(); } });
    });
    function clock(target) { var seconds = Math.max(0, Math.ceil((target - (server + Date.now() - start)) / 1000)); return ('0' + Math.floor(seconds / 60)).slice(-2) + ':' + ('0' + seconds % 60).slice(-2); }
    function tick() { var now = server + Date.now() - start, active = available && now < expiry; document.getElementById('otp-expiry').textContent = active ? 'Mã còn hiệu lực: ' + clock(expiry) : 'Mã hết hạn hoặc đã bị vô hiệu hóa. Vui lòng gửi lại.'; submit.disabled = submitting || !active; resend.disabled = submitting || now < next; document.getElementById('resend-timer').textContent = now < next ? 'Gửi lại sau ' + clock(next) : ''; }
    form.addEventListener('submit', function (event) { update(); if (submitting || !available || server + Date.now() - start >= expiry || !/^[0-9]{6}$/.test(code.value)) { event.preventDefault(); if (!submitting && available) { group.classList.add('is-invalid'); var empty = digits.find(function (d) { return !d.value; }); if (empty) empty.focus(); } return; } submitting = true; submit.disabled = true; submit.querySelector('.login-spinner').hidden = false; resend.disabled = true; });
    resendForm.addEventListener('submit', function (event) { if (submitting) { event.preventDefault(); return; } submitting = true; resend.disabled = true; resend.querySelector('.login-spinner').hidden = false; submit.disabled = true; });
    if (window.matchMedia('(pointer: fine)').matches && available) digits[0].focus(); tick(); setInterval(tick, 500);
}());
