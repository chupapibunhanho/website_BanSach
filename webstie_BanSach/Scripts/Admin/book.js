(function (page) {
    let authorPicker;
    if (page === 'AddBook' || page === 'UpdateBook') {
        authorPicker = (() => {
            const root = document.getElementById('authorPicker');
            const input = document.getElementById('authorSearch');
            const results = document.getElementById('authorResults');
            const tags = document.getElementById('authorTags');
            const selected = new Map();
            let authors = [],
                matches = [],
                cursor = -1;
            const normalize = (s) =>
                s
                    .toLowerCase()
                    .normalize('NFD')
                    .replace(/[\u0300-\u036f]/g, '')
                    .replace(/đ/g, 'd');

            function close() {
                results.classList.remove('show');
                input.setAttribute('aria-expanded', 'false');
                input.removeAttribute('aria-activedescendant');
                cursor = -1;
            }
            function highlight(index) {
                if (!matches.length) return;
                if (cursor >= 0) results.children[cursor].classList.remove('active');
                cursor = (index + matches.length) % matches.length;
                const item = results.children[cursor];
                item.classList.add('active');
                input.setAttribute('aria-activedescendant', item.id);
                item.scrollIntoView({ block: 'nearest' });
            }
            function renderTags() {
                tags.replaceChildren();
                selected.forEach((name, id) => {
                    const tag = document.createElement('button');
                    tag.type = 'button';
                    tag.className =
                        'btn btn-sm mt-2 rounded-pill bg-primary-subtle text-primary-emphasis px-2 text-break';
                    tag.textContent = name + '  ×';
                    tag.setAttribute('aria-label', 'Bỏ tác giả ' + name);
                    tag.onclick = () => {
                        selected.delete(id);
                        renderTags();
                        input.focus();
                        search();
                    };
                    tags.append(tag);
                });
            }
            function choose(author) {
                selected.set(author.id, author.name);
                input.value = '';
                renderTags();
                input.focus();
                close();
            }
            function search() {
                const words = normalize(input.value.trim()).split(/\s+/);
                matches = authors.filter((a) => !selected.has(a.id) && words.every((w) => a.key.includes(w)));
                results.replaceChildren();
                cursor = -1;
                input.removeAttribute('aria-activedescendant');
                matches.forEach((a, i) => {
                    const option = document.createElement('div');
                    option.id = 'authorOption' + i;
                    option.className = 'dropdown-item text-wrap py-2';
                    option.style.cursor = 'pointer';
                    option.setAttribute('role', 'option');
                    option.textContent = a.name;
                    option.onclick = () => choose(a);
                    results.append(option);
                });
                if (!matches.length) {
                    const empty = document.createElement('div');
                    empty.className = 'px-3 py-2 text-muted small';
                    empty.textContent = input.value
                        ? 'Không tìm thấy tác giả khác phù hợp.'
                        : authors.length
                          ? 'Đã chọn tất cả tác giả.'
                          : 'Chưa có tác giả.';
                    results.append(empty);
                }
                results.scrollTop = 0;
                results.classList.add('show');
                input.setAttribute('aria-expanded', 'true');
            }
            input.onfocus = input.onclick = input.oninput = search;
            results.onmousedown = (e) => e.preventDefault();
            input.onblur = close;
            input.onkeydown = (e) => {
                if (e.key === 'Escape') {
                    e.preventDefault();
                    input.value = '';
                    close();
                }
                if (e.key === 'ArrowDown' || e.key === 'ArrowUp') {
                    e.preventDefault();
                    if (!results.classList.contains('show')) search();
                    highlight(
                        e.key === 'ArrowDown' ? cursor + 1 : cursor < 0 ? matches.length - 1 : cursor - 1
                    );
                }
                if (e.key === 'Enter' && !e.isComposing) {
                    e.preventDefault();
                    if (!results.classList.contains('show')) search();
                    if (matches.length) choose(matches[Math.max(0, cursor)]);
                }
            };
            return {
                load(rows) {
                    authors = rows.map((a) => ({ id: String(a.Id), name: a.Name, key: normalize(a.Name) }));
                    input.disabled = false;
                    input.placeholder = 'Tìm theo tên, có thể chọn nhiều tác giả';
                },
                restore(ids) {
                    selected.clear();
                    ids.forEach((id) => {
                        const author = authors.find((a) => a.id === String(id));
                        selected.set(String(id), author ? author.name : 'Tác giả ngừng hoạt động #' + id);
                    });
                    renderTags();
                },
                value() {
                    return Array.from(selected.keys()).join(',');
                }
            };
        })();
        function uploadBookCover(input) {
            if (!input.files.length) return;
            input.disabled = true;
            const data = new FormData();
            data.append('cover', input.files[0]);
            $.ajax({
                url: adminUrl('BookMgmt/Upload'),
                type: 'POST',
                data: data,
                processData: false,
                contentType: false
            })
                .done(function (r) {
                    if (r.ErrCode === 1) $('#txtCoverUrl').val(r.Data);
                    else showToast(r.ErrDesc, 'error');
                })
                .fail(function () {
                    showToast('Không thể tải ảnh bìa.', 'error');
                })
                .always(function () {
                    input.disabled = false;
                });
        }
        $('#bookCoverFile').on('change', function () {
            uploadBookCover(this);
        });
    }
    if (page === 'UpdateBook') {
        (function () {
            var bookId = parseInt($('#txtBookId').val(), 10) || 0;
            const escapeHtml = adminEscape;

            function loadDropdowns() {
                return $.get(adminUrl('BookMgmt/GetDropdownData')).then(
                    function (res) {
                        if (!res || res.ErrCode !== 1 || !res.Data) {
                            showToast((res && res.ErrDesc) || 'Không tải được dropdown', 'error');
                            return;
                        }
                        (res.Data.Categories || []).forEach(function (c) {
                            $('#ddlCategory').append(
                                '<option value="' + c.Id + '">' + escapeHtml(c.Name) + '</option>'
                            );
                        });
                        (res.Data.Publishers || []).forEach(function (p) {
                            $('#ddlPublisher').append(
                                '<option value="' + p.Id + '">' + escapeHtml(p.Name) + '</option>'
                            );
                        });
                        authorPicker.load(res.Data.Authors || []);
                    },
                    function (xhr, status, error) {
                        showToast('Lỗi tải dropdown [HTTP ' + xhr.status + ']', 'error');
                    }
                );
            }

            function loadBook() {
                if (!bookId) {
                    showToast('Thiếu ID sách cần cập nhật', 'error');
                    return;
                }
                $.ajax({
                    url: adminUrl('BookMgmt/GetBookInfo'),
                    type: 'GET',
                    data: { id: bookId },
                    success: function (res) {
                        if (res && res.ErrCode === 1 && res.Data) {
                            var d = res.Data;
                            $('#txtISBN13').val(d.ISBN13 || '');
                            $('#txtTitle').val(d.Title || '');
                            $('#ddlCategory').val(d.CategoryId || '');
                            $('#ddlPublisher').val(d.PublisherId || '');
                            $('#txtPrice').val(d.Price);
                            $('#coverPrice').val(d.CoverPrice || d.Price);
                            $('#txtStock').val(d.Stock).data('original', d.Stock);
                            $('#txtCoverUrl').val(d.CoverUrl || '');
                            $('#txtDescription').val(d.Description || '');
                            var st = d.IsDeleted ? 'deleted' : d.Active ? 'active' : 'inactive';
                            $('#ddlStatus').val(st);
                            authorPicker.restore(d.AuthorIds || []);
                            document.getElementById('btnSave').disabled =
                                document.getElementById('authorSearch').disabled;
                        } else {
                            showToast(
                                (res && res.ErrDesc ? res.ErrDesc : 'Không thể tải thông tin sách') +
                                    (res && res.ErrCode !== undefined
                                        ? ' [ErrCode: ' + res.ErrCode + ']'
                                        : ''),
                                'error'
                            );
                        }
                    },
                    error: function (xhr, status, error) {
                        showToast(
                            'Có lỗi xảy ra khi tải thông tin sách [HTTP ' + xhr.status + ' ' + error + ']',
                            'error'
                        );
                    }
                });
            }

            $('#updateBookForm').on('submit', function (e) {
                e.preventDefault();
                if ($('input[type=file]').prop('disabled')) {
                    showToast('Đang tải ảnh bìa.', 'error');
                    return;
                }
                var _st = $('#ddlStatus').val();
                var payload = {
                    txt_BookId: bookId,
                    txt_ISBN13: $.trim($('#txtISBN13').val()),
                    txt_Title: $.trim($('#txtTitle').val()),
                    coverPrice: $('#coverPrice').val(),
                    txt_Price: $('#txtPrice').val(),
                    txt_CategoryId: $('#ddlCategory').val() || null,
                    txt_PublisherId: $('#ddlPublisher').val() || null,
                    originalStock: $('#txtStock').data('original'),
                    txt_Stock: $('#txtStock').val(),
                    txt_CoverUrl: $.trim($('#txtCoverUrl').val()),
                    txt_Description: $.trim($('#txtDescription').val()),
                    chk_Active: _st !== 'inactive' && _st !== 'deleted',
                    chk_IsDeleted: _st === 'deleted',
                    txt_AuthorIds: authorPicker.value()
                };
                if (!bookId || !payload.txt_ISBN13 || !payload.txt_Title || payload.txt_Price === '') {
                    showToast('Vui lòng nhập đầy đủ thông tin sách', 'error');
                    return;
                }
                $('#btnSave').prop('disabled', true).text('Đang lưu...');
                $.ajax({
                    url: adminUrl('BookMgmt/Update'),
                    type: 'POST',
                    data: payload,
                    success: function (res) {
                        if (res && res.ErrCode === 1) {
                            showToast(res.ErrDesc || 'Cập nhật sách thành công', 'success');
                            setTimeout(function () {
                                location.href = adminReturn(adminUrl('BookMgmt/BookList'));
                            }, 700);
                        } else {
                            showToast(
                                (res && res.ErrDesc ? res.ErrDesc : 'Cập nhật sách thất bại') +
                                    (res && res.ErrCode !== undefined
                                        ? ' [ErrCode: ' + res.ErrCode + ']'
                                        : ''),
                                'error'
                            );
                        }
                    },
                    error: function (xhr, status, error) {
                        showToast(
                            'Có lỗi xảy ra khi cập nhật sách [HTTP ' + xhr.status + ' ' + error + ']',
                            'error'
                        );
                    },
                    complete: function () {
                        $('#btnSave').prop('disabled', false).text('Cập nhật');
                    }
                });
            });

            loadDropdowns().always(loadBook);
        })();
    }

    if (page === 'BookList') {
        loadAdminTable('#bookTableBody', {
            url: adminUrl('BookMgmt/GetDropdownData'),
            data: { includeAuthors: false },
            success(result) {
                if (result.ErrCode !== 1) return showToast(result.ErrDesc, 'error');
                result.Data.Categories.forEach((x) => $('#ddlCategory').append(new Option(x.Name, x.Id)));
                result.Data.Publishers.forEach((x) => $('#ddlPublisher').append(new Option(x.Name, x.Id)));
            }
        }).always(function () {
            (function () {
                var currentPage = 1,
                    sortBy = 'UpdatedAtUtc',
                    sortDir = 'desc';
                const escapeHtml = adminEscape;
                function formatPrice(v) {
                    return Number(v || 0).toLocaleString('vi-VN');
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
                    loadAdminTable('#bookTableBody', {
                        url: adminUrl('BookMgmt/GetBookList'),
                        type: 'POST',
                        data: {
                            keyword: $('#txtKeyword').val(),
                            categoryId: $('#ddlCategory').val() || null,
                            publisherId: $('#ddlPublisher').val() || null,
                            status: $('#ddlStatus').val(),
                            page: currentPage,
                            sortBy: sortBy,
                            sortDir: sortDir
                        },
                        success: function (res) {
                            if (!res || res.ErrCode !== 1 || !res.Data) {
                                var errText =
                                    (res && res.ErrDesc ? res.ErrDesc : 'Không thể tải dữ liệu') +
                                    (res && res.ErrCode !== undefined
                                        ? ' [ErrCode: ' + res.ErrCode + ']'
                                        : '');
                                $('#bookTableBody').html(
                                    '<tr><td colspan="11" class="text-center text-danger">' +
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
                            $('#bookTableBody').html(
                                '<tr><td colspan="11" class="text-center text-danger">Có lỗi xảy ra khi tải dữ liệu [HTTP ' +
                                    xhr.status +
                                    ' ' +
                                    error +
                                    ']</td></tr>'
                            );
                            $('#pagination').empty();
                            $('#pagingInfo').text('');
                        }
                    });
                }

                function renderTable(items) {
                    if (!items.length) {
                        $('#bookTableBody').html(
                            '<tr><td colspan="11" class="text-center text-muted">Không có sách phù hợp.</td></tr>'
                        );
                        return;
                    }
                    var rows = [];
                    $.each(items, function (_, item) {
                        var badge = item.IsDeleted
                            ? '<span class="badge text-bg-secondary">Đã xóa</span>'
                            : item.Active
                              ? '<span class="badge text-bg-success">Đang bán</span>'
                              : '<span class="badge text-bg-warning">Ngừng bán</span>';
                        var delBtn = item.IsDeleted
                            ? ''
                            : '<button type="button" class="btn btn-sm btn-outline-danger btn-delete" data-id="' +
                              item.BookId +
                              '" data-name="' +
                              escapeHtml(item.Title) +
                              '">Xóa</button>';
                        var cover = item.CoverUrl
                            ? '<img loading="lazy" decoding="async" src="' +
                              escapeHtml(item.CoverUrl) +
                              '" alt="" style="width:40px;height:56px;object-fit:cover;border-radius:4px;" class="border" />'
                            : '<div class="border bg-light d-flex align-items-center justify-content-center text-muted" style="width:40px;height:56px;border-radius:4px;"><i class="bi bi-image"></i></div>';
                        rows.push(
                            '<tr>' +
                                '<td>' +
                                item.BookId +
                                '</td>' +
                                '<td>' +
                                escapeHtml(item.ISBN13) +
                                '</td>' +
                                '<td>' +
                                cover +
                                '</td>' +
                                '<td>' +
                                escapeHtml(item.Title) +
                                '</td>' +
                                '<td>' +
                                escapeHtml(item.CategoryName) +
                                '</td>' +
                                '<td>' +
                                escapeHtml(item.PublisherName) +
                                '</td>' +
                                '<td class="text-end">' +
                                formatPrice(item.Price) +
                                '</td>' +
                                '<td class="text-end">' +
                                item.Stock +
                                '</td>' +
                                '<td>' +
                                badge +
                                '</td>' +
                                '<td>' +
                                escapeHtml(item.UpdatedAtUtc) +
                                '</td>' +
                                '<td><a class="btn btn-sm btn-outline-primary me-1" href="' +
                                adminUrl('BookMgmt/UpdateBook') +
                                '?id=' +
                                item.BookId +
                                '">Sửa</a>' +
                                delBtn +
                                '</td>' +
                                '</tr>'
                        );
                    });
                    $('#bookTableBody').html(rows.join(''));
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
                    $('#ddlCategory').val('');
                    $('#ddlPublisher').val('');
                    $('#ddlStatus').val('active');
                    loadData(1);
                });
                $('#txtKeyword').on('keypress', function (e) {
                    if (e.which === 13) loadData(1);
                });
                $('#ddlCategory,#ddlPublisher,#ddlStatus').on('change', function () {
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

                $('#bookTableBody').on('click', '.btn-delete', function () {
                    var id = $(this).data('id'),
                        name = $(this).data('name');
                    if (!confirm('Bạn có chắc muốn xóa sách "' + name + '"?')) return;
                    $.ajax({
                        url: adminUrl('BookMgmt/Delete'),
                        type: 'POST',
                        data: { id: id },
                        success: function (res) {
                            if (res && res.ErrCode === 1) {
                                showToast(res.ErrDesc || 'Xóa sách thành công', 'success');
                                loadData(currentPage);
                            } else {
                                showToast(
                                    (res && res.ErrDesc ? res.ErrDesc : 'Xóa sách thất bại') +
                                        (res && res.ErrCode !== undefined
                                            ? ' [ErrCode: ' + res.ErrCode + ']'
                                            : ''),
                                    'error'
                                );
                            }
                        },
                        error: function (xhr, status, error) {
                            showToast(
                                'Có lỗi xảy ra khi xóa sách [HTTP ' + xhr.status + ' ' + error + ']',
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
                let refreshTimer;
                function refreshWhenVisible() {
                    clearTimeout(refreshTimer);
                    if (!document.hidden) refreshTimer = setTimeout(() => loadData(currentPage), 150);
                }
                document.addEventListener('visibilitychange', refreshWhenVisible);
                window.addEventListener('pageshow', e => { if (e.persisted) refreshWhenVisible(); });
            })();
        });
    }

    if (page === 'AddBook') {
        (function () {
            const escapeHtml = adminEscape;
            function loadDropdowns() {
                $.get(adminUrl('BookMgmt/GetDropdownData'), function (res) {
                    if (!res || res.ErrCode !== 1 || !res.Data) {
                        showToast((res && res.ErrDesc) || 'Không tải được dữ liệu dropdown', 'error');
                        return;
                    }
                    (res.Data.Categories || []).forEach(function (c) {
                        $('#ddlCategory').append(
                            '<option value="' + c.Id + '">' + escapeHtml(c.Name) + '</option>'
                        );
                    });
                    (res.Data.Publishers || []).forEach(function (p) {
                        $('#ddlPublisher').append(
                            '<option value="' + p.Id + '">' + escapeHtml(p.Name) + '</option>'
                        );
                    });
                    authorPicker.load(res.Data.Authors || []);
                    document.getElementById('btnSave').disabled = false;
                }).fail(function (xhr, status, error) {
                    showToast('Lỗi tải dropdown [HTTP ' + xhr.status + ']', 'error');
                });
            }

            $('#addBookForm').on('submit', function (e) {
                e.preventDefault();
                if ($('input[type=file]').prop('disabled')) {
                    showToast('Đang tải ảnh bìa.', 'error');
                    return;
                }
                var authorIds = authorPicker.value();
                var payload = {
                    txt_ISBN13: $.trim($('#txtISBN13').val()),
                    txt_Title: $.trim($('#txtTitle').val()),
                    coverPrice: $('#coverPrice').val(),
                    txt_Price: $('#txtPrice').val(),
                    txt_CategoryId: $('#ddlCategory').val() || null,
                    txt_PublisherId: $('#ddlPublisher').val() || null,
                    txt_Stock: $('#txtStock').val() || 0,
                    txt_CoverUrl: $.trim($('#txtCoverUrl').val()),
                    txt_Description: $.trim($('#txtDescription').val()),
                    chk_Active: $('#chkActive').is(':checked'),
                    txt_AuthorIds: authorIds
                };
                if (!payload.txt_ISBN13 || !payload.txt_Title || payload.txt_Price === '') {
                    showToast('Vui lòng nhập ISBN, tên sách, giá', 'error');
                    return;
                }
                $('#btnSave').prop('disabled', true).text('Đang lưu...');
                $.ajax({
                    url: adminUrl('BookMgmt/Insert'),
                    type: 'POST',
                    data: payload,
                    success: function (res) {
                        if (res && res.ErrCode === 1) {
                            showToast(res.ErrDesc || 'Thêm sách thành công', 'success');
                            setTimeout(function () {
                                location.href = adminReturn(adminUrl('BookMgmt/BookList'));
                            }, 700);
                        } else {
                            showToast(
                                (res && res.ErrDesc ? res.ErrDesc : 'Thêm sách thất bại') +
                                    (res && res.ErrCode !== undefined
                                        ? ' [ErrCode: ' + res.ErrCode + ']'
                                        : ''),
                                'error'
                            );
                        }
                    },
                    error: function (xhr, status, error) {
                        showToast(
                            'Có lỗi xảy ra khi thêm sách [HTTP ' + xhr.status + ' ' + error + ']',
                            'error'
                        );
                    },
                    complete: function () {
                        $('#btnSave').prop('disabled', false).text('Lưu');
                    }
                });
            });

            loadDropdowns();
        })();
    }
})(document.currentScript.dataset.page);
