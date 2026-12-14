(function (page) {
    if (page === 'UpdateOrder') {
        (function () {
            var orderId = parseInt($('#txtOrderId').val(), 10) || 0;
            function fmtMoney(v) {
                return Number(v || 0).toLocaleString('vi-VN') + ' ₫';
            }
            const esc = adminEscape;

            var previous;
            $('#btnSave').prop('disabled', true);
            $('#ddlStatusCode').on('change', function () {
                var cancel = this.value === 'CANCELLED';
                $('#reasonWrap').prop('hidden', !cancel);
                $('#cancelReason').prop('required', cancel);
                $('#txtCarrierName,#txtTrackingNumber')
                    .prop('readonly', this.value !== 'SHIPPING')
                    .prop('required', this.value === 'SHIPPING');
            });
            function loadOrder() {
                if (!orderId) {
                    showToast('Thiếu ID đơn hàng cần cập nhật', 'error');
                    return;
                }
                $('#btnDetail').attr('href', adminUrl('OrderMgmt/OrderDetail') + '?id=' + orderId);
                $.get(adminUrl('OrderMgmt/GetOrderInfo'), { id: orderId }, function (res) {
                    if (!res || res.ErrCode !== 1 || !res.Data) {
                        showToast(
                            (res && res.ErrDesc ? res.ErrDesc : 'Không thể tải đơn hàng') +
                                (res && res.ErrCode !== undefined ? ' [ErrCode: ' + res.ErrCode + ']' : ''),
                            'error'
                        );
                        return;
                    }
                    var d = res.Data;
                    $('#txtOrderCode').val(d.OrderCode || '');
                    $('#txtBuyerName').val(d.BuyerName || '');
                    $('#txtGrandTotal').val(fmtMoney(d.GrandTotal));
                    previous = d.StatusCode.toUpperCase();
                    var steps = {
                        PENDING: ['CONFIRMED', 'CANCELLED'],
                        CONFIRMED: ['PROCESSING', 'CANCELLED'],
                        PROCESSING: ['SHIPPING', 'CANCELLED'],
                        SHIPPING: ['COMPLETED']
                    };
                    var choices = d.InventoryRecorded ? steps[previous] || [] : [];
                    if (!d.InventoryRecorded && steps[previous])
                        $('#updateOrderForm').prepend(
                            '<div class="alert alert-warning">Đơn cũ chưa có nhật ký trừ kho. Cần đối soát trước khi xử lý.</div>'
                        );
                    var status = $('#ddlStatusCode')
                        .empty()
                        .append(new Option(previous + ' (hiện tại)', ''));
                    choices.forEach(function (code) {
                        status.append(new Option(code, code));
                    });
                    status.trigger('change').prop('disabled', !choices.length);
                    $('#btnSave').prop('disabled', !choices.length);
                    $('#ddlPaymentMethod')
                        .empty()
                        .append(new Option(d.PaymentMethodName || 'Chưa chọn', d.PaymentMethodId || ''));
                    $('#ddlPaymentStatusCode').val((d.PaymentStatusCode || 'UNPAID').toUpperCase());
                    $('#ddlPaymentMethod').val(d.PaymentMethodId || '');
                    if (previous === 'SHIPPING')
                        $('#updateOrderForm').prepend(
                            '<p class="alert alert-info">Chỉ xác nhận hoàn tất khi đã giao hàng và có chứng từ thu đủ tiền trên hệ thống.</p>'
                        );
                    $('#txtCarrierName').val(d.CarrierName || '');
                    $('#txtTrackingNumber').val(d.TrackingNumber || '');
                    $('#ddlShipmentStatusCode').val((d.ShipmentStatusCode || '').toUpperCase());
                    $('#metaInfo').text(
                        'Tạo: ' +
                            (d.CreatedAtUtc || '-') +
                            ' | Giao: ' +
                            (d.ShippedAtUtc || '-') +
                            ' | Nhận: ' +
                            (d.DeliveredAtUtc || '-') +
                            ' | Hoàn tất: ' +
                            (d.CompletedAtUtc || '-')
                    );
                }).fail(function (xhr, s, e) {
                    showToast('Có lỗi khi tải đơn hàng [HTTP ' + xhr.status + ' ' + e + ']', 'error');
                });
            }

            $('#updateOrderForm').on('submit', function (e) {
                e.preventDefault();
                if (!orderId) {
                    showToast('Thiếu ID đơn hàng', 'error');
                    return;
                }
                if (!confirm('Chuyển đơn từ ' + previous + ' sang ' + $('#ddlStatusCode').val() + '?'))
                    return;
                var payload = {
                    txt_OrderId: orderId,
                    txt_StatusCode: $('#ddlStatusCode').val(),
                    expectedStatus: previous,
                    txt_CarrierName: $.trim($('#txtCarrierName').val()),
                    txt_TrackingNumber: $.trim($('#txtTrackingNumber').val()),
                    reason: $.trim($('#cancelReason').val())
                };
                $('#btnSave').prop('disabled', true).text('Đang lưu...');
                $.ajax({
                    url: adminUrl('OrderMgmt/Update'),
                    type: 'POST',
                    data: payload,
                    success: function (res) {
                        if (res && res.ErrCode === 1) {
                            showToast(res.ErrDesc || 'Cập nhật đơn hàng thành công', 'success');
                            setTimeout(function () {
                                location.href = adminReturn(adminUrl('OrderMgmt/OrderList'));
                            }, 700);
                        } else {
                            showToast(
                                (res && res.ErrDesc ? res.ErrDesc : 'Cập nhật đơn hàng thất bại') +
                                    (res && res.ErrCode !== undefined
                                        ? ' [ErrCode: ' + res.ErrCode + ']'
                                        : ''),
                                'error'
                            );
                        }
                    },
                    error: function (xhr, s, e) {
                        showToast('Có lỗi khi cập nhật [HTTP ' + xhr.status + ' ' + e + ']', 'error');
                    },
                    complete: function () {
                        $('#btnSave').prop('disabled', false).text('Cập nhật');
                    }
                });
            });

            loadOrder();
        })();
    }

    if (page === 'OrderDetail') {
        (function () {
            var orderId = parseInt($('#txtOrderId').val(), 10) || 0;
            const esc = adminEscape;
            function fmtMoney(v) {
                return Number(v || 0).toLocaleString('vi-VN') + ' ₫';
            }
            function badge(s) {
                s = String(s == null ? '' : s).toUpperCase();
                if (!s) return '<span class="text-muted">-</span>';
                if (s.indexOf('COMPLETED') >= 0 || s === 'PAID' || s.indexOf('DELIVER') >= 0)
                    return '<span class="badge text-bg-success">' + esc(s) + '</span>';
                if (s.indexOf('CANCEL') >= 0 || s.indexOf('FAIL') >= 0)
                    return '<span class="badge text-bg-danger">' + esc(s) + '</span>';
                if (s.indexOf('SHIP') >= 0 || s.indexOf('CONFIRM') >= 0)
                    return '<span class="badge text-bg-primary">' + esc(s) + '</span>';
                if (s.indexOf('PEND') >= 0 || s.indexOf('UNPAID') >= 0 || s.indexOf('REFUND') >= 0)
                    return '<span class="badge text-bg-warning">' + esc(s) + '</span>';
                return '<span class="badge text-bg-secondary">' + esc(s) + '</span>';
            }
            function setField(name, val, isBadge) {
                var $el = $('[data-f="' + name + '"]');
                if (!$el.length) return;
                if (isBadge) $el.html(badge(val));
                else $el.text(val == null || val === '' ? '-' : val);
            }

            if (!orderId) {
                showToast('Thiếu ID đơn hàng', 'error');
                return;
            }
            $('#btnEdit').attr('href', adminUrl('OrderMgmt/UpdateOrder') + '?id=' + orderId);
            $.get(adminUrl('OrderMgmt/GetOrderInfo'), { id: orderId }, function (res) {
                if (!res || res.ErrCode !== 1 || !res.Data) {
                    showToast(
                        (res && res.ErrDesc ? res.ErrDesc : 'Không thể tải đơn hàng') +
                            (res && res.ErrCode !== undefined ? ' [ErrCode: ' + res.ErrCode + ']' : ''),
                        'error'
                    );
                    return;
                }
                var d = res.Data;
                if (
                    !d.InventoryRecorded ||
                    ['COMPLETED', 'RETURNED', 'CANCELLED'].includes(String(d.StatusCode).toUpperCase())
                ) {
                    $('#btnEdit').hide();
                    if (!d.InventoryRecorded)
                        $('#btnEdit').before(
                            $('<span class="text-muted me-2">').text('Đơn cũ chưa có nhật ký trừ kho')
                        );
                }
                setField('OrderCode', d.OrderCode);
                setField('CreatedAtUtc', d.CreatedAtUtc);
                setField('StatusCode', d.StatusCode, true);
                setField('PaymentStatusCode', d.PaymentStatusCode, true);
                setField('PaymentMethodName', d.PaymentMethodName);
                setField('CompletedAtUtc', d.CompletedAtUtc);
                setField('BuyerName', d.BuyerName);
                setField('BuyerEmail', d.BuyerEmail);
                setField('BuyerPhone', d.BuyerPhone);
                setField('ShipAddress', d.ShipAddress);
                setField('CarrierName', d.CarrierName);
                setField('TrackingNumber', d.TrackingNumber);
                setField('ShipmentStatusCode', d.ShipmentStatusCode, true);
                $('#sumSubtotal').text(fmtMoney(d.Subtotal));
                $('#sumDiscount').text('-' + fmtMoney(d.DiscountTotal));
                $('#sumShipping').text(fmtMoney(d.ShippingFee));
                $('#sumGrand').text(fmtMoney(d.GrandTotal));
                var items = d.Items || [];
                if (!items.length) {
                    $('#itemsBody').html(
                        '<tr><td colspan="5" class="text-center text-muted">Không có sản phẩm</td></tr>'
                    );
                    return;
                }
                var html = '';
                $.each(items, function (_, it) {
                    var cover = it.CoverUrl
                        ? '<img src="' +
                          esc(it.CoverUrl) +
                          '" alt="" style="width:42px;height:58px;object-fit:cover;border-radius:4px;" class="border" />'
                        : '<div class="border bg-light d-flex align-items-center justify-content-center text-muted" style="width:42px;height:58px;border-radius:4px;"><i class="bi bi-image"></i></div>';
                    html +=
                        '<tr><td>' +
                        cover +
                        '</td><td><div class="fw-semibold">' +
                        esc(it.Title) +
                        '</div><div class="text-muted small">ISBN: ' +
                        esc(it.ISBN13) +
                        '</div></td><td class="text-end">' +
                        fmtMoney(it.UnitPrice) +
                        '</td><td class="text-end">' +
                        Number(it.Quantity || 0) +
                        '</td><td class="text-end">' +
                        fmtMoney(it.LineTotal) +
                        '</td></tr>';
                });
                $('#itemsBody').html(html);
            }).fail(function (xhr, s, e) {
                showToast('Có lỗi khi tải đơn hàng [HTTP ' + xhr.status + ' ' + e + ']', 'error');
            });
        })();
    }

    if (page === 'OrderList') {
        (function () {
            var currentPage = 1,
                sortBy = 'CreatedAtUtc',
                sortDir = 'desc';
            const esc = adminEscape;
            function fmtMoney(v) {
                return Number(v || 0).toLocaleString('vi-VN') + ' ₫';
            }
            function badgeStatus(s) {
                s = String(s == null ? '' : s).toUpperCase();
                if (s === 'COMPLETED' || s === 'DELIVERED')
                    return '<span class="badge text-bg-success">' + esc(s) + '</span>';
                if (s === 'CANCELLED' || s === 'FAILED')
                    return '<span class="badge text-bg-danger">' + esc(s) + '</span>';
                if (s === 'SHIPPING' || s === 'CONFIRMED' || s === 'PAID')
                    return '<span class="badge text-bg-primary">' + esc(s) + '</span>';
                if (s === 'PENDING' || s === 'UNPAID' || s === 'REFUNDED')
                    return '<span class="badge text-bg-warning">' + esc(s) + '</span>';
                return '<span class="badge text-bg-secondary">' + esc(s || 'N/A') + '</span>';
            }
            function updateSortIndicators() {
                $('th.sortable')
                    .removeClass('active')
                    .each(function () {
                        var col = $(this).data('sort'),
                            ind = $(this).find('.sort-indicator');
                        if (col === sortBy) {
                            $(this).addClass('active');
                            ind.text(sortDir === 'asc' ? '▲' : '▼');
                        } else {
                            ind.text('↕');
                        }
                    });
            }
            function loadData(page) {
                cancelSearch();
                currentPage = page || 1;
                loadAdminTable('#tblBody', {
                    url: adminUrl('OrderMgmt/GetOrderList'),
                    type: 'POST',
                    data: {
                        keyword: $('#txtKeyword').val(),
                        status: $('#ddlStatus').val(),
                        paymentStatus: $('#ddlPaymentStatus').val(),
                        page: currentPage,
                        sortBy: sortBy,
                        sortDir: sortDir
                    },
                    success: function (res) {
                        if (!res || res.ErrCode !== 1 || !res.Data) {
                            var e =
                                (res && res.ErrDesc ? res.ErrDesc : 'Không thể tải dữ liệu') +
                                (res && res.ErrCode !== undefined ? ' [ErrCode: ' + res.ErrCode + ']' : '');
                            $('#tblBody').html(
                                '<tr><td colspan="8" class="text-center text-danger">' + esc(e) + '</td></tr>'
                            );
                            $('#pagination').empty();
                            $('#pagingInfo').text('');
                            return;
                        }
                        render(res.Data.Items || []);
                        renderPaging(res.Data);
                    },
                    error: function (xhr, s, e) {
                        $('#tblBody').html(
                            '<tr><td colspan="8" class="text-center text-danger">Có lỗi xảy ra [HTTP ' +
                                xhr.status +
                                ' ' +
                                e +
                                ']</td></tr>'
                        );
                        $('#pagination').empty();
                        $('#pagingInfo').text('');
                    }
                });
            }
            function render(items) {
                if (!items.length) {
                    $('#tblBody').html(
                        '<tr><td colspan="8" class="text-center text-muted">Không có đơn hàng phù hợp.</td></tr>'
                    );
                    return;
                }
                var rows = [];
                $.each(items, function (_, it) {
                    rows.push(
                        '<tr>' +
                            '<td>' +
                            it.OrderId +
                            '</td>' +
                            '<td>' +
                            esc(it.OrderCode) +
                            '</td>' +
                            '<td><div>' +
                            esc(it.BuyerName) +
                            '</div><div class="text-muted small">' +
                            esc(it.BuyerEmail) +
                            '</div></td>' +
                            '<td>' +
                            esc(it.CreatedAtUtc) +
                            '</td>' +
                            '<td class="text-end">' +
                            fmtMoney(it.GrandTotal) +
                            '</td>' +
                            '<td>' +
                            badgeStatus(it.StatusCode) +
                            '</td>' +
                            '<td>' +
                            badgeStatus(it.PaymentStatusCode) +
                            '</td>' +
                            '<td><a class="btn btn-sm btn-outline-secondary me-1" href="' +
                            adminUrl('OrderMgmt/OrderDetail') +
                            '?id=' +
                            it.OrderId +
                            '">Chi tiết</a><a class="btn btn-sm btn-outline-primary" href="' +
                            adminUrl('OrderMgmt/UpdateOrder') +
                            '?id=' +
                            it.OrderId +
                            '">Sửa</a></td>' +
                            '</tr>'
                    );
                });
                $('#tblBody').html(rows.join(''));
            }
            function renderPaging(data) {
                currentPage = data.CurrentPage || 1;
                state.save(currentPage, sortBy, sortDir);
                adminPaging(data, loadData);
            }
            $('#btnSearch').on('click', function () {
                loadData(1);
            });
            $('#btnReset').on('click', function () {
                $('#txtKeyword').val('');
                $('#ddlStatus').val('all');
                $('#ddlPaymentStatus').val('all');
                loadData(1);
            });
            $('#txtKeyword').on('keypress', function (e) {
                if (e.which === 13) loadData(1);
            });
            $('#ddlStatus,#ddlPaymentStatus').on('change', function () {
                loadData(1);
            });
            $('th.sortable').on('click', function () {
                var col = $(this).data('sort');
                if (sortBy === col) {
                    sortDir = sortDir === 'asc' ? 'desc' : 'asc';
                } else {
                    sortBy = col;
                    sortDir = 'asc';
                }
                updateSortIndicators();
                loadData(1);
            });

            const state = adminState(
                $('#txtKeyword,#ddlStatus,#ddlPaymentStatus,#ddlPublisher,#ddlCategory')
            );
            const cancelSearch = adminSearch('#txtKeyword', () => loadData(1));
            sortBy = state.sort || sortBy;
            sortDir = state.dir || sortDir;
            updateSortIndicators();
            loadData(state.page);
        })();
    }
})(document.currentScript.dataset.page);
