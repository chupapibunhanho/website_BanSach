(function () {
    'use strict';
    var form = document.getElementById('checkout-form'), otp = document.getElementById('checkout-otp');
    if (!form) return;
    var busy = false;
    form.addEventListener('submit', function (e) { if (busy) { e.preventDefault(); return; } busy = true; form.querySelector('.checkout-submit').disabled = true; });
    var addresses = document.getElementById('checkout-saved-address');
    if (addresses) addresses.addEventListener('change', function () {
        var selected = addresses.options[addresses.selectedIndex];
        if (!selected.value) return;
        form.elements.name.value = selected.dataset.name || '';
        form.elements.phone.value = selected.dataset.phone || '';
        form.elements.city.value = selected.dataset.city || '';
        form.elements.address.value = selected.dataset.address || '';
    });
    if (!otp || !window.jQuery) return;
    var $ = window.jQuery, status = document.getElementById('checkout-otp-status'), codeFields = document.getElementById('checkout-code-fields');
    var emailInput = document.getElementById('checkout-email'), emailVersion = 0, invalidatePending = 0, hasCode = !codeFields.hidden || otp.dataset.verified === 'true';
    function send(url, data, button) {
        if (button.disabled) return;
        if (!emailInput.value.trim() || !emailInput.validity.valid) { status.textContent = 'Vui lòng nhập email hợp lệ.'; emailInput.focus(); return; }
        data.__RequestVerificationToken = form.querySelector('[name="__RequestVerificationToken"]').value;
        data.token = form.elements.token.value;
        var version = emailVersion;
        if (url === otp.dataset.send) hasCode = true;
        button.disabled = true;
        $.ajax({ url:url, method:'POST', data:data, headers:{'X-Requested-With':'XMLHttpRequest'} })
            .done(function (d) {
                if (version !== emailVersion) return;
                status.textContent = d.message;
                if (url === otp.dataset.send) codeFields.hidden = false;
                if (url === otp.dataset.verify && d.success) codeFields.hidden = true;
            })
            .fail(function (xhr) { status.textContent = xhr.responseJSON && xhr.responseJSON.message || 'Không thể xác thực. Vui lòng thử lại.'; })
            .always(function () { button.disabled = false; });
    }
    document.getElementById('checkout-send-code').addEventListener('click', function () { send(otp.dataset.send, { email:form.elements.email.value, name:form.elements.name.value }, this); });
    document.getElementById('checkout-verify-code').addEventListener('click', function () { send(otp.dataset.verify, { email:form.elements.email.value, code:document.getElementById('checkout-code').value }, this); });
    emailInput.addEventListener('input', function () {
        emailVersion++; codeFields.hidden = true; status.textContent = 'Nếu thay đổi email, vui lòng xác thực lại.';
        if (!hasCode) return;
        hasCode = false;
        invalidatePending++;
        $.ajax({ url:otp.dataset.invalidate, method:'POST', data:{ token:form.elements.token.value,
            __RequestVerificationToken:form.querySelector('[name="__RequestVerificationToken"]').value },
            headers:{'X-Requested-With':'XMLHttpRequest'} }).always(function () { invalidatePending--; });
    });
    form.addEventListener('submit', function (event) {
        if (invalidatePending && !(event.submitter && event.submitter.formNoValidate)) {
            event.preventDefault(); busy = false; form.querySelector('.checkout-submit').disabled = false;
            status.textContent = 'Vui lòng chờ cập nhật email rồi thử lại.';
        }
    });
})();
