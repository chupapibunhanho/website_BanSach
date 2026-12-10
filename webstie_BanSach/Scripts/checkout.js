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
    var $ = window.jQuery, status = document.getElementById('checkout-otp-status');
    function send(url, data, button) {
        if (button.disabled) return;
        data.__RequestVerificationToken = form.querySelector('[name="__RequestVerificationToken"]').value;
        data.token = form.elements.token.value;
        button.disabled = true;
        $.ajax({ url:url, method:'POST', data:data, headers:{'X-Requested-With':'XMLHttpRequest'} })
            .done(function (d) { status.textContent = d.message; })
            .fail(function (xhr) { status.textContent = xhr.responseJSON && xhr.responseJSON.message || 'Không thể xác thực. Vui lòng thử lại.'; })
            .always(function () { button.disabled = false; });
    }
    document.getElementById('checkout-send-code').addEventListener('click', function () { send(otp.dataset.send, { email:form.elements.email.value, name:form.elements.name.value }, this); });
    document.getElementById('checkout-verify-code').addEventListener('click', function () { send(otp.dataset.verify, { email:form.elements.email.value, code:document.getElementById('checkout-code').value }, this); });
    document.getElementById('checkout-email').addEventListener('input', function () { status.textContent = 'Nếu thay đổi email, vui lòng xác thực lại.'; });
})();
