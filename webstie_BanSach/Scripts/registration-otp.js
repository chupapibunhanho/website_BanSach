(function () {
    'use strict';
    var form = document.getElementById('otp-form'), input = document.getElementById('otp-code'), resend = document.getElementById('resend-button'), resendForm = document.getElementById('resend-form');
    var server = Date.parse(form.dataset.server), start = Date.now(), expiry = Date.parse(form.dataset.expires), next = Date.parse(form.dataset.resend), submitting = false;
    function clock(target) { var seconds = Math.max(0, Math.ceil((target - (server + Date.now() - start)) / 1000)); return Math.floor(seconds / 60) + ':' + ('0' + seconds % 60).slice(-2); }
    function tick() { var now = server + Date.now() - start; document.getElementById('otp-expiry').textContent = now < expiry ? 'Mã còn hiệu lực: ' + clock(expiry) : 'Mã đã hết hạn. Vui lòng gửi lại.'; resend.disabled = submitting || now < next; document.getElementById('resend-timer').textContent = now < next ? 'Gửi lại sau ' + clock(next) : ''; }
    input.addEventListener('input', function () { input.value = input.value.replace(/[^0-9]/g, '').slice(0, 6); });
    form.addEventListener('submit', function (event) { if (submitting) { event.preventDefault(); return; } submitting = true; var b = form.querySelector('button'); b.disabled = true; b.querySelector('.login-spinner').hidden = false; resend.disabled = true; });
    resendForm.addEventListener('submit', function (event) { if (submitting) { event.preventDefault(); return; } submitting = true; resend.disabled = true; form.querySelector('button').disabled = true; });
    tick(); setInterval(tick, 500);
}());