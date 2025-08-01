$(document).ready(function () {

    $("#avtex_technicalproposalhasfile").closest('tr').hide();
    var target = document.querySelector('.sharepoint-loading')
    // Create an observer instance.

    var observer = new MutationObserver(function (mutations) {
        //Remove the delete button and since that was the only option, delete the full action dropdown
        var index = $("#SPDocuments .delete-link").closest("td").index();
        $("#SPDocuments .delete-link").closest("td").each(function () {
            $(this).remove()
        });
        $('div.sharepoint-grid.subgrid').find("table thead th:eq(2)").remove()
 
        if($(".sharepoint-data").find("tr").length >= 2)
        {
            $("#avtex_technicalproposalhasfile input").eq(1).attr('checked', true)
        }

    });

    // Pass in the target node, as well as the observer options.
    observer.observe(target, {
        attributes: true,
        childList: true,
        characterData: true
    });


});