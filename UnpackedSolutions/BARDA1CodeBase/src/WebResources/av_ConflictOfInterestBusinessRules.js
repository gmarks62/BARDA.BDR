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

        for (var i = 0; i < parentXrmPage.ui.formSelector.items.getLength(); i++) {
            if (parentXrmPage.ui.formSelector.items.get(i).getLabel() == "CO-FED Review") {
                cofedForm = parentXrmPage.ui.formSelector.items.get(i);
                break;
            }
        }
        if (cofedForm == null) {
            alert("'CO-FED Review' form not found - Please consult with your system administrator.");
            return;
        }

        for (var j = 0; j < parentXrmPage.ui.formSelector.items.getLength(); j++) {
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
                // 5261
                var contractingOfficerType = FetchRecordsWithFilter("av_assignmenttype", "filter=statecode eq 0 and av_name eq 'Contracting Officer'", ["av_assignmenttypeid"]);
                if (contractingOfficerType.length > 0) {
                    var contractingOfficerArray = FetchRecordsWithFilter("av_workflowstepassignment",
                        "filter=_av_assignmenttypeid_value eq '" + removeCurlyBrackets(contractingOfficerType[0]["av_assignmenttypeid"]) + "' and _av_submissionid_value eq '" + submission + "'",
                        ["av_workflowstepassignmentid", "_av_assignedtouserid_value"]);
                    if (contractingOfficerArray.length > 0) {
                        var contractingOfficerMatch = contractingOfficerArray.find(function (value) { return removeCurlyBrackets(value._av_assignedtouserid_value) == userId.toLowerCase(); });
                        if (typeof contractingOfficerMatch != "undefined" && (userId.toLowerCase() != coiAssignedUser.toLowerCase()) && formName != "CO-FED Review") {
                            cofedForm.navigate();
                        }
                        // When reviewer reviews its own COI
                        if ((typeof contractingOfficerMatch != "undefined") && (userId.toLowerCase() == coiAssignedUser.toLowerCase()) && formName != "COI Assessment") {
                            reviewerForm.navigate();
                        }
                        if (typeof contractingOfficerMatch == "undefined" && formName == "CO-FED Review") {
                            reviewerForm.navigate();
                        }
                    } else {
                        if (formName != "COI Assessment") {
                            reviewerForm.navigate();
                        }
                    }
                }
                // end 5261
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
	
	//GLM - 11/21/2024
	//User Story 9549
	entityId = removeCurlyBrackets(parentXrmPage.data.entity.getId());
	
	//if (!CheckIfExcluded(userId.toLowerCase(), entityId))
	{
		parentXrmPage.getControl('av_status').setDisabled(true);
		parentXrmPage.getControl('av_notes').setDisabled(true);
	}
	//else
	//{
	//	parentXrmPage.getAttribute('avtex_coiassessmentdocumentsigned').setValue(true);
	//}
	
	showHideDocuSignFields(parentXrmPage, 'av_contactid');
	showHideDocuSignFields(parentXrmPage, 'avtex_internallysignedby');
	//showHideDocuSignFields(parentXrmPage, 'avtex_datesigned'); 
	//
}


//GLM - 11/21/2024
//User Story 9549
function showHideDocuSignFields(formContext, fldName)
{
	if(formContext.getAttribute(fldName) !== null)
	{
		if (formContext.getAttribute(fldName).getValue() !== null)
			formContext.getControl(fldName).setVisible(true);
		else
			formContext.getControl(fldName).setVisible(false);
	}
	else
		formContext.getControl(fldName).setVisible(false);
}
//

