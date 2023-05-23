// 9.0 conversion
var parentXrmPage = null;
var parentXrmPageContext = null;
var userId = null;
var entitySetName = "";
var entityName = "";
var entityId = "";
var workflowTemplateTeams = [];
var questionTemplateTeams = [];
//

function ConfirmBeforeSave(formContext) {
    LoadFormContext(formContext);
    debugger;
    var saveType = null;
    if (formContext.getEventArgs() != null) {
        saveType = formContext.getEventArgs().getSaveMode();
    }
    if (saveType == 70 || saveType == 2) {
        // Prevent AutoSave or back arrow (which is Save & Close)
        formContext.getEventArgs().preventDefault();
        return;
    }

    var confirmSave = confirm("Select OK to confirm this Disposition Response.");
    if (confirmSave) {
        if (CheckTeamMembership(formContext) != "") {
            formContext.getEventArgs().preventDefault();
        }
    } else {
        // Prevent save if CANCEL selected
        if (saveType == 1 || saveType == 2 || saveType == 59 || saveType == 70) {
            // Save - Save_Close - Save_New - AutoSave
            formContext.getEventArgs().preventDefault();
        }
    }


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


function FetchWorkflowTemplateTeams() {
    var parentWorkflowTemplate = FetchRecord(entityName, entityId, ["_av_workflowtemplateid_value"]);
    //
    var authorizationArray = [];
    if (parentWorkflowTemplate != null) {
        var req = new XMLHttpRequest();
        req.open("GET", getClientUrl() + "/api/data/v9.1/" + FetchEntitySetName("av_authorization") + "?$select=_av_teamid_value,av_dispositionstatus&$filter=_av_workflowtemplateid_value eq '" + parentWorkflowTemplate["_av_workflowtemplateid_value"] + "'", false);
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
                        var authorization = {};
                        authorization.team = results[i]["_av_teamid_value"];
                        authorization.disposition = results[i]["av_dispositionstatus@OData.Community.Display.V1.FormattedValue"];
                        authorizationArray.push(authorization);
                    }
                }
                else {
                    console.log("Error FetchScript :" + this.statusText);
                }
            }
        };
        req.send();
    }
    return authorizationArray;
}

function FetchQuestionTemplateTeams() {
    var parentQuestionTemplate = FetchRecord(entityName, entityId, ["_av_questiontemplateid_value"]);
    //
    var authorizationArray = [];
    var req = new XMLHttpRequest();
    req.open("GET", getClientUrl() + "/api/data/v9.1/" + FetchEntitySetName("av_authorization") + "?$select=_av_teamid_value&$filter=_av_questiontemplateid_value eq '" + parentQuestionTemplate["_av_questiontemplateid_value"] + "'", false);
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
                    var authorization = {};
                    authorization.team = results[i]["_av_teamid_value"];
                    authorizationArray.push(authorization);
                }
            }
            else {
                console.log("Error FetchScript :" + this.statusText);
            }
        }
    };
    req.send();
    return authorizationArray;
}

