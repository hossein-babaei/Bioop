function uiAlert(msg, status) {
    UIkit.notification.closeAll();
    UIkit.notification({ message: msg, status: status, pos: 'bottom-right', timeout: 6000 });
}
$('.prd-color').click(function () {
    $('#color-parent').find('.prd-color').removeClass('active');
    $(this).addClass('active');
    $('#color-parent').find('input').attr('checked', false);
    $(this).find('input').attr('checked', true);

    uiAlert('رنگ ' + $(this).data('text') + ' انتخاب شد.', 'primary');
});
$('.prd-size').click(function () {
    $('#size-parent').find('.prd-size').removeClass('active');
    $(this).addClass('active');
    $('#size-parent').find('input').attr('checked', false);
    $(this).find('input').attr('checked', true);

    uiAlert('سایز ' + $(this).data('text') + ' انتخاب شد.', 'primary');
});
function addToCart(id) {
    var dataArray = $('.r').serializeArray();
    if (id == dataArray[0].value) {
        if (dataArray[1].value == 0) {
            uiAlert('لطفا رنگ مورد نظر خود را انتخاب نمائید.', 'danger');
        } else if (dataArray[2].value == 0) {
            uiAlert('لطفا سایز مورد نظر خود را انتخاب نمائید.', 'danger');
        } else {
            $('#preloader').fadeIn();
            $('.r').submit();
        }
    } else {
        uiAlert('خطای اطلاعات دریافتی. لطفا صفحه را رفرش نمائید.', 'danger');
    }
}
function share(id) {
    $('#preloader').fadeIn();
    $.post('/home/get-product-short-link', { 'id': id }, function (r) {
        if (r == false) {
            uiAlert('خطا در برقراری ارتباط با سرور. لطفا در فرصتی دیگر امتحان نمائید.', 'danger');
        } else {
            $('#share-modal input').val(r);
            UIkit.modal('#share-modal').show();
        }
    }, 'json').then(function () {
        $('#preloader').fadeOut();
    });
}
function copy() {
    $('#share-modal input').select();
    document.execCommand("copy");
    uiAlert('کپی شد.', 'primary');
}
function addToWish(id, btn) {
    $('#preloader').fadeIn();
    $.post('/home/add-to-wish', { 'productId': id }, function (r) {
        if (r.status == 'success') {
            $(btn).addClass('red-color2');
            $(btn).removeAttr('onclick');
        }
        uiAlert(r.msg, r.status);
    }, 'json').then(function () {
        $('#preloader').fadeOut();
    });
}