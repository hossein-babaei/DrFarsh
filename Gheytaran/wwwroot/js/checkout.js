$('.address').change(function () {
    var tag = $(this);
    $('#preloader').fadeIn();
    $.post('/home/set-cart-address', { 'id': $(tag).val(), 'oId': $('#cartId').val() }, function (r) {
        UIkit.notification.closeAll();
        UIkit.notification({ message: r.msg, status: r.status, pos: 'bottom-center', timeout: 10000 });
    }, 'json').then(function () {
        $('#preloader').fadeOut();
    });
});
function checkCode(t) {
    var code = $(t).parents('.pr').find('input').val();
    if (code.length == 0) {
        UIkit.notification.closeAll();
        UIkit.notification({ message: 'لطفا کد را وارد نمائید.', status: 'danger', pos: 'bottom-center', timeout: 10000 });
    } else {
        $('#preloader').fadeIn();
        $.post('/home/check-promo-code', { 'code': code }, function (r) {
            UIkit.notification.closeAll();
            UIkit.notification({ message: r.msg, status: r.status, pos: 'bottom-center', timeout: 10000 });
            if (r.status == "success") {
                $('#append1').append('<li class="uk-grid-small uk-child-width-1-2" data-uk-grid><div><span class="sm uk-text-bold">کد تخفیف</span></div><div><div class="uk-text-left uk-text-muted">' + r.codeAmount + ' <span class="xxs">' + r.codeUnit + '</span></div></div></li>');
                $('#append2').html('<div class="uk-text-left">' + r.paymentAmount + ' <span class="xxs">تومان</span></div>');
                $('#promo-section').fadeOut();
            }
        }, 'json').then(function () {
            $('#preloader').fadeOut();
        });
    }
}