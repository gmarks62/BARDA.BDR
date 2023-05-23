function displayStatusIcon(rowData, userLCID) {
    var data = JSON.parse(rowData);

    var completeStatus = data.av_iscompleted;
    // 
    if (data.av_currentlyactive == "Yes") {
        completeStatus = "Currently Active";
    }

    //
    var started;
    if (data.av_datestarted) {
        started = new Date(data.av_datestarted).getTime();
    }
    var deadline;
    if (data.av_deadline) {
        deadline = new Date(data.av_deadline).getTime();
    }
    //alert(rowData);
    //alert(currentStatus);
    //alert(dueDate);
    var icon = "av_inprogress.ico"; // yellow
    var tooltip = "Not started";
    //
    switch (completeStatus) {

        case "Acceptable":
        case "Yes":
            icon = "av_complete.ico"; // green
            tooltip = "Acceptable";
            break;
        case "Currently Active":
            if (started != null && deadline != null && Date.now() > deadline) {
                icon = "av_overdue.ico";
                tooltip = "Overdue";
            }
            if (started != null && deadline != null && Date.now() <= deadline) {
                icon = "av_underconstruction.png";
                tooltip = "In Progress";
            }
            break;
        case "Unacceptable":
        case "No":
            icon = "av_overdue.ico";
            tooltip = "Unacceptable";
            break;
    }
    //
    var selectedIcon = [icon, tooltip];
    return selectedIcon;
}
