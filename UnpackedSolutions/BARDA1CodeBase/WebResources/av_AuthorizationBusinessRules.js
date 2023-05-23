// 9.0 conversion
var parentXrmPage = null;
var parentXrmPageContext = null;
var userId = null;
var entitySetName = "";
var entityName = "";
var entityId = "";

function dispositionBusinessRule(formContext) {
    LoadFormContext(formContext);
    var isLaunchedByWorkflowTemplate = true;
    if (parentXrmPage.getAttribute("av_workflowtemplateid").getValue() == null) {
        isLaunchedByWorkflowTemplate = false;
    }
    if (isLaunchedByWorkflowTemplate) {
        parentXrmPage.getAttribute("av_dispositionstatus").setRequiredLevel("required");
        parentXrmPage.getControl("av_dispositionstatus").setVisible(true);
    }
    else {
        parentXrmPage.getAttribute("av_dispositionstatus").setRequiredLevel("none");
        parentXrmPage.getControl("av_dispositionstatus").setVisible(false);
    }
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
