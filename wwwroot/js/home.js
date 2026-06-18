var exp = $('#special-offer').data('expire');
$('#clock').countdown(exp, function (event) {
    var format = '<span class="clk-num hour" title="ساعت">%H</span><span class="clk-num minute" title="دقیقه">%M</span><span class="clk-num second" title="ثانیه">%S</span>';
    if (event.offset.totalDays > 0) {
        format = '<span class="clk-num day" title="روز">%d</span>' + format;
    }
    if (event.offset.weeks > 0) {
        format = '<span class="clk-num week" title="هفته">%w</span>' + format;
    }
    $(this).html(event.strftime(format));
});