(function () {
    const esc = adminEscape;
    function fmtMoney(v) {
        return Number(v || 0).toLocaleString('vi-VN') + ' đ';
    }
    function applyRowLimit(target, limit) {
        var $items = $(target).children();
        var expanded = $(target).data('expanded') === true;
        if (limit <= 0 || $items.length <= limit) {
            $items.show();
            return;
        }
        $items.each(function (i) {
            $(this).toggle(expanded || i < limit);
        });
    }
    function resetToggleButtons() {
        $('.btn-toggle-rows').each(function () {
            var target = $(this).data('target');
            if (target === '#recentOrdersBody') return;
            $(target).data('expanded', false);
            $(this).find('i').removeClass('bi-chevron-up').addClass('bi-chevron-down');
            applyRowLimit(target, parseInt($(this).data('limit'), 10) || 5);
        });
    }
    function statusBadge(s) {
        s = (s || '').toUpperCase();
        if (s.indexOf('COMPLETE') >= 0 || s.indexOf('DONE') >= 0)
            return '<span class="badge text-bg-success">' + esc(s) + '</span>';
        if (s.indexOf('CANCEL') >= 0 || s.indexOf('FAIL') >= 0)
            return '<span class="badge text-bg-danger">' + esc(s) + '</span>';
        if (s.indexOf('PEND') >= 0 || s.indexOf('NEW') >= 0)
            return '<span class="badge text-bg-warning">' + esc(s) + '</span>';
        return '<span class="badge text-bg-secondary">' + esc(s || 'N/A') + '</span>';
    }

    let page = 1,
        stockPage = 1;
    function renderRecent(d) {
        const orders = d.RecentOrders || [];
        adminPages('#recentPages', page, d.RecentTotal, 10, (p) => {
            page = p;
            load('recent');
        });
        if (!orders.length) {
            $('#recentOrdersBody').html(
                '<tr><td colspan="6" class="text-center text-muted py-3">Không có dữ liệu</td></tr>'
            );
        } else {
            var html = '';
            orders.forEach(function (o) {
                var detailUrl = adminUrl('OrderMgmt/OrderDetail') + '?id=' + encodeURIComponent(o.OrderId);
                html +=
                    '<tr class="dashboard-row-item">' +
                    '<td>' +
                    esc(o.OrderCode) +
                    '</td>' +
                    '<td>' +
                    esc(o.BuyerName) +
                    '</td>' +
                    '<td>' +
                    esc(o.CreatedAt) +
                    '</td>' +
                    '<td class="text-end">' +
                    fmtMoney(o.GrandTotal) +
                    '</td>' +
                    '<td>' +
                    statusBadge(o.Status) +
                    '</td>' +
                    '<td><a class="btn btn-sm btn-outline-secondary" href="' +
                    detailUrl +
                    '">Chi tiết</a></td>' +
                    '</tr>';
            });
            $('#recentOrdersBody').html(html);
        }
    }
    function filterRecent() {
        page = 1;
        load('recent');
    }
    const cancelSearch = adminSearch('#recentQuery', filterRecent);
    $('#recentStatus').on('change', filterRecent);
    $('#recentReset').on('click', function () {
        $('#recentQuery,#recentStatus').val('');
        filterRecent();
    });
    function render(d) {
        var k = d.Kpi || {};
        $('#kpiProducts').text(Number(k.ProductCount || 0).toLocaleString('vi-VN'));
        $('#kpiRevenue').text(fmtMoney(k.Revenue || 0));
        $('#kpiOrders').text(Number(k.OrderCount || 0).toLocaleString('vi-VN'));
        $('#kpiCustomers').text(Number(k.CustomerCount || 0).toLocaleString('vi-VN'));

        var select = $('#recentStatus'),
            previous = select.val();
        select.empty().append(new Option('Tất cả trạng thái', ''));
        (d.Statuses || []).forEach(function (status) {
            if (status) select.append(new Option(status, status, false, status === previous));
        });
        renderRecent(d);
        var books = d.TopBooks || [];
        if (!books.length) {
            $('#topBooksBox').html('<li class="list-group-item text-muted">Chưa có dữ liệu</li>');
        } else {
            var bhtml = '';
            books.forEach(function (b) {
                var cover = b.CoverUrl ? esc(b.CoverUrl) : '';
                var img = cover
                    ? '<img loading="lazy" decoding="async" src="' +
                      cover +
                      '" alt="" style="width:42px;height:58px;object-fit:cover;border-radius:4px;" class="me-2 border" />'
                    : '<div class="me-2 border bg-light d-flex align-items-center justify-content-center text-muted" style="width:42px;height:58px;border-radius:4px;"><i class="bi bi-book"></i></div>';
                var author = b.AuthorName
                    ? '<div class="text-muted small">' + esc(b.AuthorName) + '</div>'
                    : '';
                bhtml +=
                    '<li class="list-group-item">' +
                    '<div class="d-flex align-items-start">' +
                    img +
                    '<div class="flex-grow-1 min-w-0">' +
                    '<div class="d-flex justify-content-between gap-2">' +
                    '<div class="fw-semibold text-truncate" title="' +
                    esc(b.Title) +
                    '">' +
                    esc(b.Title) +
                    '</div>' +
                    '<div class="text-nowrap small">' +
                    fmtMoney(b.Price) +
                    '</div>' +
                    '</div>' +
                    author +
                    '<div class="d-flex align-items-center gap-2 mt-1">' +
                    '<div class="progress flex-grow-1" style="height:7px;" role="progressbar" aria-valuenow="' +
                    (b.Percent || 0) +
                    '" aria-valuemin="0" aria-valuemax="100">' +
                    '<div class="progress-bar bg-primary" style="width:' +
                    (b.Percent || 0) +
                    '%"></div>' +
                    '</div>' +
                    '<div class="small text-muted text-nowrap">' +
                    Number(b.Sold || 0).toLocaleString('vi-VN') +
                    ' đã bán</div>' +
                    '</div>' +
                    '</div>' +
                    '</div>' +
                    '</li>';
            });
            $('#topBooksBox').html(bhtml);
        }

        var cats = d.TopCategories || [];
        if (!cats.length) {
            $('#topCategoriesBox').html('<div class="text-muted">Chưa có dữ liệu</div>');
        } else {
            var chtml = '';
            cats.forEach(function (c) {
                chtml +=
                    '<div class="mb-2 dashboard-row-item">' +
                    '<div class="d-flex justify-content-between small"><span>' +
                    esc(c.Name) +
                    '</span><span>' +
                    esc(c.Value) +
                    '</span></div>' +
                    '<div class="progress" role="progressbar" aria-valuenow="' +
                    c.Percent +
                    '" aria-valuemin="0" aria-valuemax="100">' +
                    '<div class="progress-bar" style="width:' +
                    (c.Percent || 0) +
                    '%"></div></div></div>';
            });
            $('#topCategoriesBox').html(chtml);
        }

        renderStock(d);
        resetToggleButtons();
    }

    function renderStock(d) {
        adminPages('#stockPages', stockPage, d.StockTotal, 5, (p) => {
            stockPage = p;
            load('stock');
        });
        var lows = d.LowStockBooks || [];
        if (!lows.length) {
            $('#lowStockBox').html('<li class="list-group-item text-muted">Không có cảnh báo</li>');
        } else {
            var lhtml = '';
            lows.forEach(function (b) {
                var badge =
                    b.Level === 'danger'
                        ? 'text-bg-danger'
                        : b.Level === 'warning'
                          ? 'text-bg-warning'
                          : 'text-bg-info';
                var editUrl = adminUrl('BookMgmt/UpdateBook') + '?id=' + encodeURIComponent(b.Id);
                lhtml +=
                    '<li class="list-group-item d-flex justify-content-between align-items-center dashboard-row-item">' +
                    '<a class="me-2 text-decoration-none" href="' +
                    editUrl +
                    '" title="Chỉnh sửa để thêm tồn kho">' +
                    esc(b.Name) +
                    '</a>' +
                    '<span class="badge ' +
                    badge +
                    ' rounded-pill">Tồn: ' +
                    esc(b.Stock) +
                    '</span></li>';
            });
            $('#lowStockBox').html(lhtml);
        }
    }

    let loadingAll = false;
    function load(section) {
        cancelSearch();
        if ((section !== 'recent' && section !== 'stock') || loadingAll) {
            section = '';
            page = stockPage = 1;
            loadingAll = true;
            $('#lowStockBox').data('pendingRead')?.request.abort();
        }
        var range = $('#ddlDays').val() || '30';
        loadAdminTable(section === 'stock' ? '#lowStockBox' : '#recentOrdersBody', {
            url: adminUrl('Dashboard/GetDashboard'),
            type: 'POST',
            data: {
                range,
                page,
                stockPage,
                section,
                keyword: $('#recentQuery').val().trim(),
                status: $('#recentStatus').val()
            },
            success: function (res) {
                if (res && res.ErrCode === 1 && res.Data) {
                    if (section === 'stock') renderStock(res.Data);
                    else if (section === 'recent') renderRecent(res.Data);
                    else render(res.Data);
                } else {
                    var msg =
                        (res && res.ErrDesc ? res.ErrDesc : 'Không tải được dashboard') +
                        (res && res.ErrCode !== undefined ? ' [ErrCode: ' + res.ErrCode + ']' : '');
                    $('#recentOrdersBody').html(
                        '<tr><td colspan="6" class="text-center text-danger py-3">' + esc(msg) + '</td></tr>'
                    );
                    showToast(msg, 'error');
                }
            },
            error: function (xhr, status, error) {
                var msg = 'Lỗi tải dashboard [HTTP ' + xhr.status + ' ' + error + ']';
                $('#recentOrdersBody').html(
                    '<tr><td colspan="6" class="text-center text-danger py-3">' + esc(msg) + '</td></tr>'
                );
                showToast(msg, 'error');
            }
        }).always(() => {
            if (!section) loadingAll = false;
        });
    }

    $(document).on('click', '.btn-toggle-rows', function () {
        var target = $(this).data('target');
        var limit = parseInt($(this).data('limit'), 10) || 5;
        var expandAll = $(this).data('expand-all') == 1;
        var expanded = $(target).data('expanded') === true;
        $(target).data('expanded', !expanded);
        $(this).find('i').toggleClass('bi-chevron-down', expanded).toggleClass('bi-chevron-up', !expanded);
        if ((!expanded && expandAll) || (target === '#recentOrdersBody' && !expanded)) {
            $(target).children().show();
        } else {
            applyRowLimit(target, limit);
        }
    });

    $('#ddlDays').on('change', load);
    $('#btnReload').on('click', load);
    load();
})();
