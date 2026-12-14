(function () {
    'use strict';
    var modal=document.getElementById('order-cancel-modal'), form=document.getElementById('order-cancel-form');
    if(!modal || !form || !window.bootstrap) return;
    document.body.appendChild(modal);
    document.addEventListener('click',function(event){
        var button=event.target.closest('[data-cancel-order]'); if(!button) return;
        document.getElementById('order-cancel-id').value=button.dataset.cancelOrder;
        document.getElementById('order-cancel-code').textContent=button.dataset.orderCode;
        bootstrap.Modal.getOrCreateInstance(modal).show();
    });
    form.addEventListener('submit',function(event){
        var submit=document.getElementById('order-cancel-submit');
        if(submit.disabled){event.preventDefault();return;}
        event.preventDefault();
        const caption = submit.textContent;
        CustomerAjax.submit(form, function(doc) {
            const next = doc.querySelector('.order-content');
            if (!next) return false;
            bootstrap.Modal.getInstance(modal)?.hide();
            document.querySelector('.order-content').replaceChildren(...next.childNodes);
            const returned = doc.getElementById('order-cancel-form');
            if (returned) form.querySelectorAll('input[type=hidden]').forEach(input => {
                if (returned.elements[input.name]) input.value = returned.elements[input.name].value;
            });
            return true;
        }).always(function() { submit.disabled=false; submit.textContent=caption; });
        submit.disabled=true;submit.textContent='Đang xử lý…';
    });
})();