function CheckTeamMembership(formContext) {
    var isAuthorized = false;
    LoadFormContext(formContext);
    entityName = parentXrmPage.data.entity.getEntityName();
    entityId = removeCurlyBrackets(parentXrmPage.data.entity.getId());
    entitySetName = FetchEntitySetName(entityName);
    userId = removeCurlyBrackets(userId);

    var authorizationList = [];
    var userTeamMembership = FetchUserTeamMembership();
    var isReviewer = false;
    var parentSubmission;

    if (entityName == "av_workflowstep") {
        authorizationList = FetchWorkflowTemplateTeams();
        isAuthorized = CrossReferenceTeamMembership(authorizationList, userTeamMembership);

        parentSubmission = FetchRecord(entityName, entityId, ["_av_submissionid_value"]);
        if (parentSubmission != null && parentSubmission["_av_submissionid_value"] != null) {
            isReviewer = VerificationSubmissionOwnership(parentSubmission["_av_submissionid_value"], userId);
        }
    } else if (entityName == "av_question") {
        var parentWorkflowStep = FetchRecord(entityName, entityId, ["_av_workflowstepid_value"]);
        if (parentWorkflowStep != null && parentWorkflowStep["_av_workflowstepid_value"] != null) {
            authorizationList = FetchQuestionTemplateTeams();
            isAuthorized = CrossReferenceTeamMembership(authorizationList, userTeamMembership);

            parentSubmission = FetchRecord("av_workflowstep", parentWorkflowStep["_av_workflowstepid_value"], ["_av_submissionid_value"]);
            if (parentSubmission != null && parentSubmission["_av_submissionid_value"] != null) {
                isReviewer = VerificationSubmissionOwnership(parentSubmission["_av_submissionid_value"], userId);
            }
        }
    }
    if (!isReviewer || !isAuthorized) {
        var noEditMessage = "Not authorized to edit record. ";
        if (!isReviewer) {
            noEditMessage += "Not an assigned reviewer.";
        }
        parentXrmPage.ui.setFormNotification(noEditMessage, "WARNING", "unauthorizedDisposition");
        if (entityName == "av_question") {
            formContext.getEventArgs().preventDefault();
        }
        if (entityName == "av_workflowstep") {
            return noEditMessage;
        }
    } else {
        parentXrmPage.ui.clearFormNotification("unauthorizedDisposition");
    }
    // 855 - Bring over server side validation 
    if (entityName == "av_workflowstep") {
        // Check if record should be locked
        var isRecordActive = parentXrmPage.getAttribute("av_currentlyactive");
        if (!isRecordActive.getValue() && parentXrmPage.getAttribute("av_iscompleted") != null) {
            var lockedMessage = "Disposition is locked.";
            parentXrmPage.ui.setFormNotification(lockedMessage, "WARNING", "locked");
            //formContext.getEventArgs().preventDefault();
            return lockedMessage;
        }
        if (!isRecordActive && parentXrmPage.getAttribute("av_iscompleted") == null) {
            var notCurrentlyActive = "Please update the disposition that is currently active only.";
            parentXrmPage.ui.setFormNotification(notCurrentlyActive, "WARNING", "notActive");
            //formContext.getEventArgs().preventDefault();
            return notCurrentlyActive;
        }
        
        // 4507 Check multiple roles
        var responderRoles = FetchRecordsWithFilter("avtex_submissionassignmenttype_m2m_workflowst",
            "filter=av_workflowstepid eq '" + entityId + "'",
            ["av_assignmenttypeid"]);
        var assignedRoles = FetchRecordsWithFilter("av_workflowstepassignment",
            "filter=statecode eq 0 and _av_submissionid_value eq '" + parentSubmission["_av_submissionid_value"] + "' and _av_assignedtouserid_value eq '" + userId + "'",
            ["_av_assignmenttypeid_value"]);
        var noOptionalFilter = "Current user not authorized to respond to this disposition.";
        if (responderRoles.length > 0) {
            for (var i = 0; i < responderRoles.length; i++) {
                for (var j = 0; j < assignedRoles.length; j++) {
                    if (assignedRoles[j]["_av_assignmenttypeid_value"] == responderRoles[i]["av_assignmenttypeid"]) {
                        noOptionalFilter = "";
                        break;
                    }
                }
            }
            if (noOptionalFilter != "") {
                parentXrmPage.ui.setFormNotification(noOptionalFilter, "WARNING", "noFilter");
                return noOptionalFilter;
            } else {
                parentXrmPage.ui.clearFormNotification("noFilter");
            }
        }
        // end 4507
        // 1624 Find if user is exempted
        var isExempted = CheckIfExcluded(userId.toLowerCase(), removeCurlyBrackets(parentSubmission["_av_submissionid_value"]));
        
        if (!isExempted) {
            // COI Verification
            var associatedCOI = FetchRecordsWithFilter("av_coiassessment", "filter=statecode eq 0 and _av_submissionid_value eq '" + removeCurlyBrackets(parentSubmission["_av_submissionid_value"]) + "' and _av_userid_value eq '" + userId + "'", ["avtex_overallstatus"]);
            if (associatedCOI.length == 0) {
                var noCOIMessage = "Cannot update disposition until a COI Assessment record is created for current user.";
                parentXrmPage.ui.setFormNotification(noCOIMessage, "WARNING", "noCOI");
                //formContext.getEventArgs().preventDefault();
                return noCOIMessage;
            }
            else {
                var invalidCOI = "Cannot update disposition until COI is cleared.";
                if (associatedCOI[0]["avtex_overallstatus"] != null) {
                    var coiStatus = associatedCOI[0]["avtex_overallstatus@OData.Community.Display.V1.FormattedValue"];
                    if (coiStatus != "No Conflict" && coiStatus != "Override Conflict") {
                        parentXrmPage.ui.setFormNotification(invalidCOI, "WARNING", "invalidCOI");
                        //formContext.getEventArgs().preventDefault();
                        return invalidCOI;
                    } else {
                        parentXrmPage.ui.clearFormNotification("invalidCOI");
                    }
                } else {
                    parentXrmPage.ui.setFormNotification(invalidCOI, "WARNING", "invalidCOI");
                    // formContext.getEventArgs().preventDefault();
                    return invalidCOI;
                }
            }
        }
        // Required Questions
        if (!VerifyRequiredQuestionsAnswered(entityId)) {
            var missingRequiredQuestion = "At least one required question has not been answered. Please review them and try again.";
            parentXrmPage.ui.setFormNotification(missingRequiredQuestion, "WARNING", "missingRequired");
            //formContext.getEventArgs().preventDefault();
            return missingRequiredQuestion;
        } else {
            parentXrmPage.ui.clearFormNotification("missingRequired");
        }
        return "";
    }
}

