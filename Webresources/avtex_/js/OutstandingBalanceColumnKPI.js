/* Code to Display icon and tooltip for the grid column */
function displayRedOrGreenIconTooltip(rowData, userLCID) {
    var str = JSON.parse(rowData);
    var coldata = str.avtex_outstandingbalancedue_Value;
    var caseVal = null;
    var imgName = "";
    var tooltip = "";
    coldata = parseInt(coldata, 10);
    if (coldata == 0 || coldata == null) {
        caseVal = 1;
    } else {
        if (coldata <= 250) {
            caseVal = 2;
    } else {
            if (coldata > 205) {
                caseVal = 3;
            }
        }
    }
    switch (caseVal) {
        case 1:
            imgName = "avtex_GridViewIcon_Green_16.png";
            tooltip = "This Organization has a Zero Balance";
            break;
        case 2:
            imgName = "avtex_GridViewIcon_Yellow_16.png";
            tooltip = "This Organization has an Outstanding Balance of less than $250.00";
            break;
        case 3:
            imgName = "avtex_GridViewIcon_Red_16.png";
            tooltip = "This Organization has an Outstanding Balance over $250.00";
            break;
    }
    var resultarray = [imgName, tooltip];
    return resultarray;
}