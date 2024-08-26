// 9.0 conversion
var parentXrmPage = null;
var parentXrmPageContext = null;
var userId = null;
var entityName = "";
var entityId = "";

function formBusinessRules(formContext) {
    LoadFormContext(formContext);
    // 6991
    if (parentXrmPage.getAttribute("avtex_casetypeid") != null) { 
        parentXrmPage.getAttribute("avtex_casetypeid").setRequiredLevel("required"); 
    }
    if (parentXrmPage.getAttribute("avtex_casetypeid") != null) {
        parentXrmPage.getAttribute("avtex_casesubtypeid").setRequiredLevel("required");
    }
    if (parentXrmPage.getAttribute("prioritycode") != null) {
        parentXrmPage.getAttribute("prioritycode").setRequiredLevel("required");
    }
    if (parentXrmPage.getAttribute("avtex_categoryid") != null) {
        parentXrmPage.getAttribute("avtex_categoryid").setRequiredLevel("required");
    }
    if (parentXrmPage.getAttribute("avtex_subcategory") != null) {
        parentXrmPage.getAttribute("avtex_subcategory").setRequiredLevel("required");
    }
    if (parentXrmPage.getAttribute("avtex_casesystemimpact") != null) {
        parentXrmPage.getAttribute("avtex_casesystemimpact").setRequiredLevel("required");
    }
    if (parentXrmPage.getAttribute("description") != null) {
        parentXrmPage.getAttribute("description").setRequiredLevel("required");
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
