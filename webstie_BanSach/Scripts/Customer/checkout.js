(function () {
    'use strict';
    var form = document.getElementById('checkout-form'), otp = document.getElementById('checkout-otp');
    if (!form) return;
    var busy = false;
    var selectedId=document.getElementById('checkout-selected-id'), selectedVersion=document.getElementById('checkout-selected-version');
    var wardWrap=document.getElementById('checkout-ward-wrap'), confirmAddress=document.getElementById('checkout-confirm-address');
    var confirmWrap=document.getElementById('checkout-address-confirm-wrap'), confirmed=document.getElementById('checkout-address-confirmed');
    function manualAddress() { if(!selectedId) return; selectedId.value=''; selectedVersion.value=''; wardWrap.hidden=false; form.elements.ward.required=true; confirmWrap.hidden=true; confirmed.required=false; confirmed.checked=false; ['name','phone','city','address'].forEach(function(key){form.elements[key].readOnly=false;}); }
    if(selectedId) {
        ['name','phone','city','address'].forEach(function(key){form.elements[key].addEventListener('input',function(){if(selectedId.value)manualAddress();});});
        document.getElementById('checkout-address-modal').addEventListener('show.bs.modal',function(){document.querySelectorAll('input[name="checkout-address-choice"]').forEach(function(choice){choice.checked=choice.value===selectedId.value;});});
        confirmAddress.addEventListener('click',function(){
            var choice=document.querySelector('input[name="checkout-address-choice"]:checked'); if(!choice || !choice.value){var wasSaved=!!selectedId.value;manualAddress();if(wasSaved){form.elements.address.value='';form.elements.ward.value='';}return;}
            selectedId.value=choice.value; selectedVersion.value=choice.dataset.version; form.elements.name.value=choice.dataset.name; form.elements.phone.value=choice.dataset.phone;
            form.elements.city.value=choice.dataset.city; form.elements.address.value=choice.dataset.address; form.elements.ward.value=''; form.elements.ward.required=false; wardWrap.hidden=true;
            confirmWrap.hidden=false; confirmed.required=true; confirmed.checked=false;
            ['name','phone','city','address'].forEach(function(key){form.elements[key].readOnly=true;});
        });
    }
    if (!otp || !window.jQuery) {
        form.addEventListener('submit', function (e) { if (busy) e.preventDefault(); else { busy = true; form.querySelector('.checkout-submit').disabled = true; } });
        return;
    }
    var $ = window.jQuery, email = document.getElementById('checkout-email');
    var status = document.getElementById('checkout-otp-status'), emailStatus = document.getElementById('checkout-email-status');
    var resend = document.getElementById('checkout-resend-time'), expiry = document.getElementById('checkout-expiry-time');
    var sendButton = document.getElementById('checkout-send-code'), verifyButton = document.getElementById('checkout-verify-code');
    var fields = document.getElementById('checkout-code-fields'), verified = document.getElementById('checkout-verified');
    var digits = Array.prototype.slice.call(document.querySelectorAll('.checkout-otp-digit'));
    var version = Number(otp.dataset.revision || 0), timer, debounce, checkRequest, pendingInvalidations = 0, failedRevocation = null;
    var activeEmail = otp.dataset.initialIssue ? email.value.trim().toLowerCase() : '', activeIssue = otp.dataset.initialIssue || '', checkedEmail = '', isRegistered = false, isVerified = false, limitReached = false;
    var resendDeadline = 0, expiryDeadline = 0, sending = false;
    function normalized() { return email.value.trim().toLowerCase(); }
    function message(node, value, error) { node.textContent = value || ''; node.classList.toggle('checkout-error', !!error); }
    function payload(values) {
        values.token = form.elements.token.value;
        values.__RequestVerificationToken = form.querySelector('[name="__RequestVerificationToken"]').value;
        return values;
    }
    function request(url, values) { return CustomerAjax.request({ url:url, method:'POST', data:payload(values), headers:{'X-Requested-With':'XMLHttpRequest'} }); }
    function clearDigits() { digits.forEach(function (d) { d.value = ''; }); }
    function invalidate(oldEmail, oldIssue) {
        if (!oldEmail || !oldIssue) return;
        pendingInvalidations++;
        var record = { email:oldEmail, issue:oldIssue };
        request(otp.dataset.invalidate, record).done(function () {
            if (failedRevocation && failedRevocation.email === oldEmail && failedRevocation.issue === oldIssue) failedRevocation = null;
        }).fail(function () {
            failedRevocation = record;
            message(status, 'Không thể cập nhật trạng thái email. Vui lòng rời ô email để thử lại.', true);
        }).always(function () { pendingInvalidations--; paintClock(); });
    }
    function paintClock() {
        var now = Date.now(), wait = Math.max(0, Math.ceil((resendDeadline - now) / 1000));
        var left = Math.max(0, Math.ceil((expiryDeadline - now) / 1000));
        resend.textContent = wait ? 'Gửi lại mã sau ' + wait + ' giây.' : '';
        expiry.textContent = !fields.hidden && expiryDeadline ? (left ? 'Mã còn hiệu lực ' + Math.floor(left / 60) + ':' + ('0' + left % 60).slice(-2) : 'Mã xác thực đã hết hạn.') : '';
        if (expiryDeadline && !left && !fields.hidden) verifyButton.disabled = true;
        sendButton.disabled = sending || pendingInvalidations > 0 || !!failedRevocation || checkedEmail !== normalized() || isRegistered || isVerified || limitReached || wait > 0;
    }
    function apply(data, currentEmail) {
        checkedEmail = currentEmail; isRegistered = !!data.registered; isVerified = !!data.verified && !isRegistered;
        limitReached = !!data.limitReached;
        activeEmail = data.issue ? currentEmail : ''; activeIssue = data.issue || '';
        var server = Date.parse(data.serverUtc), now = Date.now();
        resendDeadline = data.resendUtc ? now + Math.max(0, Date.parse(data.resendUtc) - server) : 0;
        expiryDeadline = data.expiresUtc ? now + Math.max(0, Date.parse(data.expiresUtc) - server) : 0;
        fields.hidden = isRegistered || isVerified || !data.pending;
        verified.hidden = !isVerified;
        sendButton.hidden = isRegistered || isVerified;
        verifyButton.disabled = !data.pending;
        message(emailStatus, isRegistered ? 'Email này đã được đăng ký, vui lòng đăng nhập.' : limitReached ? 'Đã vượt giới hạn gửi mã trong phiên thanh toán.' : '', isRegistered || limitReached);
        if (data.message) message(status, data.message, false);
        paintClock();
    }
    function check() {
        var value = normalized(), current = version;
        if (!value || !email.validity.valid) { if (value) message(emailStatus, 'Vui lòng nhập email hợp lệ.', true); paintClock(); return; }
        message(emailStatus, 'Đang kiểm tra email.', false);
        checkRequest = request(otp.dataset.check, { email:value, version:current });
        checkRequest.done(function (data) { if (current === version && value === normalized()) apply(data, value); })
            .fail(function (xhr, reason) { if (current !== version || reason === 'abort') return; checkedEmail = ''; message(emailStatus, xhr.responseJSON && xhr.responseJSON.message || 'Không thể kiểm tra email. Vui lòng thử lại.', true); paintClock(); });
    }
    email.addEventListener('input', function () {
        var oldEmail = activeEmail, oldIssue = activeIssue;
        version++; clearTimeout(debounce); if (checkRequest) checkRequest.abort();
        activeEmail = activeIssue = checkedEmail = ''; isRegistered = isVerified = limitReached = false;
        resendDeadline = expiryDeadline = 0; clearDigits(); fields.hidden = true; verified.hidden = true; sendButton.hidden = false;
        message(status, '', false); message(emailStatus, '', false); invalidate(oldEmail, oldIssue); paintClock();
        debounce = setTimeout(check, 600);
    });
    email.addEventListener('blur', function () { if (failedRevocation && !pendingInvalidations) invalidate(failedRevocation.email, failedRevocation.issue); clearTimeout(debounce); if (checkedEmail !== normalized()) check(); });
    sendButton.addEventListener('click', function () {
        if (sendButton.disabled) return;
        var value = normalized(), current = version; sending = true; paintClock();
        message(status, 'Đang gửi mã xác thực.', false);
        request(otp.dataset.send, { email:value, name:form.elements.name.value })
            .done(function (data) {
                if (current !== version || value !== normalized()) { invalidate(value, data.issue); return; }
                clearDigits(); apply(data, value); if (!fields.hidden) digits[0].focus();
            })
            .fail(function (xhr) {
                if (current !== version) return;
                var error = xhr.responseJSON && xhr.responseJSON.message || 'Không thể gửi mã. Vui lòng thử lại.';
                message(status, error === 'Vui lòng đợi trước khi gửi lại mã.' ? '' : error, error !== 'Vui lòng đợi trước khi gửi lại mã.');
                check();
            })
            .always(function () { sending = false; paintClock(); });
    });
    verifyButton.addEventListener('click', function () {
        var value = normalized(), current = version, code = digits.map(function (d) { return d.value; }).join('');
        if (!/^[0-9]{6}$/.test(code)) { message(status, 'Vui lòng nhập đủ 6 chữ số.', true); return; }
        verifyButton.disabled = true;
        request(otp.dataset.verify, { email:value, code:code, issue:activeIssue }).done(function (data) {
            if (current !== version || value !== normalized()) { invalidate(value, data.issue); return; }
            clearDigits(); apply(data, value);
        }).fail(function (xhr) { if (current === version) { message(status, xhr.responseJSON && xhr.responseJSON.message || 'Không thể xác thực mã.', true); check(); } });
    });
    digits.forEach(function (d, i) {
        d.addEventListener('input', function () { d.value = d.value.replace(/[^0-9]/g, '').slice(-1); if (d.value && i < 5) digits[i + 1].focus(); });
        d.addEventListener('keydown', function (e) {
            if (e.key === 'Backspace' && !d.value && i > 0) { e.preventDefault(); digits[i - 1].value = ''; digits[i - 1].focus(); }
            else if (e.key === 'ArrowLeft' && i > 0) { e.preventDefault(); digits[i - 1].focus(); }
            else if (e.key === 'ArrowRight' && i < 5) { e.preventDefault(); digits[i + 1].focus(); }
        });
        d.addEventListener('paste', function (e) {
            e.preventDefault(); var value = (e.clipboardData || window.clipboardData).getData('text').replace(/[^0-9]/g, '').slice(0, 6);
            value.split('').forEach(function (ch, n) { if (i + n < 6) digits[i + n].value = ch; });
            digits[Math.min(5, i + Math.max(0, value.length - 1))].focus();
        });
    });
    document.getElementById('checkout-change-email').addEventListener('click', function () { email.focus(); email.select(); });
    form.addEventListener('submit', function (event) {
        var login = event.submitter && event.submitter.formNoValidate;
        if (busy) { event.preventDefault(); return; }
        if (!login && (pendingInvalidations || failedRevocation || sending || checkedEmail !== normalized() || isRegistered || !isVerified)) {
            event.preventDefault(); message(status, 'Vui lòng kiểm tra và xác thực email trước khi đặt hàng.', true); return;
        }
        busy = true; form.querySelector('.checkout-submit').disabled = true;
    });
    timer = setInterval(paintClock, 1000);
    window.addEventListener('pagehide', function () { clearInterval(timer); });
    window.addEventListener('pageshow', function () { if (timer) clearInterval(timer); timer = setInterval(paintClock, 1000); if (normalized()) check(); });
    paintClock();
})();
