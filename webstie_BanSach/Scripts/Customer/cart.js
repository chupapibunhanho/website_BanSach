(function () {
    'use strict';
    var app = document.getElementById('cart-app');
    if (!app || !window.jQuery) return;
    var $ = window.jQuery, badge = document.getElementById('cart-badge');
    var modalEl = document.getElementById('cart-message-modal'), body = document.getElementById('cart-modal-body');
    var footer = document.getElementById('cart-modal-footer'), title = document.getElementById('cart-modal-title');
    var page = document.getElementById('cart-page'), pending = false, pendingRemove = [], badgeSequence = 0, snapshotEpoch = 0;
    var token = app.querySelector('input[name="__RequestVerificationToken"]').value;
    function badgeCount(count) { badgeSequence++; if (!badge) return; badge.hidden = !count; badge.textContent = count ? String(count) : ''; }
    document.addEventListener('cart:count', function (event) { if (event.detail && typeof event.detail.count === 'number') badgeCount(event.detail.count); });
    function text(el, value) { el.textContent = value == null ? '' : String(value); }
    function money(cents) { return (cents / 100).toLocaleString('vi-VN', { maximumFractionDigits: 2 }) + ' ₫'; }
    function show(titleText, message, buttons) {
        text(title, titleText); body.replaceChildren(); footer.replaceChildren();
        if (typeof message === 'string') { var p = document.createElement('p'); text(p, message); body.appendChild(p); }
        else body.appendChild(message);
        buttons.forEach(function (b) {
            var el = document.createElement(b.href ? 'a' : 'button');
            el.className = 'btn ' + (b.primary ? 'btn-primary' : 'btn-outline-secondary');
            text(el, b.label);
            if (b.href) el.href = b.href;
            else { el.type = 'button'; if (b.dismiss) el.setAttribute('data-bs-dismiss', 'modal'); if (b.click) el.addEventListener('click', b.click); }
            footer.appendChild(el);
        });
        if (window.bootstrap && bootstrap.Modal) {
            var active = document.querySelector('.modal.show');
            if (active && active !== modalEl) {
                active.addEventListener('hidden.bs.modal', function openCartModal() { bootstrap.Modal.getOrCreateInstance(modalEl).show(); }, { once: true });
                bootstrap.Modal.getOrCreateInstance(active).hide();
            } else bootstrap.Modal.getOrCreateInstance(modalEl).show();
        }
    }
    function loginPrompt() {
        if (app.dataset.signedIn === 'true') { show('Không có quyền', 'Giỏ hàng chỉ dành cho tài khoản khách hàng.', [{ label: 'Đóng', dismiss: true }]); return; }
        var returnUrl = location.pathname + location.search;
        show('Đăng nhập để thêm sách', 'Vui lòng đăng nhập, sau đó xác nhận thêm sách vào giỏ hàng.', [
            { label: 'Tiếp tục xem sách', dismiss: true },
            { label: 'Đăng nhập', primary: true, href: app.dataset.login + '?returnUrl=' + encodeURIComponent(returnUrl) }
        ]);
    }
    function error(xhr) {
        if (xhr.status === 401) { app.dataset.signedIn = 'false'; app.dataset.customer = 'false'; badgeCount(0); loginPrompt(); return; }
        var msg = xhr.status === 403 ? 'Tài khoản không có quyền sử dụng giỏ hàng.' :
            xhr.responseJSON && xhr.responseJSON.message || 'Không thể kết nối hoặc xử lý giỏ hàng. Vui lòng thử lại.';
        var target = document.getElementById('cart-status');
        if (target) text(target, msg); else show('Không thể thực hiện', msg, [{ label: 'Đóng', dismiss: true }]);
    }
    function request(url, data) {
        data.__RequestVerificationToken = token;
        return CustomerAjax.request({ url: url, method: 'POST', data: data, traditional: true, timeout: 20000, headers: { 'X-Requested-With': 'XMLHttpRequest' } });
    }
    function refreshBadge() {
        if (app.dataset.customer !== 'true') { badgeCount(0); return; }
        var sequence = ++badgeSequence;
        CustomerAjax.request({ url: app.dataset.summary, cache: false, headers: { 'X-Requested-With': 'XMLHttpRequest' } })
            .done(function (d) { if (sequence === badgeSequence) badgeCount(d.count); })
            .fail(function (xhr) { if (sequence === badgeSequence && (xhr.status === 401 || xhr.status === 403)) badgeCount(0); });
    }
    function refreshPage() {
        if (!page) return;
        var epoch = snapshotEpoch;
        return CustomerAjax.request({ url: app.dataset.items, cache: false, headers: { 'X-Requested-With': 'XMLHttpRequest' } }).done(function (d) {
            if (epoch !== snapshotEpoch) return;
            var byId = {}, existing = {};
            page.querySelectorAll('.cart-line').forEach(function (el) { existing[el.dataset.id] = true; });
            if (d.lines.some(function (line) { return !existing[line.Id]; })) {
                const selected = new Set(Array.from(page.querySelectorAll('.cart-select:checked'),
                    el => el.closest('.cart-line').dataset.id));
                CustomerAjax.read('cart-lines', location.href, function(doc) {
                    if (epoch !== snapshotEpoch) return;
                    const fresh = doc.getElementById('cart-page');
                    if (!fresh || page.dataset.selectionKey !== fresh.dataset.selectionKey) {
                        page.replaceChildren();
                        location.replace(location.href);
                        return;
                    }
                    const lines = fresh.querySelector('#cart-lines');
                    lines.querySelectorAll('.cart-line').forEach(row => {
                        const box = row.querySelector('.cart-select');
                        if (existing[row.dataset.id]) box.checked = !box.disabled && selected.has(row.dataset.id);
                    });
                    document.getElementById('cart-lines').replaceChildren(...lines.childNodes);
                    totals();
                    refreshBadge();
                }, function () { text(document.getElementById('cart-status'), 'Không tải được giỏ hàng. Vui lòng thử lại.'); });
                return;
            }
            d.lines.forEach(function (line) { byId[line.Id] = line; });
            page.querySelectorAll('.cart-line').forEach(function (el) {
                var line = byId[el.dataset.id]; if (!line) { el.remove(); return; }
                el.dataset.quantity = line.Quantity; el.dataset.price = line.Price; el.dataset.stock = line.Stock; el.dataset.available = String(line.Available);
                el.querySelector('.cart-qty input').value = line.Quantity;
                el.querySelector('.cart-select').disabled = !line.Available || line.Stock <= 0 || line.Quantity > line.Stock;
                if (el.querySelector('.cart-select').disabled) el.querySelector('.cart-select').checked = false;
                text(el.querySelector('.cart-price'), money(Math.round(Number(line.Price) * 100)));
                text(el.querySelector('.cart-line-total'), money(Math.round(Number(line.Price) * 100) * line.Quantity));
                text(el.querySelector('.cart-warning'), !line.Available ? 'Sách không còn kinh doanh.' : line.Stock <= 0 ? 'Sách đã hết hàng.' : line.Quantity > line.Stock ? 'Số lượng vượt tồn kho hiện tại (' + line.Stock + ').' : 'Còn ' + line.Stock + ' cuốn.');
            });
            badgeCount(d.lines.reduce(function (n, x) { return n + x.Quantity; }, 0)); totals();
        }).fail(error);
    }
    function totals() {
        if (!page) return;
        var rows = Array.from(page.querySelectorAll('.cart-line')), count = 0, cents = 0, books = 0;
        rows.forEach(function (row) { var qty = Number(row.dataset.quantity); books += qty; if (row.querySelector('.cart-select').checked) { count++; cents += Math.round(Number(row.dataset.price) * 100) * qty; } });
        var enabled = rows.filter(function (row) { return !row.querySelector('.cart-select').disabled; });
        var selectAll = document.getElementById('cart-select-all'), checked = enabled.filter(function (row) { return row.querySelector('.cart-select').checked; }).length;
        selectAll.checked = enabled.length > 0 && checked === enabled.length; selectAll.indeterminate = checked > 0 && checked < enabled.length;
        text(document.getElementById('cart-counts'), rows.length + ' đầu sách · ' + books + ' cuốn');
        text(document.getElementById('cart-selected-count'), count); text(document.getElementById('cart-subtotal'), money(cents)); text(document.getElementById('cart-total'), money(cents));
        document.getElementById('cart-checkout').disabled = count === 0;
        document.getElementById('cart-columns').hidden = rows.length === 0; document.getElementById('cart-empty').hidden = rows.length !== 0;
        document.dispatchEvent(new CustomEvent('voucher:cart-change', { detail: { ids: rows.filter(function (row) { return row.querySelector('.cart-select').checked; }).map(function (row) { return row.dataset.id; }) } }));
    }
    function setPending(value) { pending = value; if (value) snapshotEpoch++; if (page) page.classList.toggle('cart-pending', value); document.dispatchEvent(new CustomEvent('voucher:cart-pending', {detail:{pending:value}})); }
    function update(row, qty) {
        var input = row.querySelector('.cart-qty input'), previous = Number(row.dataset.quantity);
        if (pending) { input.value = previous; return; }
        if (!Number.isInteger(qty) || qty < 1 || qty > Math.min(1000, Number(row.dataset.stock))) { input.value = previous; text(document.getElementById('cart-status'), 'Số lượng phải từ 1 đến tồn kho hiện tại.'); return; }
        setPending(true);
        request(app.dataset.update, { itemId: row.dataset.id, quantity: qty }).done(function (d) { badgeCount(d.count); })
            .fail(function (xhr) { input.value = previous; error(xhr); })
            .always(function () { refreshPage().always(function () { setPending(false); }); });
    }
    function confirmRemove(ids, label) {
        if (!ids.length || pending) return;
        pendingRemove = ids;
        show('Xác nhận xóa sản phẩm', label, [
            { label: 'Hủy', dismiss: true },
            { label: 'Xóa sản phẩm', primary: true, click: function () {
                if (pending) return; setPending(true);
                bootstrap.Modal.getInstance(modalEl).hide();
                request(app.dataset.remove, { ids: pendingRemove }).done(function (d) { badgeCount(d.count); })
                    .fail(error).always(function () { refreshPage().always(function () { setPending(false); }); });
            } }
        ]);
    }
    document.addEventListener('click', function (event) {
        var buy = event.target.closest('[data-buy-now]');
        if (buy) {
            if (pending || buy.disabled) return;
            var block = buy.closest('.quick-view') || buy.closest('.detail-body');
            var quantityInput = block && block.querySelector('.quick-cart-qty, .detail-qty input');
            var quantity = quantityInput ? Number(quantityInput.value) : 1;
            if (!Number.isInteger(quantity) || quantity < 1 || quantity > 1000) { show('Số lượng không hợp lệ', 'Vui lòng nhập số nguyên dương hợp lệ.', [{ label: 'Đóng', dismiss: true }]); return; }
            setPending(true); buy.disabled = true;
            request(app.dataset.buyNow, { bookId:buy.dataset.buyNow, quantity:quantity }).done(function (d) { location.assign(d.redirect); })
                .fail(error).always(function () { setPending(false); buy.disabled = false; });
            return;
        }
        var add = event.target.closest('[data-cart-add]');
        if (add) {
            if (app.dataset.customer !== 'true') { loginPrompt(); return; }
            if (add.disabled || pending) return;
            var container = add.closest('.quick-view') || add.closest('.detail-body');
            var input = container && container.querySelector('.quick-cart-qty, .detail-qty input');
            var qty = input ? Number(input.value) : 1;
            if (!Number.isInteger(qty) || qty < 1 || qty > 1000) { show('Số lượng không hợp lệ', 'Vui lòng nhập số nguyên dương hợp lệ.', [{ label: 'Đóng', dismiss: true }]); return; }
            setPending(true); add.disabled = true; add.setAttribute('aria-busy', 'true');
            request(app.dataset.add, { bookId: add.dataset.cartAdd, quantity: qty }).done(function (d) {
                badgeCount(d.count);
                var content = document.createElement('div'), item = d.line;
                if (item.CoverUrl && !/^\s*(?:javascript|data):/i.test(item.CoverUrl)) { var img = document.createElement('img'); img.src = item.CoverUrl.charAt(0) === '~' ? item.CoverUrl.slice(1) : item.CoverUrl; img.width = 80; img.alt = ''; content.appendChild(img); }
                var p = document.createElement('p'); text(p, item.Title + ' · ' + (item.Authors || 'Chưa có thông tin tác giả')); content.appendChild(p);
                var info = document.createElement('p'); text(info, money(Math.round(Number(item.Price) * 100)) + ' · Vừa thêm ' + d.added + ' cuốn · Giỏ có ' + d.count + ' cuốn'); content.appendChild(info);
                show('✓ Thêm vào giỏ hàng thành công!', content, [{ label: 'Tiếp tục mua sắm', dismiss: true }, { label: 'Xem giỏ hàng', href: app.dataset.cart, primary: true }]);
            }).fail(function (xhr) { error(xhr); refreshBadge(); }).always(function () { setPending(false); add.disabled = add.dataset.stock === '0'; add.removeAttribute('aria-busy'); });
            return;
        }
        if (!page) return;
        var row = event.target.closest('.cart-line'), change = event.target.closest('[data-change]');
        if (row && change) { update(row, Number(row.querySelector('.cart-qty input').value) + Number(change.dataset.change)); return; }
        var remove = event.target.closest('.cart-remove');
        if (remove && row) { confirmRemove([row.dataset.id], 'Xóa ' + remove.dataset.title + ' khỏi giỏ hàng?'); return; }
        if (event.target.id === 'cart-delete-selected') { var selected = Array.from(page.querySelectorAll('.cart-select:checked')).map(function (x) { return x.closest('.cart-line').dataset.id; }); confirmRemove(selected, 'Xóa ' + selected.length + ' sản phẩm đã chọn?'); }
    });
    if (page) {
        var selectionKey = page.dataset.selectionKey;
        try {
            var storedSelection = sessionStorage.getItem(selectionKey);
            if (storedSelection !== null) {
                var savedIds = JSON.parse(storedSelection);
                if (Array.isArray(savedIds)) {
                    var selectable = Array.from(page.querySelectorAll('.cart-line')).filter(function (row) { return !row.querySelector('.cart-select').disabled; });
                    var matches = selectable.some(function (row) { return savedIds.indexOf(row.dataset.id) !== -1; });
                    if (!savedIds.length || matches) selectable.forEach(function (row) { row.querySelector('.cart-select').checked = savedIds.indexOf(row.dataset.id) !== -1; });
                }
            }
        } catch (ignored) { /* Browser storage is optional. */ }
        page.addEventListener('change', function (event) {
            if (event.target.id === 'cart-select-all') page.querySelectorAll('.cart-select:not(:disabled)').forEach(function (c) { c.checked = event.target.checked; });
            if (event.target.matches('.cart-select') || event.target.id === 'cart-select-all') {
                try { sessionStorage.setItem(selectionKey, JSON.stringify(Array.from(page.querySelectorAll('.cart-select:checked')).map(function (el) { return el.closest('.cart-line').dataset.id; }))); } catch (ignored) { }
                totals();
            }
            if (event.target.matches('.cart-qty input')) update(event.target.closest('.cart-line'), Number(event.target.value));
        });
        document.getElementById('cart-checkout').addEventListener('click', function () {
            if (pending) return;
            var ids = Array.from(page.querySelectorAll('.cart-select:checked')).map(function (x) { return x.closest('.cart-line').dataset.id; });
            if (!ids.length) return;
            var voucherPanel = document.getElementById('voucher-panel');
            var confirmedVoucher = voucherPanel ? (voucherPanel.dataset.confirmedCode || '') : '';
            setPending(true);
            request(app.dataset.checkout, { ids: ids, confirmedVoucher: confirmedVoucher }).done(function (d) { location.assign(d.redirect); })
                .fail(function (xhr) { error(xhr); refreshPage(); }).always(function () { setPending(false); });
        });
        totals();
    }
    refreshBadge();
    window.addEventListener('pageshow', function (event) { if (event.persisted) { refreshBadge(); refreshPage(); } });
    document.addEventListener('visibilitychange', function () {
        if (!document.hidden && !pending && app.dataset.customer === 'true') { refreshBadge(); refreshPage(); }
    });
})();
