/* Code to Display icon and tooltip for the grid column */
function displayStatusIconTooltip(rowData, userLCID) {
    var str = JSON.parse(rowData);
    var coldata = str.avtex_duedatestatus_Value;
    var imgName = "";
    var tooltip = "";
    switch(coldata) {
        case 1:
            imgName = "Avtex_GridViewIcon_Green_16.png";
            tooltip = "Request is In-Progess with Compliance";
            break;
        case 2:
            imgName = "Avtex_GridViewIcon_Yellow_16.png";
            tooltip = "Request is In-Progess and Nearing Non-compliance";
            break;
        case 3:
            imgName = "Avtex_GridViewIcon_Red_16.png";
            tooltip = "Request is In-Progess and Non-compliant";
            break;
        default:
            imgName = "Avtex_GridViewIcon_Green_16.png";
            tooltip = "Request is In-Progess with Compliance";
            break;
    }
    var resultarray = [imgName, tooltip];
    return resultarray;
}