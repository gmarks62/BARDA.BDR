$(document).ready(function () {

<<<<<<<< HEAD:Portal/.paportal/barda-portal/web-pages/market-research-abstract/content-pages/Market-Research-Abstract.en-US.webpage.custom_javascript.js
    $("#avtex_technicalproposalhasfile").closest('tr').hide();

    // Select the target node.
    $("#SPDocuments").find(".add-folder").hide();
========
    $("#avtex_costproposalhasfile").closest('tr').hide();
    $("#avtex_technicalproposalhasfile").closest('tr').hide();

    // Select the target node.
    $("#SPDocuments").find(".add-folder").hide();  
>>>>>>>> 97ac297afccec7cf86ead94251168368f045db8f:Portal/barda-portal/web-pages/baa-proposal/content-pages/BAA-Proposal.en-US.webpage.custom_javascript.js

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
<<<<<<<< HEAD:Portal/.paportal/barda-portal/web-pages/market-research-abstract/content-pages/Market-Research-Abstract.en-US.webpage.custom_javascript.js
            if($(".sharepoint-breadcrumbs").html().indexOf("Technical Proposal") > -1)
========
            if($(".sharepoint-breadcrumbs").html().indexOf("Cost Proposal") > -1)
            {
                $("#avtex_costproposalhasfile input").eq(1).attr('checked', true)
            }
            else if($(".sharepoint-breadcrumbs").html().indexOf("Technical Proposal") > -1)
>>>>>>>> 97ac297afccec7cf86ead94251168368f045db8f:Portal/barda-portal/web-pages/baa-proposal/content-pages/BAA-Proposal.en-US.webpage.custom_javascript.js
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