(function () {
    'use strict';
    var form = document.getElementById('login-form'), email = document.getElementById('login-email'), password = document.getElementById('login-password');
    var toggle = document.getElementById('password-toggle'), caps = document.getElementById('caps-warning'), button = document.getElementById('login-submit');
    toggle.addEventListener('click', function () { var show = password.type === 'password'; password.type = show ? 'text' : 'password'; toggle.textContent = show ? 'Ẩn' : 'Hiện'; toggle.setAttribute('aria-pressed', show ? 'true' : 'false'); toggle.setAttribute('aria-label', show ? 'Ẩn mật khẩu' : 'Hiện mật khẩu'); });
    function checkCaps(event) { if (event.getModifierState) caps.hidden = !event.getModifierState('CapsLock'); }
    password.addEventListener('keyup', checkCaps); password.addEventListener('keydown', checkCaps); password.addEventListener('blur', function () { caps.hidden = true; });
    function error(id, message) { document.getElementById(id).textContent = message; }
    var lockBox = document.getElementById('login-lock'), countdown = document.getElementById('login-countdown'), timer, pending, generation = 0, locked = false, checking = false;
    function displayLock(until, serverNow) {
        clearInterval(timer); var deadline = Date.now() + Math.max(0, Date.parse(until) - Date.parse(serverNow));
        function tick() { var seconds = Math.max(0, Math.ceil((deadline - Date.now()) / 1000)); locked = seconds > 0; lockBox.hidden = !locked; button.disabled = locked || checking; countdown.textContent = Math.floor(seconds / 60) + ':' + ('0' + seconds % 60).slice(-2); if (!locked) clearInterval(timer); }
        tick(); if (locked) timer = setInterval(tick, 250);
    }
    function checkStatus() {
        var value = email.value.trim(), current = ++generation;
        if (pending) pending.abort(); clearInterval(timer); locked = false; lockBox.hidden = true;
        if (!value || !email.validity.valid) { checking = false; button.disabled = false; return; }
        checking = true; button.disabled = true;
        pending = new XMLHttpRequest(); pending.open('POST', form.getAttribute('data-status-url'), true); pending.setRequestHeader('Content-Type', 'application/x-www-form-urlencoded; charset=UTF-8');
        pending.onload = function () { if (current !== generation) return; checking = false; button.disabled = false; if (pending.status === 200) { try { var data = JSON.parse(pending.responseText); if (data.locked) displayLock(data.untilUtc, data.serverUtc); } catch (ignore) {} } };
        pending.onerror = function () { if (current === generation) { checking = false; button.disabled = false; } };
        pending.send('__RequestVerificationToken=' + encodeURIComponent(form.querySelector('[name=__RequestVerificationToken]').value) + '&email=' + encodeURIComponent(value));
    }
    var debounce; email.addEventListener('input', function () { error('email-error', ''); clearTimeout(debounce); ++generation; if (pending) pending.abort(); clearInterval(timer); locked = false; lockBox.hidden = true; checking = true; button.disabled = true; debounce = setTimeout(checkStatus, 350); }); password.addEventListener('input', function () { error('password-error', ''); });
    form.addEventListener('submit', function (event) {
        if (locked || checking) { event.preventDefault(); return; }
        email.value = email.value.trim(); var valid = true;
        if (!email.value || !email.validity.valid) { error('email-error', email.value ? 'Vui lòng nhập email hợp lệ.' : 'Vui lòng nhập email.'); valid = false; }
        if (!password.value) { error('password-error', 'Vui lòng nhập mật khẩu.'); valid = false; }
        if (!valid) { event.preventDefault(); (!email.value || !email.validity.valid ? email : password).focus(); return; }
        button.disabled = true; button.querySelector('.login-spinner').hidden = false;
    });
    var forgotLink = document.getElementById('forgot-password-link'), forwardForm = document.getElementById('forgot-password-forward');
    forgotLink.addEventListener('click', function (event) {
        if (event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
        event.preventDefault();
        document.getElementById('forgot-forward-email').value = email.value;
        forwardForm.submit();
    });
    window.addEventListener('pageshow', function () { button.querySelector('.login-spinner').hidden = true; checkStatus(); });
})();
