(function () {
    'use strict';
    var modal = document.getElementById('address-delete-modal');
    if (modal) modal.addEventListener('show.bs.modal', function (event) {
        var button = event.relatedTarget;
        if (!button || !button.dataset.addressId) { event.preventDefault(); return; }
        document.getElementById('address-delete-id').value = button.dataset.addressId;
        document.getElementById('address-delete-label').textContent = button.dataset.addressLabel || '';
    });
    if (modal) modal.addEventListener('hidden.bs.modal', function () {
        document.getElementById('address-delete-id').value = '';
        document.getElementById('address-delete-label').textContent = '';
    });
    document.addEventListener('submit', function (event) {
        var actionForm = event.target;
        if (!actionForm.classList.contains('address-action-form')) return;
        if (actionForm.dataset.busy === 'true') { event.preventDefault(); return; }
        var id = actionForm.querySelector('#address-delete-id');
        if (id && !id.value) { event.preventDefault(); return; }
        event.preventDefault();
        actionForm.dataset.busy = 'true';
        var button = actionForm.querySelector('button[type="submit"]');
        if (button) { button.dataset.originalLabel = button.innerHTML; button.disabled = true; button.textContent = 'Đang xử lý…'; }
        CustomerAjax.submit(actionForm, function(doc) {
            const next = doc.querySelector('.address-page .profile-card');
            if (!next) return false;
            if (modal && window.bootstrap) bootstrap.Modal.getInstance(modal)?.hide();
            document.querySelector('.address-page .profile-card').replaceChildren(...next.childNodes);
            return true;
        }).always(function() {
            actionForm.dataset.busy = 'false';
            if (button) { button.disabled = false; button.innerHTML = button.dataset.originalLabel; }
        });
    });
    var notice = document.querySelector('.address-notice');
    if (notice) window.setTimeout(function () { notice.hidden = true; }, 4000);
    var form = document.getElementById('address-form');
    if (form) {
        var busy = false;
        function validate() {
            var name=form.elements.RecipientName, city=form.elements.City, line=form.elements.AddressLine1, ward=form.elements.Ward;
            name.setCustomValidity(name.value.trim().length>128?'Họ tên tối đa 128 ký tự.':name.value.trim()?'':'Vui lòng nhập họ tên.');
            city.setCustomValidity(city.value.trim().length>100?'Tỉnh/thành phố tối đa 100 ký tự.':city.value.trim()?'':'Vui lòng nhập tỉnh/thành phố.');
            if(ward) ward.setCustomValidity(ward.value.trim().length>100?'Phường/xã tối đa 100 ký tự.':ward.value.trim()?'':'Vui lòng nhập phường/xã.');
            var total=line.value.trim().length+(ward&&ward.value.trim()?ward.value.trim().length+2:0);
            line.setCustomValidity(total>255?'Địa chỉ cùng phường/xã tối đa 255 ký tự.':line.value.trim()?'':'Vui lòng nhập địa chỉ.');
        }
        form.addEventListener('input',validate);
        form.addEventListener('submit',function(event){
            validate(); if(!form.reportValidity() || busy){event.preventDefault();return;}
            busy=true; var button=form.querySelector('[type=submit]'); button.disabled=true; button.textContent='Đang lưu…';
        });
        window.addEventListener('pageshow',function(){busy=false;var button=form.querySelector('[type=submit]');button.disabled=false;button.textContent='Lưu địa chỉ';validate();});
        validate();
    }
    window.addEventListener('pageshow', function () {
        document.querySelectorAll('.address-action-form').forEach(function (actionForm) {
            actionForm.dataset.busy = 'false';
            var button = actionForm.querySelector('button[type="submit"]');
            if (button) { button.disabled = false; if (button.dataset.originalLabel) button.innerHTML = button.dataset.originalLabel; }
        });
    });
})();
