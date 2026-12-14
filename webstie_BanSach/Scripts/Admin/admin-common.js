$(function () {
    const currentPath = window.location.pathname.toLowerCase().replace(/\/$/, '');

    $('#navigation a.nav-link').each(function () {
        const href = this.getAttribute('href');
        if (!href || href === '#') return;
        const linkPath = new URL(href, window.location.origin).pathname.toLowerCase().replace(/\/$/, '');
        if (!linkPath || linkPath === '/') return;
        if (currentPath === linkPath || currentPath.startsWith(linkPath + '/')) {
            const $link = $(this);

            $link.addClass('active');
            $link.parents('.nav-item').each(function () {
                $(this).addClass('menu-open');
            });
            $link
                .closest('.nav-item')
                .parents('.nav-item')
                .children('.nav-link')
                .attr('aria-expanded', 'true');
        }
    });
});

function adminSearch(field, action) {
    let timer;
    const cancel = () => clearTimeout(timer);
    $(field).on('input', function (e) {
        cancel();
        if (!e.originalEvent?.isComposing) timer = setTimeout(action, 300);
    });
    return cancel;
}

function adminState(fields) {
    const query = new URLSearchParams(location.search);
    fields.each(function () {
        const key = this.name || this.id;
        if (query.has(key)) $(this).val(query.get(key));
    });
    return {
        page: Math.max(1, parseInt(query.get('page'), 10) || 1),
        sort: query.get('sortBy'),
        dir: query.get('sortDir'),
        save(page, sort, dir) {
            const args = new URLSearchParams({ page, sortBy: sort, sortDir: dir });
            fields.each(function () {
                args.set(this.name || this.id, this.value);
            });
            history.replaceState(null, '', '?' + args);
        }
    };
}

// Keep the originating list URL across detail and edit routes in this tab.
function adminReturn(url) {
    const back = new URL(url, location.href);
    const source = document.referrer && new URL(document.referrer);
    const key = 'admin-return:' + back.pathname;
    if (source && source.origin === location.origin && source.pathname === back.pathname)
        sessionStorage.setItem(key, source.search);
    back.search = sessionStorage.getItem(key) || '';
    return back.href;
}
$('.app-content-header a, .app-content a').each(function () {
    if (/List$/i.test(this.pathname)) this.href = adminReturn(this.href);
});

function adminSave(form, done) {
    if (form.dataset.saving) return;
    form.dataset.saving = '1';
    $.ajax({
        type: 'POST',
        url: form.action,
        data: $(form).serialize(),
        dataType: 'json',
        success(result) {
            if (result.ErrCode !== 1) return showToast(result.ErrDesc || result.Message, 'error');
            showToast('Cập nhật thành công', 'success');
            done();
        }
    }).always(() => delete form.dataset.saving);
}

