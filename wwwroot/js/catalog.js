var width = window.innerWidth;
if (width > 960) {
    var sidebar = new StickySidebar('#sidebar', {
        containerSelector: '#main-content',
        innerWrapperSelector: '#sidebar-inner',
        topSpacing: 100,
        bottomSpacing: 40
    });
}
function preloader() {
    $('#preloader').fadeToggle(200);
}
function search() {
    preloader();
    var data = $('#sidebar form').serialize();
    $.ajax({
        type: 'POST',
        url: '/home/filter-product',
        data: data,
        dataType: 'html',
        success: function (r) {
            $('#content').html(r);
        }
    }).then(function () {
        preloader();
        if (width < 960) {
            setTimeout(function () {
                $('#sidebar').fadeOut();
            }, 200);
        }
    });
}
function toggleMenu() {
    $('#sidebar').fadeToggle();
}
$(document).ready(function () {
    $('#sidebar form').submit(function (e) {
        e.preventDefault();
        search();
    });
});