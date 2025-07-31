function displayActiveIcon(rowData, userLCID) {
    var data = JSON.parse(rowData);
    var icon = "avtex_white_16.png";
    var tooltip = "";
    //
    if (data.av_currentlyactive == "Yes") {
        icon = "avtex_right_arrow_16.png";
        tooltip = "Active";
    }
    //
    var selectedIcon = [icon, tooltip];
    return selectedIcon;
}