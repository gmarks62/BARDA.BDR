/* Code to Display icon and tooltip for the grid column */
function displayIconTooltip(rowData, userLCID) {
    var str = JSON.parse(rowData);
    var coldata = str.new_intakemethod_Value;
    var imgName = "";
    var tooltip = "";
    switch (coldata) {
        case 1:
            imgName = "Avtex_KPI_Icon_Portal_16.png";
            tooltip = "Portal Request";
            break;
        case 2:
            imgName = "Avtex_KPI_Icon_Phone_16.png";
            tooltip = "Phone Call Request";
            break;
        case 3:
            imgName = "Avtex_KPI_Icon_Email_16.png";
            tooltip = "Email Request";
            break;
        case 4:
            imgName = "Avtex_KPI_Icon_Letter_16.png";
            tooltip = "Letter Request";
            break;
        case 5:
            imgName = "Avtex_KPI_Icon_Walkin_16.png";
            tooltip = "Walk-in Request";
            break;
        case 6:
            imgName = "Avtex_KPI_Icon_Other_16.png";
            tooltip = "Other Request";
            break;
    }
    var resultarray = [imgName, tooltip];
    return resultarray;
}