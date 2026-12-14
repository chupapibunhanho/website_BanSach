(function () {
    'use strict';
    var form = document.getElementById('change-password-form'); if (!form) return;
    var old = document.getElementById('CurrentPassword'), next = document.getElementById('NewPassword'), confirm = document.getElementById('ConfirmPassword');
    var submit = document.getElementById('password-submit'), match = document.getElementById('password-match'), caps = document.getElementById('password-caps');
    var lock = document.getElementById('password-lock'), bar = document.getElementById('password-strength-bar'), label = document.getElementById('password-strength-label');
    var server = Date.parse(form.dataset.server), until = Date.parse(form.dataset.until), deadline = until && server ? Date.now() + Math.max(0, until - server) : 0, busy = false;
    function checks(value) { return { length:value.length >= 8 && value.length <= 255, upper:/[A-Z]/.test(value), lower:/[a-z]/.test(value), number:/[0-9]/.test(value), special:/[^\p{L}\p{N}\s]/u.test(value) }; }
    function update() {
        var rules = checks(next.value), score = 0; Object.keys(rules).forEach(function (key) { if (rules[key]) score++; form.querySelector('[data-rule="' + key + '"]').classList.toggle('is-met', rules[key]); });
        bar.style.width = (score * 20) + '%'; label.textContent = 'Độ mạnh : ' + (!next.value ? 'chưa đánh giá' : score < 3 ? 'thấp' : score < 5 ? 'trung bình' : 'đạt điều kiện cơ bản');
        var mismatched = !!confirm.value && next.value !== confirm.value; match.textContent = mismatched ? 'Mật khẩu xác nhận không khớp.' : old.value && old.value === next.value ? 'Mật khẩu mới phải khác mật khẩu hiện tại.' : old.value.length > 255 || confirm.value.length > 255 ? 'Mật khẩu tối đa 255 ký tự.' : '';
        var seconds = Math.max(0, Math.ceil((deadline - Date.now()) / 1000)); lock.textContent = seconds ? 'Vui lòng thử lại sau ' + Math.floor(seconds / 60) + ':' + ('0' + seconds % 60).slice(-2) + '.' : '';
        submit.disabled = busy || seconds > 0 || !old.value || old.value.length > 255 || confirm.value.length > 255 || score < 5 || !confirm.value || mismatched || old.value === next.value;
    }
    [old,next,confirm].forEach(function (input) { input.addEventListener('input', update); ['keydown','keyup'].forEach(function (event) { input.addEventListener(event, function (e) { if (e.getModifierState) caps.hidden = !e.getModifierState('CapsLock'); }); }); input.addEventListener('blur', function () { caps.hidden = true; }); });
    form.querySelectorAll('.password-toggle').forEach(function (button) { button.addEventListener('click', function () { var input = document.getElementById(button.dataset.target), show = input.type === 'password'; input.type = show ? 'text' : 'password'; button.setAttribute('aria-pressed', String(show)); button.setAttribute('aria-label', (show ? 'Ẩn ' : 'Hiện ') + (input.id === 'CurrentPassword' ? 'mật khẩu hiện tại' : input.id === 'NewPassword' ? 'mật khẩu mới' : 'mật khẩu xác nhận')); button.querySelector('i').className = show ? 'bi bi-eye-slash' : 'bi bi-eye'; }); });
    form.addEventListener('submit', function (event) { if (busy || submit.disabled) { event.preventDefault(); return; } busy = true; submit.disabled = true; submit.textContent = 'Đang xử lý…'; });
    window.addEventListener('pageshow', function () { busy = false; submit.textContent = 'Cập nhật mật khẩu'; update(); });
    setInterval(update, 1000); update();
})();
