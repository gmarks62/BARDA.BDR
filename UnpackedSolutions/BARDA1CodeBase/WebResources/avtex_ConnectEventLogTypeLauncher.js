// 9.0 conversion
var parentXrmPage = null;
var parentXrmPageContext = null;
var userId = null;
var entityName = "";
var entityId = "";



function LaunchConnectionsQuickCreate(formContext, currentId) {
    debugger;
    LoadFormContext(formContext);
    entityName = formContext._entityName;
    entityId = removeCurlyBrackets(currentId);
    userId = removeCurlyBrackets(userId);
    var fromEntity = {};
    fromEntity.entityType = entityName;
    fromEntity.id = entityId;
    //  formType: 2 , , formId: quickFormId
    Xrm.Navigation.navigateTo(
        { pageType: "entityrecord", entityName: "connection", createFromEntity: fromEntity },
        { target: 2, position: 2, width: {value:20, unit:"%"}}
    ).then(onSuccessfulCreation);
}

function onSuccessfulCreation() {
    parentXrmPage.data.refresh();
}




function removeCurlyBrackets(stringToClean) {
    if (stringToClean != null && stringToClean != "") {
        return stringToClean.replace("{", "").replace("}", "");
    }
}

function getClientUrl() {
    //Get the organization URL
    return parentXrmPageContext.getClientUrl();
}

function LoadFormContext(formContext) {
    if (parentXrmPage == null) {
        // For 9.0 and webresources
        if (typeof formContext != "undefined") {
            if (typeof formContext.getFormContext != "undefined") {
                parentXrmPage = formContext.getFormContext();
            } else {
                parentXrmPage = formContext;
            }
        } else if (typeof parent.Xrm != "undefined") {
            parentXrmPage = parent.Xrm.Page;
        } else {
            parentXrmPage = window.top.opener.Xrm.Page;
        }
        if (typeof parent.Xrm != "undefined" &&
            typeof parent.Xrm.Utility != "undefined" &&
            typeof parent.Xrm.Utility.getGlobalContext != "undefined") {
            // 9.0 +
            parentXrmPageContext = parent.Xrm.Utility.getGlobalContext();
            userId = parentXrmPageContext.userSettings.userId;
        } else if (parentXrmPage.context) {
            //pre 9.0
            parentXrmPageContext = parentXrmPage.context;
            userId = parentXrmPageContext.getUserId();
        }
    }
}
