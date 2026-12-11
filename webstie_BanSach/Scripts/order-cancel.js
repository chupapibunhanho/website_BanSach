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
        submit.disabled=true;submit.textContent='Đang xử lý…';
    });
})();
