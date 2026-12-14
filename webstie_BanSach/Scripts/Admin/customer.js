(function () {
    const profile = $('#profile'),
        form = $('#customerEdit');
    if (!profile.length) return adminManagement({ customer: true });
    function date(value) {
        const d = new Date(Number(value.match(/-?\d+/)[0]));
        return d.toLocaleString('vi-VN', { timeZone: 'UTC', dateStyle: 'short', timeStyle: 'short' });
    }
    function render(d) {
        const user = d.User;
        const summary = $('#summary').empty();
        function field(label, value) {
            $('<dt class="col-sm-3">').text(label).appendTo(summary);
            $('<dd class="col-sm-9 text-break">').text(value).appendTo(summary);
        }
        field('Họ tên', user.FullName);
        field('Email', user.Email);
        field('Vai trò', 'Khách hàng');
        field('Ngày đăng ký (UTC)', date(user.CreatedAtUtc));
        field('Trạng thái', user.IsActive ? 'Hoạt động' : 'Đã vô hiệu hóa');
        $('#addressCount').text(d.AddressCount);
        $('#orderCount').text(d.Total);
        const addresses = $('#addresses').empty(),
            orders = $('#orders').empty();
        if (!d.AddressCount) addresses.text('Chưa lưu địa chỉ nhận hàng.');
        d.Addresses.forEach((a) => {
            $('<strong>')
                .text(a.RecipientName + ' · ' + (a.PhoneNumber || 'Chưa có số điện thoại'))
                .appendTo(addresses);
            if (a.IsDefault) addresses.append(' <span class="badge text-bg-primary">Mặc định</span>');
            $('<p>')
                .text([a.AddressLine1, a.City, a.PostalCode].filter(Boolean).join(', '))
                .appendTo(addresses);
        });
        if (!d.Total) orders.html('<tr><td colspan="6">Chưa có đơn hàng.</td></tr>');
        d.Orders.forEach((o) => {
            const row = $('<tr>').appendTo(orders);
            $('<td>')
                .append(
                    $('<a>')
                        .attr('href', profile.data('orders') + '?id=' + o.OrderId)
                        .text(o.OrderCode)
                )
                .appendTo(row);
            [
                date(o.CreatedAtUtc),
                o.BuyerPhone,
                (o.GrandTotal || 0).toLocaleString('vi-VN') + ' đ',
                o.StatusCode,
                o.PaymentStatusCode
            ].forEach((value) =>
                $('<td>')
                    .text(value || '')
                    .appendTo(row)
            );
        });
        if (d.Total > 10) adminPages('#orderPages', d.Page, d.Total, 10, (p) => read(p, d.AddressPage));
        if (d.AddressCount > 10)
            adminPages('#addressPages', d.AddressPage, d.AddressCount, 10, (p) => read(d.Page, p));
    }
    function read(page, addressPage) {
        loadAdminTable(profile, {
            url: profile.data('read'),
            data: { id: profile.data('id'), edit: !!form.length, page, addressPage },
            success(result) {
                if (result.ErrCode !== 1) return showToast(result.ErrDesc, 'error');
                const d = result.Data;
                if (form.length) {
                    $('#email').val(d.Email);
                    $('#fullName').val(d.FullName);
                    $('#ddlStatus').val(String(d.IsActive));
                } else render(d);
                profile.prop('hidden', false);
            }
        });
    }
    form.on('submit', function (e) {
        e.preventDefault();
        adminSave(this, () => location.assign($('.app-content-header a').first().attr('href')));
    });
    read(1, 1);
})();
