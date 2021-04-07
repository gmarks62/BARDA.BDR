// 9.0 conversion
var parentXrmPage = null;
var parentXrmPageContext = null;
var userId = null;
var entityName = "";
var entityId = "";

function formBusinessRules(formContext) {
    LoadFormContext(formContext);
    debugger;
    // Select appropriate form
    var formObject = parentXrmPage.ui.formSelector.getCurrentItem();
    if (formObject != null) {
        var formName = formObject.getLabel();
        var cofedForm = null;
        var reviewerForm = null;

        for (var i = 0; i < parentXrmPage.ui.formSelector.items.getLength() ; i++) {
            if (parentXrmPage.ui.formSelector.items.get(i).getLabel() == "CO-FED Review") {
                cofedForm = parentXrmPage.ui.formSelector.items.get(i);
                break;
            }
        }
        if (cofedForm == null) {
            alert("'CO-FED Review' form not found - Please consult with your system administrator.");
            return;
        }

        for (var j = 0; j < parentXrmPage.ui.formSelector.items.getLength() ; j++) {
            if (parentXrmPage.ui.formSelector.items.get(j).getLabel() == "COI Assessment") {
                reviewerForm = parentXrmPage.ui.formSelector.items.get(j);
                break;
            }
        }
        if (reviewerForm == null) {
            alert("'COI Assessment' form not found - Please consult with your system administrator.");
            return;
        }
        var coiAssignedUser = null;
        if (parentXrmPage.getAttribute("av_userid").getValue() != null) {
            coiAssignedUser = removeCurlyBrackets(parentXrmPage.getAttribute("av_userid").getValue()[0].id);
            userId = removeCurlyBrackets(userId);
            var submission = parentXrmPage.getAttribute("av_submissionid");
            if (submission != null) {
                submission = removeCurlyBrackets(submission.getValue()[0].id);
                var contractingOfficer = FetchRecord("av_submission", submission, ["_avtex_contractingofficeruserid_value"]);
                if (contractingOfficer != null && contractingOfficer["_avtex_contractingofficeruserid_value"] != null) {
                    if ((userId.toLowerCase() == contractingOfficer["_avtex_contractingofficeruserid_value"].toLowerCase()) && (userId.toLowerCase() != coiAssignedUser.toLowerCase()) && formName != "CO-FED Review") {
                        cofedForm.navigate();
                    }
                    // When reviewer reviews its own COI
                    if ((userId.toLowerCase() == contractingOfficer["_avtex_contractingofficeruserid_value"].toLowerCase()) && (userId.toLowerCase() == coiAssignedUser.toLowerCase()) && formName != "COI Assessment") {
                        reviewerForm.navigate();
                    }
                    if (userId.toLowerCase() != contractingOfficer["_avtex_contractingofficeruserid_value"].toLowerCase() && formName == "CO-FED Review") {
                        reviewerForm.navigate();
                    }
                }
                else {
                    if (formName != "COI Assessment") {
                        reviewerForm.navigate();
                    }
                }
            }
        } 
    }
    //
    var coiStatus = parentXrmPage.getAttribute("av_status").getText();
    if (coiStatus == "Potential COI" || coiStatus == "Verified COI") {
        parentXrmPage.getAttribute("av_notes").setRequiredLevel("required");
    } else {
        parentXrmPage.getAttribute("av_notes").setRequiredLevel("none");
    }

}

function showStatusesForNonReviewer(formContext) {
    LoadFormContext(formContext);
    debugger;
    var optionSet = parentXrmPage.ui.controls.get("av_status");
    var optionSetValues = optionSet.getAttribute().getOptions();
    for (var i = 0; i < optionSetValues.length; i++) {
        if (optionSetValues[i].text != "Potential COI" && optionSetValues[i].text != "Verified COI") {
            optionSet.removeOption(optionSetValues[i].value);
        }
    }
}

function VerifyIfUserCanSave(formContext) {
    LoadFormContext(formContext);
    var assignedUser = parentXrmPage.getAttribute("av_userid").getValue();
    if (assignedUser[0].id.toLowerCase() != userId.toLowerCase()) {
        parentXrmPage.ui.setFormNotification("User not authorized to edit current record. Not the assigned user.", "WARNING", "unauthorizedUser");
        formContext.getEventArgs().preventDefault();
    }
}

