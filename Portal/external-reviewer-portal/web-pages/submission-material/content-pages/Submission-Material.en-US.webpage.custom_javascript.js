$(document).ready(function () {

    var target = document.querySelector('.sharepoint-loading')
    // Create an observer instance.

    var observer = new MutationObserver(function (mutations) {
        
        //Remove Specific Folders
        $(".sharepoint-data").find("tr").each(function(index, element) {
            if($(element).attr("data-folderpath") == "/FP Review" || $(element).attr("data-folderpath") == "/Invite Letter" || $(element).attr("data-folderpath") == "/SSA Briefing" || $(element).attr("data-folderpath") == "/TEP" || $(element).attr("data-folderpath") == "/Supplemental FP" || $(element).attr("data-folderpath") == "/Abstract Documents" || $(element).attr("data-folderpath") == "/Conflict of Interest")
            {
                $(element).remove();
            }
        });
    });

    // Pass in the target node, as well as the observer options.
    observer.observe(target, {
        attributes: true,
        childList: true,
        characterData: true
    });


});