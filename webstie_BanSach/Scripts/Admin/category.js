(function (page) {
    if (page !== 'CategoryList') {
        document.addEventListener('DOMContentLoaded', function () {
            $.get(adminUrl('BookMgmt/GetDropdownData'), { includeAuthors: false }, function (res) {
                if (!res || !res.Data) {
                    showToast('Không tải được danh mục cha', 'error');
                    return;
                }
                (res.Data.Categories || []).forEach(function (c) {
                    if (String(c.Id) === $('#txtCategoryId').val()) return;
                    $('#parentId').append(new Option(c.Name, c.Id));
                });
                $('#parentId')
                    .val($('#parentId').data('selected') || '')
                    .data('loaded', true);
            });
        });
    }
    if (page === 'CategoryList') {
        (function () {
            var currentPage = 1;
            var sortBy = 'UpdatedAtUtc';
            var sortDir = 'desc';

            const escapeHtml = adminEscape;

            function updateSortIndicators() {
                $('th.sortable')
                    .removeClass('active')
                    .each(function () {
                        var col = $(this).data('sort');
                        var indicator = $(this).find('.sort-indicator');
                        if (col === sortBy) {
                            $(this).addClass('active');
                            indicator.text(sortDir === 'asc' ? '▲' : '▼');
                        } else {
                            indicator.text('↕');
                        }
                    });
            }

            function loadData(page) {
                cancelSearch();
                currentPage = page || 1;
                var keyword = $('#txtKeyword').val();
                var status = $('#ddlStatus').val();

                loadAdminTable('#categoryTableBody', {
                    url: adminUrl('CategoryMgmt/GetCategoryList'),
                    type: 'POST',
                    data: {
                        keyword: keyword,
                        status: status,
                        page: currentPage,
                        sortBy: sortBy,
                        sortDir: sortDir
                    },
                    success: function (res) {
                        if (!res || res.ErrCode !== 1 || !res.Data) {
                            var errText =
                                (res && res.ErrDesc ? res.ErrDesc : 'Không thể tải dữ liệu') +
                                (res && res.ErrCode !== undefined ? ' [ErrCode: ' + res.ErrCode + ']' : '');
                            $('#categoryTableBody').html(
                                '<tr><td colspan="6" class="text-center text-danger">' +
                                    escapeHtml(errText) +
                                    '</td></tr>'
                            );
                            $('#pagination').empty();
                            $('#pagingInfo').text('');
                            return;
                        }

                        renderTable(res.Data.Items || []);
                        renderPaging(res.Data);
                    },
                    error: function (xhr, status, error) {
                        var errText = 'Có lỗi xảy ra khi tải dữ liệu [HTTP ' + xhr.status + ' ' + error + ']';
                        $('#categoryTableBody').html(
                            '<tr><td colspan="6" class="text-center text-danger">' +
                                escapeHtml(errText) +
                                '</td></tr>'
                        );
                        $('#pagination').empty();
                        $('#pagingInfo').text('');
                    }
                });
            }

            function renderTable(items) {
                if (!items.length) {
                    $('#categoryTableBody').html(
                        '<tr><td colspan="6" class="text-center text-muted">Không có danh mục phù hợp.</td></tr>'
                    );
                    return;
                }

                var rows = [];
                $.each(items, function (_, item) {
                    var statusBadge = item.IsDeleted
                        ? '<span class="badge text-bg-secondary">Đã xóa</span>'
                        : '<span class="badge text-bg-success">Hoạt động</span>';

                    var deleteBtn = item.IsDeleted
                        ? ''
                        : '<button type="button" class="btn btn-sm btn-outline-danger btn-delete" data-id="' +
                          item.CategoryId +
                          '" data-name="' +
                          escapeHtml(item.Name) +
                          '">Xóa</button>';

                    rows.push(
                        '<tr>' +
                            '<td>' +
                            item.CategoryId +
                            '</td>' +
                            '<td>' +
                            escapeHtml(item.CategoryCode) +
                            '</td>' +
                            '<td>' +
                            escapeHtml(item.Name) +
                            '</td>' +
                            '<td>' +
                            statusBadge +
                            '</td>' +
                            '<td>' +
                            escapeHtml(item.UpdatedAtUtc) +
                            '</td>' +
                            '<td>' +
                            '<a class="btn btn-sm btn-outline-primary me-1" href="' +
                            adminUrl('CategoryMgmt/UpdateCategory') +
                            '?id=' +
                            item.CategoryId +
                            '">Sửa</a>' +
                            deleteBtn +
                            '</td>' +
                            '</tr>'
                    );
                });

                $('#categoryTableBody').html(rows.join(''));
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
                if (e.which === 13) {
                    loadData(1);
                }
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

            $('#categoryTableBody').on('click', '.btn-delete', function () {
                var id = $(this).data('id');
                var name = $(this).data('name');
                if (!confirm('Bạn có chắc muốn xóa danh mục "' + name + '"?')) return;

                $.ajax({
                    url: adminUrl('CategoryMgmt/Delete'),
                    type: 'POST',
                    data: { id: id },
                    success: function (res) {
                        if (res && res.ErrCode === 1) {
                            showToast(res.ErrDesc || 'Xóa danh mục thành công', 'success');
                            loadData(currentPage);
                        } else {
                            var errText =
                                (res && res.ErrDesc ? res.ErrDesc : 'Xóa danh mục thất bại') +
                                (res && res.ErrCode !== undefined ? ' [ErrCode: ' + res.ErrCode + ']' : '');
                            showToast(errText, 'error');
                        }
                    },
                    error: function (xhr, status, error) {
                        showToast(
                            'Có lỗi xảy ra khi xóa danh mục [HTTP ' + xhr.status + ' ' + error + ']',
                            'error'
                        );
                    }
                });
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

    if (page === 'UpdateCategory') {
        (function () {
            var categoryId = parseInt($('#txtCategoryId').val(), 10) || 0;

            function loadCategory() {
                if (!categoryId) {
                    showToast('Thiếu ID danh mục cần cập nhật', 'error');
                    return;
                }

                $.ajax({
                    url: adminUrl('CategoryMgmt/GetCategoryInfo'),
                    type: 'GET',
                    data: { id: categoryId },
                    success: function (res) {
                        if (res && res.ErrCode === 1 && res.Data) {
                            $('#parentId')
                                .data('selected', res.Data.ParentId)
                                .val(res.Data.ParentId || '');
                            $('#txtCategoryCode').val(res.Data.CategoryCode || '');
                            $('#txtCategoryName').val(res.Data.Name || '');
                            $('#ddlStatus').val(res.Data.IsDeleted ? 'deleted' : 'active');
                        } else {
                            var errText =
                                (res && res.ErrDesc ? res.ErrDesc : 'Không thể tải thông tin danh mục') +
                                (res && res.ErrCode !== undefined ? ' [ErrCode: ' + res.ErrCode + ']' : '');
                            showToast(errText, 'error');
                        }
                    },
                    error: function (xhr, status, error) {
                        showToast(
                            'Có lỗi xảy ra khi tải thông tin danh mục [HTTP ' +
                                xhr.status +
                                ' ' +
                                error +
                                ']',
                            'error'
                        );
                    }
                });
            }

            $('#updateCategoryForm').on('submit', function (e) {
                e.preventDefault();
                if (!$('#parentId').data('loaded')) {
                    showToast('Vui lòng chờ tải danh mục cha.', 'error');
                    return;
                }
                var code = $.trim($('#txtCategoryCode').val());
                var name = $.trim($('#txtCategoryName').val());
                var isDeleted = $('#ddlStatus').val() === 'deleted';

                if (!categoryId || !code || !name) {
                    showToast('Vui lòng nhập đầy đủ thông tin danh mục', 'error');
                    return;
                }

                $('#btnSave').prop('disabled', true).text('Đang lưu...');
                $.ajax({
                    url: adminUrl('CategoryMgmt/Update'),
                    type: 'POST',
                    data: {
                        txt_CategoryId: categoryId,
                        txt_CategoryCode: code,
                        parentId: $('#parentId').val(),
                        txt_Name: name,
                        chk_IsDeleted: isDeleted
                    },
                    success: function (res) {
                        if (res && res.ErrCode === 1) {
                            showToast(res.ErrDesc || 'Cập nhật danh mục thành công', 'success');
                            setTimeout(function () {
                                location.href = adminReturn(adminUrl('CategoryMgmt/CategoryList'));
                            }, 700);
                        } else {
                            var errText =
                                (res && res.ErrDesc ? res.ErrDesc : 'Cập nhật danh mục thất bại') +
                                (res && res.ErrCode !== undefined ? ' [ErrCode: ' + res.ErrCode + ']' : '');
                            showToast(errText, 'error');
                        }
                    },
                    error: function (xhr, status, error) {
                        showToast(
                            'Có lỗi xảy ra khi cập nhật danh mục [HTTP ' + xhr.status + ' ' + error + ']',
                            'error'
                        );
                    },
                    complete: function () {
                        $('#btnSave').prop('disabled', false).text('Cập nhật');
                    }
                });
            });

            loadCategory();
        })();
    }

    if (page === 'AddCategory') {
        (function () {
            $('#addCategoryForm').on('submit', function (e) {
                e.preventDefault();
                if (!$('#parentId').data('loaded')) {
                    showToast('Vui lòng chờ tải danh mục cha.', 'error');
                    return;
                }

                var code = $.trim($('#txtCategoryCode').val());
                var name = $.trim($('#txtCategoryName').val());
                if (!code || !name) {
                    showToast('Vui lòng nhập đầy đủ mã và tên danh mục', 'error');
                    return;
                }

                $('#btnSave').prop('disabled', true).text('Đang lưu...');
                $.ajax({
                    url: adminUrl('CategoryMgmt/Insert'),
                    type: 'POST',
                    data: {
                        txt_CategoryCode: code,
                        parentId: $('#parentId').val(),
                        txt_Name: name
                    },
                    success: function (res) {
                        if (res && res.ErrCode === 1) {
                            showToast(res.ErrDesc || 'Thêm danh mục thành công', 'success');
                            setTimeout(function () {
                                location.href = adminReturn(adminUrl('CategoryMgmt/CategoryList'));
                            }, 700);
                        } else {
                            var errText =
                                (res && res.ErrDesc ? res.ErrDesc : 'Thêm danh mục thất bại') +
                                (res && res.ErrCode !== undefined ? ' [ErrCode: ' + res.ErrCode + ']' : '');
                            showToast(errText, 'error');
                        }
                    },
                    error: function (xhr, status, error) {
                        showToast(
                            'Có lỗi xảy ra khi thêm danh mục [HTTP ' + xhr.status + ' ' + error + ']',
                            'error'
                        );
                    },
                    complete: function () {
                        $('#btnSave').prop('disabled', false).text('Lưu');
                    }
                });
            });
        })();
    }
})(document.currentScript.dataset.page);
