UIkit.util.on('#cart-drop', 'beforeshow', function (e) {
    $.ajax({
        type: 'POST',
        url: '/home/get-cart-dropdown',
        data: {},
        dataType: 'html',
        beforeSend: function () {
            $('#preloader').fadeIn();
        },
        success: function (r) {
            $('#cart-drop').html(r);
            $('#cart-drop .remove').on('click', function () {
                removeItem(this);
            });
            $('#basket-quantity').text($('#cart-quantity-hidden').val());
        },
        error: function (e) {
            UIkit.notification({ message: e.responseText, status: 'danger', pos: 'bottom-center', timeout: 15000 });
        },
        complete: function () {
            $('#preloader').fadeOut();
        }
    });
});
$('#cart-drop .remove').on('click', function () {
    removeItem(this);
});
function removeItem(t) {
    $.ajax({
        type: 'POST',
        url: '/home/remove-cart-item-drop',
        data: { 'id': $(t).data('id') },
        dataType: 'html',
        beforeSend: function () {
            $('#preloader').fadeIn();
        },
        success: function (r) {
            $('#cart-drop').html(r);
            $('#basket-quantity').text($('#cart-quantity-hidden').val());
        },
        error: function (e) {
            UIkit.notification({ message: e.responseText, status: 'danger', pos: 'bottom-center', timeout: 15000 });
        },
        complete: function () {
            $('#preloader').fadeOut();
        }
    });
}
$(document).click(function (e) {
    if (!$(e.target).hasClass('search-input') && !$(e.target).hasClass('search-container') && !$(e.target).hasClass('search-result')) {
        $('.search-container').fadeOut(150);
    }
});
$(document).ready(function () {
    $('.search-input').on('keyup', function () {
        clearTimeout($(this).data('timer'));
        var value = $(this).val();
        var len = value.length;
        if (len < 3) {
            $('.search-container').fadeOut(150);
        } else {
            $(this).data('timer', setTimeout(function () {
                var preloader = '<div class="uk-text-center uk-padding-small"><span uk-spinner="ratio: 2.5"></span></div>';
                $('.search-container').html(preloader);
                $('.search-container').fadeIn(150);
                $.ajax({
                    type: 'POST',
                    url: '/home/ajax-search',
                    data: 'keyword=' + value,
                    dataType: 'json',
                    success: function (r) {
                        setTimeout(function () {
                            if (r.count == 0) {
                                $('.search-container > div').html('<p class="uk-margin-remove uk-text-danger">کالایی با کلمه کلیدی <span class="uk-text-bold main-color">' + value + '</span> یافت نشد.</p>');
                            } else {
                                $('.search-container').html('<div class="uk-padding-small uk-overflow-auto search-result"><div class="uk-grid-small uk-child-width-1-1" uk-grid><div><h5 class="uk-h6 uk-text-center main-color uk-heading-divider">تعداد کالای یافت شده: <span class="uk-text-bold blue-color">' + r.count + '</span> عدد</h5></div></div></div>');
                                $.each(r.list, function (i, v) {
                                    var item = '<a href="/product/' + v.id + '" class="uk-display-block"><div class="uk-grid-small uk-grid-match" uk-grid><div class="uk-width-1-5 uk-text-center"><img class="uk-border-rounded" src="/img/product/' + v.id + '/sm-' + v.picture + '" /></div><div class="uk-width-4-5 uk-flex uk-flex-middle main-color yekan-en md">' + v.title + '</div></div></a>';
                                    $('.search-container > div > div').append(item);
                                });
                            }
                        }, 800);
                    }
                });
                console.log($('.search-input').data('timer'));
            }, 1300));
        }
    });
    //small
    $('.search-input-sm').on('keyup', function () {
        clearTimeout($(this).data('timer'));
        var value = $(this).val();
        var len = value.length;
        if (len < 3) {
            $('.search-container-sm').fadeOut(150);
        } else {
            $(this).data('timer', setTimeout(function () {
                var preloader = '<div class="uk-text-center uk-padding-small"><span uk-spinner="ratio: 2.5"></span></div>';
                $('.search-container-sm').html(preloader);
                $('.search-container-sm').fadeIn(150);
                $.ajax({
                    type: 'POST',
                    url: '/home/ajax-search',
                    data: 'keyword=' + value,
                    dataType: 'json',
                    success: function (r) {
                        setTimeout(function () {
                            if (r.count == 0) {
                                $('.search-container-sm > div').html('<p class="uk-margin-remove uk-text-danger">کالایی با کلمه کلیدی <span class="uk-text-bold main-color">' + value + '</span> یافت نشد.</p>');
                            } else {
                                $('.search-container-sm').html('<div class="uk-padding-small uk-overflow-auto search-result"><div class="uk-grid-small uk-child-width-1-1" uk-grid><div><h5 class="uk-h6 uk-text-center main-color uk-heading-divider">تعداد کالای یافت شده: <span class="samim uk-text-bold main-color">' + r.count + '</span> عدد</h5></div></div></div>');
                                $.each(r.list, function (i, v) {
                                    var item = '<a href="/product/' + v.id + '" class="uk-display-block"><div class="uk-grid-small uk-grid-match" uk-grid><div class="uk-width-1-5 uk-text-center"><img class="uk-border-rounded" src="/img/product/' + v.id + '/sm-' + v.picture + '" /></div><div class="uk-width-4-5 uk-flex uk-flex-middle main-color yekan-en md">' + v.title + '</div></div></a>';
                                    $('.search-container-sm > div > div').append(item);
                                });
                            }
                        }, 800);
                    }
                });
            }, 1100));
        }
    });
});