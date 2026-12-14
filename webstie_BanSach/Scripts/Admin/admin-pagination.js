function adminPages(selector, page, total, size, change) {
    const pages = Math.max(1, Math.ceil(total / size));
    const list = $(selector).empty();
    page = Math.max(1, Math.min(page, pages));
    function add(number, text) {
        const current = number === page;
        const blocked = number < 1 || number > pages;
        const item = $('<li class="page-item">')
            .toggleClass('disabled', blocked)
            .toggleClass('active', current)
            .appendTo(list);
        $('<button type="button" class="page-link">')
            .text(text)
            .prop('disabled', blocked || current)
            .attr('aria-current', current ? 'page' : null)
            .on('click', () => change(number))
            .appendTo(item);
    }
    add(page - 1, 'Trước');
    for (let i = Math.max(1, page - 2); i <= Math.min(pages, page + 2); i++) add(i, i);
    add(page + 1, 'Sau');
}

function adminPaging(data, change) {
    const page = data.CurrentPage || data.Page || 1;
    $('#pagingInfo').text('Tổng: ' + data.TotalRecords + ' | Trang ' + page + '/' + (data.TotalPages || 1));
    adminPages('#pagination', page, data.TotalRecords, data.PageSize || 10, change);
}
