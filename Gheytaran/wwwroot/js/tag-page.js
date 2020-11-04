var width = window.innerWidth;
if (width > 960) {
    var sidebar = new StickySidebar('#sidebar', {
        containerSelector: '#main-content',
        innerWrapperSelector: '#sidebar-inner',
        topSpacing: 30,
        bottomSpacing: 0
    });
}
function uncheckAll() {
    var w = $('.ch');
    for (var i = 0; i < w.length; i++) {
        if (w[i].type == 'checkbox') {
            w[i].checked = false;
        }
    }
} 
function remove(i) {
    if (i == 0) {
        $('#prepend').remove();
        $('#side-grid').addClass('none');
        $('.ch').prop('checked', false);
    } else {
        $('#tag-' + i).remove();
        $('#val-' + i).prop('checked', false);
        if ($('#prepend .body .filter-badge').length == 0) {
            $('#prepend').remove();
            $('#side-grid').addClass('none');
        }
    }
    if (width > 960) {
        search();
    }
}
function goUp() {
    $('html, body').animate({
        scrollTop: 0
    }, 500);
}
$('.ch').change(function () {
    var id = $(this).data('id');
    var value = $(this).data('value');
    var parent = $(this).parents('#side-grid');
    var isChecked = $(this)[0].checked;
    if (isChecked) {
        if (parent.hasClass('none')) {
            parent.prepend('<div id="prepend"><div class="bg-w rad-ten uk-padding-small uk-box-shadow-small"><div class="head uk-clearfix"><h5 class="uk-float-right sm main-color">فیلتر های انتخاب شده</h5><a class="uk-float-left main-color" onclick="remove(0)" uk-icon="icon: trash"></a></div><div class="body uk-position-relative uk-grid-small uk-child-width-auto" uk-grid></div></div></div>');
            parent.removeClass('none');
        }
        var tag = '<div id="tag-' + id + '"><span class="filter-badge rad-ten uk-box-shadow-small"><span>' + value + '</span><i onclick="remove(' + id + ')" role="button" uk-icon="icon: close; ratio:0.5"></i></span></div>';
        $('#prepend .body').append(tag);
    } else {
        $('#tag-' + id).remove();
        var count = $('#prepend .body .filter-badge').length;
        if (count == 0) {
            parent.find('#prepend').remove();
            parent.addClass('none');
        }
    }
    if (width > 960) {
        search();
    }
})
function search() {
    $.ajax({
        type: 'POST',
        url: '/products/' + $('#search-page input[name=key]').val(),
        data: $('#search-page').serialize(),
        dataType: 'html',
        beforeSend: function () {
            $('#preloader').fadeIn();
        },
        success: function (r) {
            $('#content #append').html(r);
            var count = $('#total-count').val();
            $('#prd-count').text('(' + count + ')');
        },
        error: function (e) {
            UIkit.notification({ message: e.responseText, status: 'danger', pos: 'bottom-center', timeout: 15000 });
        },
        complete: function () {
            $('#preloader').fadeOut();
            if (width < 960) {
                setTimeout(function () {
                    $('#sidebar').fadeOut();
                    $('#hb-sort').fadeOut();
                }, 200);
            }
        }
    });
}
function toggleFilter() {
    $('#sidebar').fadeToggle();
}
function toggleSort() {
    $('#hb-sort').fadeToggle();
}
$('#hb-sort:not(.disabled) .sort-badge').on('click', function () {
    $('#hb-sort .sort-badge').removeClass('hb');
    $(this).addClass('hb');
    $('#hb-sort input[name=sort]').val($(this).data('value'));
    search();
});
$(document).ready(function () {
    uncheckAll();
});
var sliderMax = $('#slider').data('max');
$('#slider').slider({
    max: sliderMax,
    min: 0,
    values: [0, sliderMax],
    step: parseFloat(sliderMax) / 20,
    range: true,
    change: function (event, ui) {
        var values = $('#slider').slider('values');
        $('#minimum-price').text(values[0].formatMoney(0, '.', ','));
        $('#maximum-price').text(values[1].formatMoney(0, '.', ','));
        $('input[name=min]').val(values[0]);
        $('input[name=max]').val(values[1]);
    }
});
$('#search-page').on('submit', function (e) {
    e.preventDefault();
    search();
});