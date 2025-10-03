var parentXrmPage = null;
var parentXrmPageContext = null;
var userId = null;
var entitySetName = "";
var entityName = "";
var entityId = "";
 
var formType = null;
var FORM_TYPE_CREATE = 1;
var FORM_TYPE_UPDATE = 2;
var FORM_TYPE_READ_ONLY = 3;
var FORM_TYPE_DISABLED = 4;
var FORM_TYPE_QUICK_CREATE = 5;
var FORM_TYPE_BULK_EDIT = 6;
 
/**
* Disables certain fields when not in create/quick-create.
*/
function twContractFormBusinessRules(formContext) {
    LoadFormContext(formContext);
    formType = parentXrmPage.ui.getFormType();
 
    if (formType !== FORM_TYPE_CREATE && formType !== FORM_TYPE_QUICK_CREATE) {
        var acctCtrl = parentXrmPage.getControl("avtex_accountid");
        var contractCtrl = parentXrmPage.getControl("avtex_contractnumber");
 
        if (acctCtrl) acctCtrl.setDisabled(true);
        if (contractCtrl) contractCtrl.setDisabled(true);
    }
}
 
function LoadFormContext(formContext) {
    if (!parentXrmPage) {
        if (formContext && typeof formContext.getFormContext === "function") {
            parentXrmPage = formContext.getFormContext();
        } else {
            parentXrmPage = formContext || null;
        }
    }
 
    if (!parentXrmPageContext) {
        if (typeof Xrm !== "undefined" &&
            Xrm.Utility &&
            typeof Xrm.Utility.getGlobalContext === "function") {
            parentXrmPageContext = Xrm.Utility.getGlobalContext();
            userId = parentXrmPageContext.userSettings.userId;
        }
    }
}