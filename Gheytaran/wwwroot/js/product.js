new Swiper('#img-container .swiper-container', {
    loop: false,
    lazy: true,
    centeredSlides: false,
    grabCursor: true,
    scrollbar: {
        el: '.swiper-scrollbar',
        hide: true,
    },
    breakpoints: {
        1200: {
            slidesPerGroup: 1,
            slidesPerView: 4,
            spaceBetween: 25,
        },
        960: {
            slidesPerGroup: 1,
            slidesPerView: 3,
            spaceBetween: 20,
        },
        640: {
            slidesPerGroup: 1,
            slidesPerView: 4,
            spaceBetween: 15,
        },
        320: {
            slidesPerGroup: 1,
            slidesPerView: 2,
            spaceBetween: 20,
        }
    }
});
new Swiper('#related .swiper-container', {
    speed: 800,
    lazy: true,
    loop: false,
    centeredSlides: false,
    grabCursor: true,
    breakpoints: {
        1300: {
            slidesPerGroup: 4,
            slidesPerView: 5,
            spaceBetween: 35,
        },
        1200: {
            slidesPerGroup: 4,
            slidesPerView: 5,
            spaceBetween: 25,
        },
        960: {
            slidesPerGroup: 3,
            slidesPerView: 4,
            spaceBetween: 30,
        },
        640: {
            slidesPerGroup: 2,
            slidesPerView: 3,
            spaceBetween: 25,
        },
        550: {
            speed: 300,
            slidesPerGroup: 2,
            slidesPerView: 2,
            spaceBetween: 60,
        },
        420: {
            speed: 300,
            slidesPerGroup: 2,
            slidesPerView: 2,
            spaceBetween: 15,
        },
        320: {
            speed: 300,
            slidesPerGroup: 2,
            slidesPerView: 2,
            spaceBetween: 10,
        }
    },
    navigation: {
        nextEl: '#related .swiper-button-next',
        prevEl: '#related .swiper-button-prev',
    }
});
new Swiper('#brands .swiper-container', {
    speed: 800,
    preloadImages: false,
    lazy: true,
    loop: true,
    autoplay: {
        delay: 5000,
        disableOnInteraction: false,
    },
    breakpoints: {
        1300: {
            slidesPerGroup: 1,
            slidesPerView: 5,
            spaceBetween: 35,
        },
        1200: {
            slidesPerGroup: 1,
            slidesPerView: 5,
            spaceBetween: 25,
        },
        960: {
            slidesPerGroup: 1,
            slidesPerView: 4,
            spaceBetween: 30,
        },
        640: {
            slidesPerGroup: 1,
            slidesPerView: 3,
            spaceBetween: 25,
        },
        550: {
            speed: 300,
            slidesPerGroup: 1,
            slidesPerView: 2,
            spaceBetween: 60,
        },
        420: {
            speed: 300,
            slidesPerGroup: 1,
            slidesPerView: 2,
            spaceBetween: 15,
        },
        320: {
            speed: 300,
            slidesPerGroup: 1,
            slidesPerView: 2,
            spaceBetween: 10,
        }
    }
});
var prdId = $('#product-id').val();
$(document).on('contextmenu', function (e) {
    e.preventDefault();
});
$(document).ready(function () {
    if (window.innerWidth > 960) {
        //var h = 0;
        //setTimeout(function () {
        //    h = $('#prd-detail').height();
        //}, 20)
        //setTimeout(function () {
        //    $('.pg-side-left > div').height(h);
        //    $('#img-container').css('max-height', h);
        //    $('#img-container').mCustomScrollbar({
        //        theme: "dark-thin",
        //        autoHideScrollbar: true
        //    });
        //}, 30);
        $("#main-img").elevateZoom({
            zoomWindowPosition: 10,
            zoomWindowOffetx: -30,
            zoomWindowFadeIn: 300,
            zoomWindowFadeOut: 300,
            lensFadeIn: 300,
            lensFadeOut: 300,
            borderSize: 3,
            borderColour: '#0d7d7e',
            easing: true,
            easingDuration: 1000,
            cursor: 'crosshair'
        });
    }
});
function share(id) {
    $('#preloader').fadeIn();
    $.post('/home/get-product-short-link', { 'id': id }, function (r) {
        if (r == false) {
            UIkit.notification({ message: 'خطا در برقراری ارتباط با سرور. لطفا در فرصتی دیگر امتحان نمائید.', status: 'danger', pos: 'bottom-center', timeout: 15000 });
        } else {
            $('#share-modal input').val(r);
            UIkit.modal('#share-modal').show();
        }
    }, 'json').then(function () {
        $('#preloader').fadeOut();
    });
}
$('.size-picker').on('click', function () {
    var id = $(this).data('var-id');
    var price = $(this).data('price');
    var stock = $(this).data('stock');
    var discountRate = $(this).data('discount');
    var discount = 0;
    $('.size-picker').removeClass('active');
    $(this).addClass('active');
    if (window.innerWidth > 960) {
        var t = '';
        if (stock <= 0) {
            t = '<div class="out-of-stock rad-ten"><div class="uk-heading-line uk-text-center"><span class="main-color">اتمام موجودی</span></div><p class="xs uk-text-justify">متاسفانه این کالا با ابعاد انتخابی در حال حاضر موجود نیست. می‌توانید <strong>ابعاد را تغییر دهید</strong> یا از طریق لیست پایین صفحه، از محصولات مشابه این کالا دیدن نمایید </p></div>';
            $('#price-section-md .uk-button').addClass('uk-hidden');
        } else {
            if (discountRate > 0 && discountRate < 100) {
                discount = price * discountRate / 100;
                let finalPrice = price - discount;
                t = '<div class="uk-text-left"><span class="uk-text-muted uk-text-light price line-through">' + price.formatMoney(0, '.', ',') + ' </span><span class="off-badge">' + discountRate + '%</span></div><p class="main-color uk-text-bold uk-text-left uk-margin-small-top xl"><span>' + finalPrice.formatMoney(0, '.', ',') + ' </span><span>تومان</span></p>';
            } else {
                t = '<p class="main-color uk-text-bold uk-text-left xl"><span>' + price.formatMoney(0, '.', ',') + ' </span><span>تومان</span></p>';
            }
            $('#price-section-md .uk-button').removeClass('uk-hidden');
        }
        $('#price-section-md > div').html(t);
        $('#price-section-md .uk-button').data('id', id);
    } else {
        var t = '';
        if (stock <= 0) {
            t = '<div class="out-of-stock rad-ten"><div class="uk-heading-line uk-text-center"><span class="main-color">اتمام موجودی</span></div><p class="xs uk-text-justify">متاسفانه این کالا با ابعاد انتخابی در حال حاضر موجود نیست. می‌توانید <strong>ابعاد را تغییر دهید</strong> یا از طریق لیست پایین صفحه، از محصولات مشابه این کالا دیدن نمایید </p></div>';
            $('.cart-btn-sm').addClass('uk-hidden');
        } else {
            if (discountRate > 0 && discountRate < 100) {
                discount = price * discountRate / 100;
                let finalPrice = price - discount;
                t = '<div class="uk-text-center"><span class="uk-text-muted uk-text-light price line-through">' + price.formatMoney(0, '.', ',') + ' </span><span class="off-badge">' + discountRate + '%</span></div><p class="main-color uk-text-bold uk-text-center uk-margin-small-top xl"><span>' + finalPrice.formatMoney(0, '.', ',') + ' </span><span>تومان</span></p>';
            } else {
                t = '<p class="main-color uk-text-bold uk-text-center xl"><span>' + price.formatMoney(0, '.', ',') + ' </span><span>تومان</span></p>';
            }
            $('.cart-btn-sm').removeClass('uk-hidden');
        }
        $('#price-section-sm').html(t);
        $('.cart-btn-sm .uk-button').data('id', id);
    }
});
$('#tab-container .tab').on('click', function () {
    var t = this;
    var i = $(this).data('index');
    if (i == 1) {
        var swTag = $('#hb-switcher > div[data-index="' + i + '"]');
        if (!swTag.hasClass('loaded')) {
            $.ajax({
                type: 'POST',
                url: '/home/get-product-specs',
                data: { 'id': prdId },
                dataType: 'html',
                beforeSend: function () {
                    $('#preloader').fadeIn();
                },
                success: function (r) {
                    swTag.html(r);
                    swTag.addClass('loaded');
                },
                error: function (e) {
                    UIkit.notification({ message: e.responseText, status: 'danger', pos: 'bottom-center', timeout: 15000 });
                    swTag.html(e.responseText);
                },
                complete: function () {
                    $('#preloader').fadeOut();
                    switchTab(t, i);
                }
            });
        } else {
            switchTab(t, i);
        }
    } else if (i == 2) {
        var swTag = $('#hb-switcher > div[data-index="' + i + '"]');
        if (!swTag.hasClass('loaded')) {
            $.ajax({
                type: 'POST',
                url: '/home/get-product-comment',
                data: { 'id': prdId },
                dataType: 'html',
                beforeSend: function () {
                    $('#preloader').fadeIn();
                },
                success: function (r) {
                    swTag.html(r);
                    swTag.addClass('loaded');
                },
                error: function (e) {
                    UIkit.notification({ message: e.responseText, status: 'danger', pos: 'bottom-center', timeout: 15000 });
                    swTag.html(e.responseText);
                },
                complete: function () {
                    $('#preloader').fadeOut();
                    switchTab(t, i);
                }
            });
        } else {
            switchTab(t, i);
        }
    } else {
        switchTab(t, i);
    }
});
function switchTab(t, i) {
    $('#hb-switcher > div').removeClass('hb');
    $('#tab-container .tab').removeClass('hb');
    $('#hb-switcher > div[data-index="' + i + '"]').addClass('hb');
    $(t).addClass('hb');
    UIkit.scroll($(t), { offset: 50 }).scrollTo('#tab-container');
    if (i == 2) {
        $('#stars').jsRapStar({ enabled: false, length: 5, colorFront: '#ffc600', colorBack: '#aaa' });
        $.each($('.box-cmnt .star'), function () {
            $(this).jsRapStar({ enabled: false, length: 5, colorFront: '#ffc600', colorBack: '#aaa', starHeight: 24 });
        });
    }
}
function copy() {
    $('#share-modal input').select();
    document.execCommand("copy");
    UIkit.notification({
        message: 'لینک کپی شد.',
        status: 'primary',
        pos: 'bottom-center',
        timeout: 800
    });
}
function share(id) {
    $('#preloader').fadeIn();
    $.post('/home/get-product-short-link', { 'id': prdId }, function (r) {
        if (r == false) {
            UIkit.notification({
                message: 'خطا در برقراری ارتباط با سرور. لطفا در فرصتی دیگر امتحان نمائید.',
                status: 'danger',
                pos: 'bottom-center',
                timeout: 15000
            });
        } else {
            $('#share-modal input').val(r);
            UIkit.modal('#share-modal').show();
        }
    }, 'json').then(function () {
        $('#preloader').fadeOut();
    });
}
function addToWish(btn) {
    $('#preloader').fadeIn();
    $.post('/home/add-to-wish', { 'productId': prdId }, function (r) {
        if (r.status == 'success') {
            $(btn).addClass('main-color');
            $(btn).removeAttr('onclick');
        }
        UIkit.notification({
            message: r.msg,
            status: r.status,
            pos: 'bottom-center',
            timeout: 12000
        });
    }, 'json').then(function () {
        $('#preloader').fadeOut();
    });
}
function addToCart(t) {
    $('#preloader').fadeIn();
    var form = $('#atc-form');
    form.html('<input type="hidden" name="id" value="' + prdId + '" /><input type="hidden" name="variantId" value="' + $(t).data('id') + '" />');
    form.submit();
}