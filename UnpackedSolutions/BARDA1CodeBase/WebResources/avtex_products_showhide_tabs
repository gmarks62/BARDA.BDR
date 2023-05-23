function hideCISTab(execContext) {
    var formContext = execContext.getFormContext();
    var tabObj = formContext.ui.tabs.get("CIS_Change_Request");
    var modType = formContext.getAttribute("avtex_modificationtype").getValue();
    switch (parseInt(modType, 10)) {
        case 3:
            tabObj.setVisible(true);
            break;
        default:
            tabObj.setVisible(false);
            break;
    }
}