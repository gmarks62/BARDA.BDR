$(document).ready(function () {
    if(selectorText != null)
    {
        var selector = $(selectorText);

        selector.addClass('BAAOpenPopup');
        selector.click(function () {
            var id = $(this).html().replaceAll(' ', '').replaceAll('-', '')
            var popupModal = document.getElementById(id);
            var modal = new bootstrap.Modal(popupModal);
            modal.show()
        });
    }

    

    
})