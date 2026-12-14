(function ($) {
    'use strict';
    const reads = new Map();
    function request(options) {
        return $.ajax(Object.assign({timeout: 20000}, options));
    }

    // Only cancel reads for the same region. A POST may already have reached SQL Server.
    function read(key, url, apply, fail) {
        const current = reads.get(key);
        if (current && current.url === url) return current.xhr;
        if (current) current.xhr.abort();
        const xhr = request({url, dataType: 'html', cache: false, headers: {'X-Customer-Region': key}});
        reads.set(key, {xhr, url});
        xhr.done(function (html) {
            const doc = new DOMParser().parseFromString(html, 'text/html');
            if (doc.querySelector('#login-email')) {
                location.replace(location.href);
                return;
            }
            apply(doc);
        }).fail(function (response, reason) {
            if (reason !== 'abort') fail(response.status);
        }).always(function () {
            if (reads.get(key)?.xhr === xhr) reads.delete(key);
        });
        return xhr;
    }

    function list(root, formSelector, links, after) {
        let timer;
        function load(url, push) {
            clearTimeout(timer);
            root.setAttribute('aria-busy', 'true');
            function failed(status) {
                if (status === 401 || status === 403) return location.replace(location.href);
                let message = root.parentElement.querySelector('.customer-list-error');
                if (!message) {
                    message = document.createElement('div');
                    message.className = 'alert alert-warning customer-list-error';
                    message.setAttribute('role', 'alert');
                    root.before(message);
                }
                message.textContent = 'Không tải được danh sách. Vui lòng thử lại.';
            }
            return read(formSelector, url, function (doc) {
                const fresh = doc.querySelector(formSelector)?.closest(root.id ? '#'+root.id : '.order-content');
                if (!fresh) return failed(500);
                if (root.dataset.owner && root.dataset.owner !== fresh.dataset.owner) {
                    root.replaceChildren();
                    location.replace(url);
                    return;
                }
                const focused = root.querySelector('input[type=search]:focus');
                const position = focused?.selectionStart;
                root.parentElement.querySelector('.customer-list-error')?.remove();
                root.replaceChildren(...fresh.childNodes);
                Object.assign(root.dataset, fresh.dataset);
                root.hidden = false;
                if (push && url !== location.href) history.pushState(null, '', url);
                if (focused) {
                    const input = root.querySelector('input[type=search]');
                    input.focus({preventScroll: true});
                    input.setSelectionRange(position, position);
                }
                after(doc);
            }, failed).always(() => {
                if (!reads.has(formSelector)) root.removeAttribute('aria-busy');
            });
        }
        function filter(form) {
            const target = new URL(form.action);
            target.search = new URLSearchParams(new FormData(form));
            load(target.href, true);
        }
        $(root).on('submit', formSelector, function (e) {
            e.preventDefault();
            filter(this);
        }).on('input', formSelector+' input[type=search]', function (e) {
            clearTimeout(timer);
            reads.get(formSelector)?.xhr.abort();
            if (!e.originalEvent?.isComposing) timer = setTimeout(() => filter(this.form), 300);
        }).on('change', formSelector+' select', function () {
            filter(this.form);
        }).on('click', links, function (e) {
            if (e.ctrlKey || e.metaKey || e.shiftKey || e.altKey) return;
            e.preventDefault();
            load(this.href, true);
        });
        window.addEventListener('popstate', () => load(location.href, false));
        return () => load(location.href, false);
    }
    function submit(form, apply) {
        if (form.dataset.sending) return;
        form.dataset.sending = 'true';
        const body = $(form).serialize();
        const buttons = $(form).find(':submit:enabled').prop('disabled', true);
        const showError = status => {
            if (status === 401 || status === 403) return location.replace(location.href);
            let alert = form.querySelector('.customer-submit-error');
            if (!alert) {
                alert = document.createElement('p');
                alert.className = 'alert alert-danger customer-submit-error';
                alert.setAttribute('role', 'alert');
                form.prepend(alert);
            }
            alert.textContent = status === 400 ? 'Dữ liệu hoặc phiên không hợp lệ. Vui lòng tải lại trang.'
                : 'Không xác định được kết quả. Vui lòng kiểm tra lại trước khi thử tiếp.';
        };
        return request({url: form.action, type: 'POST', data: body, dataType: 'html'})
            .done(function(html) {
                const doc = new DOMParser().parseFromString(html, 'text/html');
                if (doc.querySelector('#login-email')) return location.replace(location.href);
                if (!apply(doc)) showError(500);
            })
            .fail(xhr => showError(xhr.status))
            .always(function() {
                delete form.dataset.sending;
                buttons.prop('disabled', false);
            });
    }
    function applyStock(add, stock) {
        const soldOut = stock <= 0;
        const label = soldOut ? 'Hết hàng' : 'Thêm vào giỏ';
        add.dataset.stock = stock;
        add.disabled = soldOut || add.hasAttribute('aria-busy');
        const card = add.closest('.book-card');
        if (card) {
            add.title = label;
            $(add).find('span').text(label);
            $(add).find('i').toggleClass('bi-slash-circle', soldOut).toggleClass('bi-cart-plus', !soldOut);
            const badge = $(card).find('.book-card__stock').empty();
            if (stock <= 5) $('<span>').addClass('book-stock book-stock--' + (soldOut ? 'out' : 'low'))
                .text(soldOut ? 'Hết hàng' : 'Sắp hết hàng').appendTo(badge);
            return;
        }
        const block = add.closest('.detail-body, .quick-view');
        if (!block) return;
        add.textContent = label;
        const message = block.matches('.quick-view') ? 'Hết hàng' : 'Tạm hết hàng';
        $(block).find('[data-stock-label]').text(soldOut ? message : 'Còn ' + stock + ' sản phẩm');
        $(block).find('.detail-qty').attr('data-max', stock);
        $(block).find('[data-qty], [data-buy-now]').prop('disabled', soldOut);
        const input = block.querySelector('.detail-qty input, .quick-cart-qty');
        if (input) {
            input.disabled = soldOut;
            input.max = Math.max(1, stock);
            input.value = Math.min(Number(input.max), Math.max(1, parseInt(input.value, 10) || 1));
        }
    }

    // Tabs restored from browser history can retain quantities from before checkout.
    let stockTimer, stockVersion = 0;
    function scheduleStock() {
        clearTimeout(stockTimer);
        const version = ++stockVersion;
        const url = document.body.dataset.stockUrl;
        if (!url || document.hidden) return;
        stockTimer = setTimeout(function () {
            const buttons = Array.from(document.querySelectorAll('.book-card [data-cart-add], .detail-body [data-cart-add], .quick-view [data-cart-add]'));
            const ids = Array.from(new Set(buttons.map(b => b.dataset.cartAdd)));
            for (let i = 0; i < ids.length; i += 80) {
                const batch = ids.slice(i, i + 80);
                request({url, data: {ids: batch.join(',')}, dataType: 'json', cache: false})
                    .done(function (result) {
                        if (version !== stockVersion || result.ErrCode !== 1 || !Array.isArray(result.Data)) return;
                        const levels = new Map(result.Data.map(row => [String(row.BookId), row.Stock]));
                        buttons.forEach(function (button) {
                            const id = button.dataset.cartAdd;
                            if (button.isConnected && batch.includes(id)) applyStock(button, levels.get(id) || 0);
                        });
                    }).fail(() => console.warn('Không thể cập nhật tồn kho.'));
            }
        }, 120);
    }
    document.addEventListener('visibilitychange', scheduleStock);
    window.addEventListener('pageshow', e => { if (e.persisted) scheduleStock(); });

    window.CustomerAjax = {request, read, list, submit};
    const historyList = document.querySelector('.order-history .order-content');
    if (historyList && historyList.querySelector('.order-filters')) list(historyList, '.order-filters', '.order-pagination a, .order-filters a', doc => {
        const current = document.getElementById('order-cancel-form');
        const next = doc.getElementById('order-cancel-form');
        if (current && next) current.querySelectorAll('input[type=hidden]').forEach(input => {
            if (next.elements[input.name]) input.value = next.elements[input.name].value;
        });
    });
})(window.jQuery);