function VerifyIfCOIExists(formContext) {
    debugger;
    LoadFormContext(formContext);
    entityName = parentXrmPage.data.entity.getEntityName();
    entityId = removeCurlyBrackets(parentXrmPage.data.entity.getId());
    userId = removeCurlyBrackets(userId);

    // 1624 Find if user is exempted
    var isExempted = CheckIfExcluded(userId.toLowerCase(), entityId);
    if (!isExempted) {
        // ASSUMPTION: That this is called from the SUBMISSION entity
        if (entityName == "av_submission") {
            console.log("Called from SUBMISSION");
            var coiList = FetchRecordsWithFilter("av_coiassessment", "filter=_av_submissionid_value eq '" + entityId + "' and _av_userid_value eq '" + userId + "' and statecode eq 0", ["av_coiassessmentid"])
            if (coiList.length > 0) {
                return true;
            }
            else {
                return false;
            }
        }
        return false;
    }
    else {
        // exempted
        return true;
    }
}

function CreateCOIAssessment(formContext) {
    debugger;
    LoadFormContext(formContext);
    entityName = parentXrmPage.data.entity.getEntityName();
    entityId = removeCurlyBrackets(parentXrmPage.data.entity.getId());
    userId = removeCurlyBrackets(userId);
    if (entityName == "av_submission") {
        var parameters = {};
        parameters.av_userid = userId;
        parameters.av_submissionid = entityId;
        openCRMForm("av_coiassessment", undefined, undefined, parameters, true, onSuccessfulCreation, undefined);
    }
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

function onSuccessfulCreation() {
    parentXrmPage.data.refresh();
}

//1624
function CheckIfExcluded(userId, submissionId) {
    var submissionRecord = FetchRecordsWithFilter("av_submission",
        "filter=av_submissionid eq '" + submissionId + "'",
        ["_avtex_contractingbranchchiefuserid_value", "_avtex_programbranchchiefuserid_value", "_avtex_contractingofficeruserid_value", "_avtex_costreviewer_value", "_avtex_sseb_value", "_avtex_ssa_value", "_avtex_tepuserid_value"]);
    var isExcluded = false;
    if (submissionRecord.length > 0) {
        var shouldExclude = [];
        var shouldInclude = [];
        if (submissionRecord[0]["_avtex_contractingbranchchiefuserid_value"] != null) {
            shouldExclude.push(removeCurlyBrackets(submissionRecord[0]["_avtex_contractingbranchchiefuserid_value"]));
        }
        if (submissionRecord[0]["_avtex_programbranchchiefuserid_value"] != null) {
            shouldInclude.push(removeCurlyBrackets(submissionRecord[0]["_avtex_programbranchchiefuserid_value"]));
        }
        if (submissionRecord[0]["_avtex_contractingofficeruserid_value"] != null) {
            shouldExclude.push(removeCurlyBrackets(submissionRecord[0]["_avtex_contractingofficeruserid_value"]));
        }
        if (submissionRecord[0]["_avtex_costreviewer_value"] != null) {
            shouldExclude.push(removeCurlyBrackets(submissionRecord[0]["_avtex_costreviewer_value"]));
        }
        if (submissionRecord[0]["_avtex_sseb_value"] != null) {
            shouldInclude.push(removeCurlyBrackets(submissionRecord[0]["_avtex_sseb_value"]));
        }
        if (submissionRecord[0]["_avtex_ssa_value"] != null) {
            shouldInclude.push(removeCurlyBrackets(submissionRecord[0]["_avtex_ssa_value"]));
        }
        if (submissionRecord[0]["_avtex_tepuserid_value"] != null) {
            shouldInclude.push(removeCurlyBrackets(submissionRecord[0]["_avtex_tepuserid_value"]));
        }
        for (var i = 0; i < shouldExclude.length; i++) {
            if (userId == shouldExclude[i]) {
                isExcluded = true;
                console.log("Should be excluded");
                break;
            }
        }
        for (var i = 0; i < shouldInclude.length; i++) {
            if (userId == shouldInclude[i]) {
                isExcluded = false;
                console.log("Should NOT be excluded");
                break;
            }
        }
    }
    return isExcluded;
}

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
