$(document).ready(function () {
    //For any SharePoint Subgrid, remove "New Folder" functionality
    $(".sharepoint-grid").find(".add-folder").hide();

    var actions = $(".actions").clone();
    $(".tab").prepend(actions);
});  