// 9.0 conversion
var parentXrmPage = null;
var parentXrmPageContext = null;
var userId = null;
var entityName = "";
var entityId = "";


function assignsubmission(formContext, currentId) {
    debugger;
    LoadFormContext(formContext);
    entityName = formContext._entityName;
    entityId = removeCurlyBrackets(currentId);
    userId = removeCurlyBrackets(userId);
    console.log("Entity: " + entityName + " ID: " + entityId);
    //
    // calling entity object
    var parameters = {};
    parameters.av_submissionid = entityId;

    console.log("User : " + removeCurlyBrackets(userId));
    //
    openCRMForm("av_workflowstepassignment", undefined, undefined, parameters, true, onSubmissionCreation, undefined);
}

function openCRMForm(entityName, entityId, createFromEntity, parameters, useQuickCreateForm, onSuccess, onFailure) {

    var entityFormOptions = {};
    entityFormOptions["entityName"] = entityName;
    if (typeof entityId != "undefined") {
        entityFormOptions["entityId"] = entityId;
    }
    if (typeof useQuickCreateForm != "undefined" && useQuickCreateForm) {
        entityFormOptions["useQuickCreateForm"] = true;
    }
    if (typeof createFromEntity != "undefined") {
        entityFormOptions["createFromEntity"] = createFromEntity;
    }
    if (typeof onSuccess == "undefined" && typeof onFailure == "undefined") {
        if (typeof parameters == "undefined") {
            Xrm.Navigation.openForm(entityFormOptions);
        } else {
            Xrm.Navigation.openForm(entityFormOptions, parameters);
        }
    } else {
        if (typeof parameters == "undefined") {
            Xrm.Navigation.openForm(entityFormOptions).then(onSuccess, onFailure);
        } else {
            Xrm.Navigation.openForm(entityFormOptions, parameters).then(onSuccess, onFailure);
        }
    }
}

function onSubmissionCreation() {
    parentXrmPage.data.refresh();
}

function VerificationSubmissionOwnership(workflowStepId, userId) {
    var isSubmissionReviewer = false;
    var parentSubmission = FetchRecord("av_workflowstep", workflowStepId, ["_av_submissionid_value"]);
    if (parentSubmission != null && parentSubmission["_av_submissionid_value"] != null) {
        var submissionAssignedUser = FetchRecord("av_submission", parentSubmission["_av_submissionid_value"], ["_avtex_assigneduser_value"]);
        if (submissionAssignedUser != null && submissionAssignedUser["_avtex_assigneduser_value"] != null) {
            if (userId.toLowerCase() == submissionAssignedUser["_avtex_assigneduser_value"]) {
                isSubmissionReviewer = true;
            }
        }
    }
    return isSubmissionReviewer;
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
