const adminRoot = document.getElementById('adminAjax').dataset.root;
const adminUrl = (path) => adminRoot + path;
const pendingWrites = new Set();

function loadAdminTable(selector, options) {
    const target = $(selector);
    const key = options.url + '?' + $.param(options.data || {});
    const previous = target.data('pendingRead');
    if (previous && previous.key === key) return previous.request;
    if (previous) previous.request.abort();
    const handle = options.error;
    target.attr('aria-busy', 'true');
    const timer = setTimeout(() => target.addClass('is-loading'), 180);
    const request = $.ajax(
        Object.assign({}, options, {
            dataType: 'json',
            error(xhr, status, error) {
                if (status !== 'abort' && handle) handle(xhr, status, error);
            }
        })
    );
    target.data('pendingRead', { key, request });
    request.always(function () {
        clearTimeout(timer);
        if (target.data('pendingRead')?.request === request)
            target.removeData('pendingRead').removeClass('is-loading').attr('aria-busy', 'false');
    });
    return request;
}

$.ajaxPrefilter(function (options, original, xhr) {
    if (options.crossDomain || options.type.toUpperCase() !== 'POST') return;
    const token = $('#adminLogout input[name=__RequestVerificationToken]').val();
    const data = options.data;
    if (data instanceof FormData) data.set('__RequestVerificationToken', token);
    else if (!/(^|&)__RequestVerificationToken=/.test(data || ''))
        options.data = (data ? data + '&' : '') + '__RequestVerificationToken=' + encodeURIComponent(token);
    const path = new URL(options.url, location.href).pathname;
    if (/\/Get[^/]*$/i.test(path)) return;
    if (pendingWrites.has(path)) return xhr.abort();
    pendingWrites.add(path);
    const buttons = $('form button:submit:enabled, .btn-delete:enabled').prop('disabled', true);
    xhr.always(function () {
        pendingWrites.delete(path);
        buttons.prop('disabled', false);
    });
});

$(document).ajaxError(function (_, xhr, options, error) {
    if (error === 'abort' || xhr.statusText === 'abort') return;
    if (xhr.status === 401) return location.replace(adminUrl('Account/Login'));
    const messages = {
        400: 'Dữ liệu hoặc phiên biểu mẫu không hợp lệ. Vui lòng tải lại trang.',
        403: 'Bạn không có quyền thực hiện thao tác này.',
        404: 'Không tìm thấy dữ liệu.',
        500: 'Máy chủ chưa thể xử lý yêu cầu.'
    };
    if (!options.error || xhr.status === 403 || xhr.status === 400)
        showToast(messages[xhr.status] || 'Không thể tải dữ liệu. Vui lòng thử lại.', 'error');
});
