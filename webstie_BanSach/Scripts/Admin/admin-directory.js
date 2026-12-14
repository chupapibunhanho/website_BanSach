// Authors and publishers share their form, sorting and soft-delete workflow.
function adminDirectory(entity) {
    const route = (action) => adminUrl(entity + 'Mgmt/' + action);
    if ($('#frm').length) {
        const id = Number($('#txtId').val());
        const edit = $('#txtId').length > 0;
        const save = $('#btnSave');
        if (edit) {
            save.prop('disabled', true);
            loadAdminTable('#frm', {
                url: route('Get' + entity + 'Info'),
                data: { id },
                success(result) {
                    if (result.ErrCode !== 1 || !result.Data) return showToast(result.ErrDesc, 'error');
                    $('#txtName').val(result.Data[entity + 'Name']);
                    $('#ddlStatus').val(result.Data.IsDeleted ? 'deleted' : 'active');
                    save.prop('disabled', false);
                }
            });
        }
        $('#frm').on('submit', function (e) {
            e.preventDefault();
            if (save.prop('disabled')) return;
            const name = $('#txtName').val().trim();
            if (!name) return showToast('Vui lòng nhập tên.', 'error');
            const data = { ['txt_' + entity + 'Name']: name };
            if (edit) {
                data['txt_' + entity + 'Id'] = id;
                data.chk_IsDeleted = $('#ddlStatus').val() === 'deleted';
            }
            $.ajax({
                url: route(edit ? 'Update' : 'Insert'),
                type: 'POST',
                data,
                success(result) {
                    if (result.ErrCode !== 1) return showToast(result.ErrDesc, 'error');
                    showToast(result.ErrDesc, 'success');
                    location.assign(adminReturn(route(entity + 'List')));
                }
            });
        });
        return;
    }

    var currentPage = 1,
        sortBy = 'UpdatedAtUtc',
        sortDir = 'desc';
    const esc = adminEscape;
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
            url: route('Get' + entity + 'List'),
            type: 'POST',
            data: {
                keyword: $('#txtKeyword').val(),
                status: $('#ddlStatus').val(),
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
                        '<tr><td colspan="5" class="text-center text-danger">' + esc(e) + '</td></tr>'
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
                    '<tr><td colspan="5" class="text-center text-danger">Có lỗi xảy ra [HTTP ' +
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
                '<tr><td colspan="5" class="text-center text-muted">Không có dữ liệu.</td></tr>'
            );
            return;
        }
        var rows = [];
        $.each(items, function (_, it) {
            var badge = it.IsDeleted
                ? '<span class="badge text-bg-secondary">Đã xóa</span>'
                : '<span class="badge text-bg-success">Hoạt động</span>';
            var del = it.IsDeleted
                ? ''
                : '<button type="button" class="btn btn-sm btn-outline-danger btn-delete" data-id="' +
                  it[entity + 'Id'] +
                  '" data-name="' +
                  esc(it[entity + 'Name']) +
                  '">Xóa</button>';
            rows.push(
                '<tr><td>' +
                    it[entity + 'Id'] +
                    '</td><td>' +
                    esc(it[entity + 'Name']) +
                    '</td><td>' +
                    badge +
                    '</td><td>' +
                    esc(it.UpdatedAtUtc) +
                    '</td><td><a class="btn btn-sm btn-outline-primary me-1" href="' +
                    route('Update' + entity) +
                    '?id=' +
                    it[entity + 'Id'] +
                    '">Sửa</a>' +
                    del +
                    '</td></tr>'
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
        $('#ddlStatus').val('active');
        loadData(1);
    });
    $('#txtKeyword').on('keypress', function (e) {
        if (e.which === 13) loadData(1);
    });
    $('#ddlStatus').on('change', function () {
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

    $('#tblBody').on('click', '.btn-delete', function () {
        var id = $(this).data('id'),
            name = $(this).data('name');
        if (!confirm('Bạn có chắc muốn xóa bản ghi "' + name + '"?')) return;
        $.ajax({
            url: route('Delete'),
            type: 'POST',
            data: { id: id },
            success: function (res) {
                if (res && res.ErrCode === 1) {
                    showToast(res.ErrDesc || 'Xóa thành công', 'success');
                    loadData(currentPage);
                } else {
                    showToast(
                        (res && res.ErrDesc ? res.ErrDesc : 'Xóa thất bại') +
                            (res && res.ErrCode !== undefined ? ' [ErrCode: ' + res.ErrCode + ']' : ''),
                        'error'
                    );
                }
            },
            error: function (xhr, s, e) {
                showToast('Lỗi xóa [HTTP ' + xhr.status + ']', 'error');
            }
        });
    });
    const state = adminState($('#txtKeyword,#ddlStatus,#ddlPaymentStatus,#ddlPublisher,#ddlCategory'));
    const cancelSearch = adminSearch('#txtKeyword', () => loadData(1));
    sortBy = state.sort || sortBy;
    sortDir = state.dir || sortDir;
    updateSortIndicators();
    loadData(state.page);
}