function adminManagement(options) {
    const form = $('form.manage');
    if (form.length) {
        const id = form.find('[name=id]').val();
        if (Number(id))
            loadAdminTable(form, {
                url: form.data('info'),
                data: { id },
                success(result) {
                    if (result.ErrCode !== 1) return showToast(result.ErrDesc, 'error');
                    const item = result.Data;
                    form.find('[name=code]')
                        .val(item.Code)
                        .prop('readOnly', !options.coupon || item.Used > 0);
                    form.find('[name=label]').val(item.Label);
                    form.find('[name=amount]').val(item.Amount);
                    form.find('[name=limit]').val(item.Limit).attr('min', item.Used);
                    $('#used').text(item.Used);
                    form.find(':checkbox').prop('checked', item.Active);
                    form.prop('hidden', false);
                }
            });
        form.on('submit', function (e) {
            e.preventDefault();
            adminSave(this, () => location.assign($('.app-content-header a').attr('href')));
        });
        return;
    }

    const filters = $('#filters'),
        rows = $('#adminRows');
    const fields = filters.find('input,select'),
        state = adminState(fields);
    const heads = $('th[data-sort]');
    let sort = state.sort || options.sort || 'Id',
        dir = state.dir || options.dir || 'desc',
        page = state.page;
    const cancel = adminSearch(filters.find('[name=q]'), () => read(1));

    function action(url, item, caption, style, active) {
        const form = $('<form method="post">').attr('action', url);
        $('<input type="hidden" name="id">').val(item.Id).appendTo(form);
        if (active !== undefined) $('<input type="hidden" name="active">').val(String(active)).appendTo(form);
        $('<button class="btn btn-sm">')
            .addClass(style)
            .text(caption)
            .prop('disabled', options.customer && !item.Active)
            .appendTo(form);
        return form.on('submit', function (e) {
            e.preventDefault();
            if (confirm(options.customer ? 'Vô hiệu hóa khách hàng này?' : caption + ' đánh giá này?'))
                adminSave(this, () => read(page));
        });
    }
    function link(name, id, title) {
        return $('<a class="btn btn-sm btn-outline-primary">')
            .attr('href', filters.data(name) + '?id=' + id)
            .text(title);
    }
    function render(item) {
        const row = $('<tr>').appendTo(rows);
        const cell = (value) => $('<td class="text-break">').text(value).appendTo(row);
        if (!options.revenue) cell(item.Id);
        cell(item.Code);
        if (options.revenue) {
            cell(item.Used);
            cell(item.Amount.toLocaleString('vi-VN') + ' đ');
            return;
        }
        if (options.coupon) {
            cell(item.Amount.toLocaleString('vi-VN') + (item.Label === 'PERCENT' ? ' %' : ' đ'));
            cell(item.Used + ' / ' + (item.Limit ?? '∞'));
        } else cell(item.Label);
        const status = options.review
            ? ['Đang ẩn', 'Đã duyệt']
            : [options.customer ? 'Đã vô hiệu hóa' : 'Tạm khóa', 'Hoạt động'];
        cell('').append(
            $('<span class="badge">')
                .addClass(item.Active ? 'text-bg-success' : 'text-bg-secondary')
                .text(status[Number(item.Active)])
        );
        const buttons = $('<div class="d-flex flex-wrap gap-1">').appendTo(cell(''));
        if (options.review) {
            buttons.append(
                action(
                    filters.data('save'),
                    item,
                    item.Active ? 'Ẩn' : 'Duyệt',
                    'btn-outline-primary',
                    !item.Active
                )
            );
        } else {
            buttons.append(link('edit', item.Id, options.customer ? 'Cập nhật' : 'Sửa'));
            if (options.customer)
                buttons.append(
                    action(filters.data('delete'), item, 'Xóa', 'btn-outline-danger'),
                    link('detail', item.Id, 'Xem chi tiết')
                );
        }
    }

    function read(next) {
        cancel();
        $('#problem').prop('hidden', true);
        const data = Object.fromEntries(new FormData(filters[0]));
        Object.assign(data, { page: next, sortBy: sort, sortDir: dir });
        heads.each(function () {
            const selected = this.dataset.sort === sort;
            $(this)
                .attr('aria-sort', selected ? (dir === 'asc' ? 'ascending' : 'descending') : 'none')
                .find('span')
                .text(selected ? (dir === 'asc' ? ' ▲' : ' ▼') : ' ↕');
        });
        loadAdminTable(rows, {
            url: filters.data('list'),
            data,
            success(result) {
                rows.empty();
                $('#pagination,#pagingInfo').empty();
                if (result.ErrCode !== 1) return $('#problem').text(result.ErrDesc).prop('hidden', false);
                const d = result.Data;
                page = d.Page;
                state.save(page, sort, dir);
                d.Items.forEach(render);
                if (!d.Items.length)
                    rows.html(
                        '<tr><td colspan="6" class="text-center text-muted">Không có dữ liệu</td></tr>'
                    );
                adminPaging(d, read);
            }
        });
    }
    heads.each(function () {
        const button = $('<button type="button" class="btn p-0 fw-bold text-nowrap">')
            .text(this.textContent)
            .append('<span class="text-primary"></span>');
        $(this).empty().append(button);
        button.on('click', () => {
            dir = sort === this.dataset.sort && dir === 'asc' ? 'desc' : 'asc';
            sort = this.dataset.sort;
            read(1);
        });
    });
    filters.on('submit', (e) => {
        e.preventDefault();
        read(1);
    });
    filters.on('change', 'select,input[type=month]', () => read(1));
    $('#resetFilters').on('click', (e) => {
        e.preventDefault();
        fields.val('');
        sort = options.sort || 'Id';
        dir = options.dir || 'desc';
        read(1);
    });
    read(page);
}

function adminEscape(value) {
    return $('<div>')
        .text(value == null ? '' : value)
        .html()
        .replace(/"/g, '&quot;')
        .replace(/'/g, '&#39;');
}