function VerifyRequiredQuestionsAnswered(entityId) {
    var allAnswered = true;
    var questionList = FetchRecordsWithFilter("av_question", "filter=_av_workflowstepid_value eq '" + removeCurlyBrackets(entityId) +
        "' and av_isrequired eq true",
        ["av_response", "av_responsedatatype", "av_numericrange", "av_plainnumber", "av_text", "av_dateresponse", "av_currencyresponse", "av_triplebooleanresponse", "av_acceptabilityresponse"]);
    for (var i = 0; i < questionList.length; i++) {
        var responseType = questionList[i]["av_responsedatatype@OData.Community.Display.V1.FormattedValue"];
        switch (responseType) {
            case "Boolean":
                if (questionList[i]["av_response"] == null) {
                    allAnswered = false;
                }
                break;
            case "Currency":
                if (questionList[i]["av_currencyresponse"] == null) {
                    allAnswered = false;
                }
                else {
                    if (questionList[i]["av_currencyresponse"] == 0) {
                        allAnswered = false;
                    }
                }
                break;
            case "Date":
                if (questionList[i]["av_dateresponse"] == null) {
                    allAnswered = false;
                }
                break;
            case "Numeric Range":
                if (questionList[i]["av_numericrange"] == null) {
                    allAnswered = false;
                }
                else {
                    if (questionList[i]["av_numericrange"] == 0) {
                        allAnswered = false;
                    }
                }
                break;
            case "Plain Number":
                if (questionList[i]["av_plainnumber"] == null) {
                    allAnswered = false;
                }
                else {
                    if (questionList[i]["av_plainnumber"] == 0) {
                        allAnswered = false;
                    }
                }
                break;
            case "Text":
                if (questionList[i]["av_text"] == null) {
                    allAnswered = false;
                }
                else {
                    if (questionList[i]["av_text"] == "") {
                        allAnswered = false;
                    }
                }
                break;
            case "Triple Boolean":
                if (questionList[i]["av_triplebooleanresponse@OData.Community.Display.V1.FormattedValue"] == "Unavailable") {
                    allAnswered = false;
                }
                break;
            case "Acceptability":
                if (questionList[i]["av_acceptabilityresponse"] == null) {
                    allAnswered = false;
                }
                break;
        }
    }

    return allAnswered;
}

function CrossReferenceTeamMembership(authorizationList, userTeamMembership) {
    var isAuthorized = false;
    if (authorizationList.length > 0) {
        for (var i = 0; i < userTeamMembership.length; i++) {
            var memberIfPopulated = [];
            if (entityName == "av_workflowstep") {
                memberIfPopulated = authorizationList.filter(function (value) { return value.team == userTeamMembership[i]; });
            } else if (entityName == "av_question") {
                memberIfPopulated = authorizationList.filter(function (value) { return value.team == userTeamMembership[i]; });
            }
            if (memberIfPopulated.length > 0) {
                isAuthorized = true;
                break;
            }
        }
    } else {
        // No teams selected, open to ALL
        isAuthorized = true;
    }
    return isAuthorized;
}

