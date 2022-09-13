$(document).ready(function () {

    // Select the target node.
    $("#SPDocuments").find(".add-folder").hide();
    $("#UpdateButton").hide();


    var target = document.querySelector('.sharepoint-loading')
    // Create an observer instance.

    var observer = new MutationObserver(function (mutations) {
        //Remove the delete button and since that was the only option, delete the full action dropdown
        var index = $(".delete-link").closest("td").index();
        $(".delete-link").closest("td").each(function () {
            $(this).remove()
        });
        $('div.sharepoint-grid.subgrid').find("table thead th:eq(2)").remove()

        //Remove the "New folder" button when at root
        if ($('div.sharepoint-grid.subgrid').attr("data-folderpath") == undefined || $('div.sharepoint-grid.subgrid').attr("data-folderpath") == '') {
            $("#SPDocuments").find(".add-folder").hide();
            $("#SPDocuments").find(".add-file").hide();
        }
        else {
            //$("#SPDocuments").find(".add-folder").show();
            $("#SPDocuments").find(".add-file").show();
        }
        $(".sp-item[data-foldername='\"/\"']").find(".sharepoint-custom-underline").html("<span>Up to All Folders</span>")
    });

    // Pass in the target node, as well as the observer options.
    observer.observe(target, {
        attributes: true,
        childList: true,
        characterData: true
    });


});