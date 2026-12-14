function showToast(message, type) {
    var toast = document.getElementById('toast');
    var toastBody = document.getElementById('toast-body');

    toast.classList.remove('text-bg-success', 'text-bg-danger', 'text-bg-warning');

    if (type === 'success') {
        toast.classList.add('text-bg-success');
    } else if (type === 'error') {
        toast.classList.add('text-bg-danger');
    } else {
        toast.classList.add('text-bg-warning');
    }

    toastBody.textContent = message;

    var bsToast = new bootstrap.Toast(toast, {
        autohide: true,
        delay: 3000
    });
    bsToast.show();
}
