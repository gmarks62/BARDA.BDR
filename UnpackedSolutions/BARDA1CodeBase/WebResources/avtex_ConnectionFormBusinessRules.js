// 9.0 conversion
var parentXrmPage = null;
var parentXrmPageContext = null;
var userId = null;
var entityName = "";
var entityId = "";

var FORM_TYPE_CREATE = 1;
var FORM_TYPE_UPDATE = 2;
var FORM_TYPE_READ_ONLY = 3;
var FORM_TYPE_DISABLED = 4;
var FORM_TYPE_QUICK_CREATE = 5;
var FORM_TYPE_BULK_EDIT = 6;

function ConnectionBusinessRules(formContext) {
    LoadFormContext(formContext);
    debugger;
    var formType = parentXrmPage.ui.getFormType();
    if (formType == FORM_TYPE_CREATE) {
        var connectFrom = parentXrmPage.getAttribute("record1id");
        if (connectFrom != null && (connectFrom.getValue()[0].entityType == "avtex_costproposal" ||
            connectFrom.getValue()[0].entityType == "avtex_technicaldocument" ||
            connectFrom.getValue()[0].entityType == "avtex_eventlogtype")) {
            // clear connectTo value (there's a bug in Dynamics, when the createFromEntity parameter is used, it populates BOTH sides of the connection with the same value)
            parentXrmPage.getAttribute("record2id").setValue(null);
            // filter target connection entities to systemuser only
            var allowedConnection = ["systemuser"];
            parentXrmPage.getControl("record2id").setEntityTypes(allowedConnection);
            // Pe-populate connection role - ATTENTION the following code is syntactically correct, although does not work or bomb. Maybe connections are different
            //var roleTo = FetchRecordsWithFilter("connectionrole", "filter=name eq 'Reviewer'", ["connectionroleid"]);
            //var roleObject = {};
            //roleObject.id = "{"+roleTo[0]["connectionroleid"]+"}";
            //roleObject.entityType = "connectionrole";
            //roleObject.name = "Reviewer";
            //var roleAttribute = parentXrmPage.getAttribute("record2roleid");
            //if (roleAttribute != null) {            
            //    roleAttribute.setValue(roleObject);
            //}

        }
    }
}

// SAMPLE: FetchRecordsWithFilter("av_workflowstepassignment", "filter=_av_submissionid_value eq '" + submissionId + "'&$orderby=createdon desc&$top=1", ["_av_assignedtouserid_value"])
function FetchRecordsWithFilter(entityName, filter, fieldArray) {
    var selectFilter = "";
    if (fieldArray != null && fieldArray.length > 0) {
        for (var i = 0; i < fieldArray.length; i++) {
            selectFilter += fieldArray[i] + ",";
        }
        selectFilter = "?$select=" + selectFilter.substring(0, selectFilter.length - 1);
    }
    if (filter != null && filter != "") {
        if (selectFilter != "") {
            selectFilter = selectFilter + "&$" + filter;
        } else {
            selectFilter = selectFilter + "?$" + filter;
        }
    }
    var fetchedRecord = null;
    var req = new XMLHttpRequest();
    req.open("GET", getClientUrl() + "/api/data/v9.1/" + FetchEntitySetName(entityName) + selectFilter, false);
    req.setRequestHeader("OData-MaxVersion", "4.0");
    req.setRequestHeader("OData-Version", "4.0");
    req.setRequestHeader("Accept", "application/json");
    req.setRequestHeader("Content-Type", "application/json; charset=utf-8");
    req.setRequestHeader("Prefer", "odata.include-annotations=\"OData.Community.Display.V1.FormattedValue\"");
    req.onreadystatechange = function () {
        if (this.readyState === 4) {
            req.onreadystatechange = null;
            if (this.status === 200) {
                fetchedRecord = JSON.parse(this.response).value;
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