function AdjustOptionset(formContext) {
    // needed only on av_workflowstep
    LoadFormContext(formContext);
    entityName = parentXrmPage.data.entity.getEntityName();
    entityId = removeCurlyBrackets(parentXrmPage.data.entity.getId());
    entitySetName = FetchEntitySetName(entityName);
    userId = removeCurlyBrackets(userId);
    var isUserSubmissionOwner = false;
    var parentSubmission = FetchRecord(entityName, entityId, ["_av_submissionid_value"]);
    if (parentSubmission != null && parentSubmission["_av_submissionid_value"] != null) {
        isUserSubmissionOwner = VerificationSubmissionOwnership(parentSubmission["_av_submissionid_value"], userId);
    }
    var authorizationList = [];
    var excludedOptions = [];
    authorizationList = FetchWorkflowTemplateTeams();
    var authorizedForTeam = [];
    var userTeamMembership = FetchUserTeamMembership();
    if (isUserSubmissionOwner && CrossReferenceTeamMembership(authorizationList, userTeamMembership)) {
        // If authorized, then restrict accordingly
        // If user is not reviewer of submission, show all option but prevent save operation
        if (authorizationList.length > 0) {
            // 
            for (var j = 0; j < userTeamMembership.length; j++) {
                var authorizedOptions = [];
                authorizedOptions = authorizationList.filter(function (value) { return value.team == userTeamMembership[j]; });
                for (var h = 0; h < authorizedOptions.length; h++) {
                    authorizedForTeam.push(authorizedOptions[h]);
                }
            }
            // Remove options not found in authorizationList
            var allOptions = parentXrmPage.getControl("av_iscompleted").getOptions();
            for (var i = 0; i < allOptions.length; i++) {
                if (allOptions[i].text == "Currently Active" || allOptions[i].text == "") {
                    continue;
                } else {
                    //var includeIfFound = authorizationList.filter(function (value) { return value.disposition == allOptions[i].text; });
                    var includeIfFound = authorizedForTeam.filter(function (value) { return value.disposition == allOptions[i].text; });
                    if (includeIfFound != null && includeIfFound.length > 0) {
                        continue;
                    } else {
                        excludedOptions.push(allOptions[i].text);
                        parentXrmPage.getControl("av_iscompleted").removeOption(allOptions[i].value);
                    }
                }

            }
            if (excludedOptions.length > 0) {
                var infoMessage = "";
                if (excludedOptions.length == 1) {
                    infoMessage = "The following disposition is not available to members of your team: ";
                } else {
                    infoMessage = "The following dispositions are not available to members of your team: ";
                }
                for (var i = 0; i < excludedOptions.length; i++) {
                    infoMessage += excludedOptions[i] + ",";
                }
                infoMessage = infoMessage.substr(0, infoMessage.length - 1);
                parentXrmPage.ui.setFormNotification(infoMessage, "INFO", "excludedDisposition");
            } else {
                parentXrmPage.ui.clearFormNotification("excludedDisposition");
            }
        }
    }
}

function VerificationSubmissionOwnership(submissionId, userId) {
    var isSubmissionReviewer = false;
    debugger;
    //
    var assignedUser = FetchRecordsWithFilter("av_workflowstepassignment", "filter=_av_submissionid_value eq '" + submissionId + "' and _av_assignedtouserid_value eq '" + userId + "' and statecode eq 0", ["_av_assignedtouserid_value"]);
    if (assignedUser.length > 0) {
        isSubmissionReviewer = true;
    }
    //
    return isSubmissionReviewer;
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
    req.open("GET", getClientUrl() + "/api/data/v9.2/" + FetchEntitySetName(entityName) + selectFilter, false);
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
                //sessionStorage.setItem("userTeamMembership_" + userId, JSON.stringify(userTeamMembership));
            }
            else {
                console.log(this.statusText);
            }
        }
    };
    req.send();
    //}
    return userTeamMembership;
}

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
// end 1562

function FetchEntitySetName(entityName) {
    var req = new XMLHttpRequest();
    req.open("GET", getClientUrl() + "/api/data/v9.2/EntityDefinitions(LogicalName='" + entityName + "')?$select=EntitySetName", false);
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
            parentXrmPage = formContext.getFormContext();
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