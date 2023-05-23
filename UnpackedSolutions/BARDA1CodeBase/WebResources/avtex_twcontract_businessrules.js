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

function twContractFormBusinessRules(formContext) {
    LoadFormContext(formContext);
    debugger;
    formType = parentXrmPage.ui.getFormType();
    if (formType != FORM_TYPE_CREATE && formType != FORM_TYPE_QUICK_CREATE) {
        parentXrmPage.getControl("avtex_accountid").setDisabled(true);
        parentXrmPage.getControl("avtex_contractnumber").setDisabled(true);
    }
}


function twContractBusinessRules(formContext) {
    LoadFormContext(formContext);
    debugger;
    formType = parentXrmPage.ui.getFormType();
    var organization = null;
    var contract = null;
    if (formType == FORM_TYPE_CREATE || formType == FORM_TYPE_QUICK_CREATE) {
        organization = parentXrmPage.getAttribute("avtex_accountid");
        contract = parentXrmPage.getAttribute("avtex_contractnumber");
        if (organization != null && organization.getValue() != null && contract != null && contract.getValue() != null) {
            var organizationName = FetchRecord("account", removeCurlyBrackets(organization.getValue()[0].id), ["name"])["name"];
            var contractName = organizationName + " - " + contract.getValue();
            // 4018
            contractName = SanitizeSharepointName(contractName);
            //
            parentXrmPage.getAttribute("avtex_name").setValue(contractName);
        }
    }
}

function SanitizeSharepointName(name) {
    var corrected = name;

    if (corrected) {
        corrected = corrected.replaceAll('~', '');
        corrected = corrected.replaceAll('"', '');
        corrected = corrected.replaceAll('#', '');
        corrected = corrected.replaceAll('%', '');
        corrected = corrected.replaceAll('&', '');
        corrected = corrected.replaceAll('*', '');
        corrected = corrected.replaceAll(':', '');
        corrected = corrected.replaceAll('<', '');
        corrected = corrected.replaceAll('>', '');
        corrected = corrected.replaceAll('?', '');
        corrected = corrected.replaceAll('/', '');
        corrected = corrected.replaceAll('\\', '');
        corrected = corrected.replaceAll('{', '');
        corrected = corrected.replaceAll('|', '');
        corrected = corrected.replaceAll('}', '');
        corrected = corrected.replaceAll('.', '');
        corrected = corrected.replaceAll(' ', '');
    }

    return corrected;
}


function FetchRecord(entityName, entityId, fieldArray) {
    var selectFilter = "";
    if (fieldArray != null && fieldArray.length > 0) {
        for (var i = 0; i < fieldArray.length; i++) {
            selectFilter += fieldArray[i] + ",";
        }
        selectFilter = "?$select=" + selectFilter.substring(0, selectFilter.length - 1);
    }
    var fetchedRecord = null;
    var req = new XMLHttpRequest();
    req.open("GET", getClientUrl() + "/api/data/v9.1/" + FetchEntitySetName(entityName) + "(" + removeCurlyBrackets(entityId) + ")" + selectFilter, false);
    req.setRequestHeader("OData-MaxVersion", "4.0");
    req.setRequestHeader("OData-Version", "4.0");
    req.setRequestHeader("Accept", "application/json");
    req.setRequestHeader("Content-Type", "application/json; charset=utf-8");
    req.setRequestHeader("Prefer", "odata.include-annotations=\"OData.Community.Display.V1.FormattedValue\"");
    req.onreadystatechange = function () {
        if (this.readyState === 4) {
            req.onreadystatechange = null;
            if (this.status === 200) {
                fetchedRecord = JSON.parse(this.response);
            }
            else {
                console.log(this.statusText);
            }
        }
    };
    req.send();
    return fetchedRecord;
}

function FetchEntitySetName(entityName) {
    var req = new XMLHttpRequest();
    req.open("GET", getClientUrl() + "/api/data/v9.1/EntityDefinitions(LogicalName='" + entityName + "')?$select=EntitySetName", false);
    req.setRequestHeader("OData-MaxVersion", "4.0");
    req.setRequestHeader("OData-Version", "4.0");
    req.setRequestHeader("Accept", "application/json");
    req.setRequestHeader("Content-Type", "application/json; charset=utf-8");
    req.setRequestHeader("Prefer", "odata.include-annotations=\"OData.Community.Display.V1.FormattedValue\"");
    req.onreadystatechange = function () {
        if (this.readyState === 4) {
            req.onreadystatechange = null;
            if (this.status === 200) {
                var result = JSON.parse(this.response);
                entitySetName = result["EntitySetName"];
            }
            else {
                console.log(this.statusText);
            }
        }
    };
    req.send();
    return entitySetName;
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