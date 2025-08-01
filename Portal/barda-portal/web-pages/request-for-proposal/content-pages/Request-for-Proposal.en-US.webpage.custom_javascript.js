$(document).ready(function () {

    $("#avtex_costproposalhasfile").closest('tr').hide();
    $("#avtex_technicalproposalhasfile").closest('tr').hide();

    // Select the target node.
    $("#SPDocuments").find(".add-folder").hide();

    var target = document.querySelector('.sharepoint-loading')
    // Create an observer instance.

    var observer = new MutationObserver(function (mutations) {
        //Remove the delete button and since that was the only option, delete the full action dropdown
        var index = $("#SPDocuments .delete-link").closest("td").index();
        $("#SPDocuments .delete-link").closest("td").each(function () {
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

        if($(".sharepoint-data").find("tr").length >= 3)
            {
                if($(".sharepoint-breadcrumbs").html().indexOf("Cost Documents") > -1)
                {
                    $("#avtex_costproposalhasfile input").eq(1).attr('checked', true)
                }
                else if($(".sharepoint-breadcrumbs").html().indexOf("Technical Documents") > -1)
                {
                    $("#avtex_technicalproposalhasfile input").eq(1).attr('checked', true)
                }
            }
    });

    // Pass in the target node, as well as the observer options.
    observer.observe(target, {
        attributes: true,
        childList: true,
        characterData: true
    });


});