function SuppressAutoSave(formContext)
{
    LoadFormContext(formContext);
    debugger;
    var saveType = null;
    if (formContext.getEventArgs() != null) {
        saveType = formContext.getEventArgs().getSaveMode();
        if (saveType == 70 )
        {
            // 9050
            // Autosave triggered
            formContext.getEventArgs().preventDefault();
        }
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

    var isExcluded = false;
    var shouldExclude = [];
    var shouldInclude = [];

    // 4507
    var excludedRoles = FetchRecordsWithFilter("av_assignmenttype",
        "filter=statecode eq 0 and (av_name eq 'Contracting Branch Chief' or av_name eq 'Contracting Officer' or av_name eq 'Cost Reviewer')",
        ["av_assignmenttypeid"]);
    var includedRoles = FetchRecordsWithFilter("av_assignmenttype",
        "filter=statecode eq 0 and (av_name eq 'Program Branch Chief/Designee' or av_name eq 'TEP Chair' or av_name eq 'SSEB' or av_name eq 'SSA')",
        ["av_assignmenttypeid"]);
    var associatedAssignments = FetchRecordsWithFilter("av_workflowstepassignment",
        "filter=statecode eq 0 and _av_submissionid_value eq '" + submissionId + "'",
        ["_av_assignmenttypeid_value", "_av_assignedtouserid_value"]);
    for (var i = 0; i < associatedAssignments.length; i++) {
        for (var j = 0; j < excludedRoles.length; j++) {
            if (associatedAssignments[i]["_av_assignmenttypeid_value"] == excludedRoles[j]["av_assignmenttypeid"]) {
                shouldExclude.push(removeCurlyBrackets(associatedAssignments[i]["_av_assignedtouserid_value"]));
            }
        }
        for (var k = 0; k < includedRoles.length; k++) {
            if (associatedAssignments[i]["_av_assignmenttypeid_value"] == includedRoles[k]["av_assignmenttypeid"]) {
                shouldInclude.push(removeCurlyBrackets(associatedAssignments[i]["_av_assignedtouserid_value"]));
            }
        }
    }

    // end 4507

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
    // 1562 Exclude members of Contracting roup
    if (VerifyMembershipContractingGroupTeam()) {
        isExcluded = true;
    }// end 1562

    return isExcluded;
}

// 1562
function VerifyMembershipContractingGroupTeam(formContext) {
    LoadFormContext(formContext);
    debugger;
    var isMember = false;
    // fetch user's team affiliations
    var associatedTeams = FetchUserTeamMembership();
    // 
    var contractingGroupTeam = FetchRecordsWithFilter("team", "filter=name eq 'Contracting Group'", ["teamid"]);
    if (contractingGroupTeam.length > 0) {
        var memberIfPopulated = [];
        memberIfPopulated = associatedTeams.filter(function (value) { return value == contractingGroupTeam[0]["teamid"]; });
        if (memberIfPopulated.length > 0) {
            isMember = true;
        }
    } else {
        parentXrmPage.ui.setFormNotification("'Contracting Group' team has not been configured. Please consult with your System Administrator.", "WARNING", "noTeam");
    }
    //
    return isMember;
}

function FetchUserTeamMembership() {
    var userTeamMembership = [];
    var req = new XMLHttpRequest();
    var url = getClientUrl() + "/api/data/v9.2/teammemberships?$select=teamid&$filter=systemuserid eq " + userId;

    req.open("GET", url, false);
    req.setRequestHeader("OData-MaxVersion", "4.0");
    req.setRequestHeader("OData-Version", "4.0");
    req.setRequestHeader("Accept", "application/json");
    req.setRequestHeader("Content-Type", "application/json; charset=utf-8");
    req.setRequestHeader("Prefer", "odata.include-annotations=\"OData.Community.Display.V1.FormattedValue\"");
    req.onreadystatechange = function () {
        if (this.readyState === 4) {
            req.onreadystatechange = null;
            if (this.status === 200) {
                var results = JSON.parse(this.response).value;
                for (var i = 0; i < results.length; i++) {
                    userTeamMembership.push(results[i]["teamid"]);
                }
            }
            else {
                console.log(this.statusText);
            }
        }
    };
    req.send();

    return userTeamMembership;
}
// end 1562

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