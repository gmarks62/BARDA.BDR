// 9.0 conversion
var parentXrmPage = null;
var parentXrmPageContext = null;
var userId = "";
var entityName = "";
var entityId = "";

function launchQuickCreate(formContext) {
    debugger;
    LoadFormContext(formContext);
    var flag = parentXrmPage.getAttribute("avtex_assignabstracttome").getValue();
    if (flag) {
        // Get user name
        userId = removeCurlyBrackets(userId);
        var userRecord = FetchRecord("systemuser", userId, ["fullname"]);
        //
        var submission_id = removeCurlyBrackets(parentXrmPage.getAttribute("regardingobjectid").getValue()[0].id);
        // Get submission name
        var submission_name = parentXrmPage.getAttribute("regardingobjectid").getValue()[0].name;
        // Determine Submission Assignment Type based on the team that owns the Abstract Assignment
        var teamName = parentXrmPage.getAttribute("ownerid").getValue()[0].name;
        var assignmentName = "";
        switch (teamName) {
            case "Contracting Group":
            case "DRIVe - Contracting Officer":
                assignmentName = "Contracting Officer";
                break;
            case "DRIVe - Contract Specialist":
                assignmentName = "Contract Specialist";
                break;
        }
        // Get assignment type record
        var assignmentTypeRecord = FetchRecordsWithFilter("av_assignmenttype", "filter=av_name eq '" + assignmentName + "'", ["av_assignmenttypeid"]);
        var assignmentTypeId = "";
        if (assignmentTypeRecord.length > 0) {
            assignmentTypeId = removeCurlyBrackets(assignmentTypeRecord[0]["av_assignmenttypeid"]);
        }
        // Call confirmation dialog
        var confirmationMessage = "Please indicate whether you would like to proceed with verifying abstract '" + submission_name + "'. Please select 'Yes' or 'No'.";
        var confirmStrings = { text: confirmationMessage, title: "CS Start Verification", cancelButtonLabel: "No", confirmButtonLabel: "Yes" };
        var confirmOptions = { height: 200, width: 450 };
        Xrm.Navigation.openConfirmDialog(confirmStrings, confirmOptions).then(function (success) {
            debugger;
            if (success.confirmed) {
                // just save
                // before assign to me
                var ownerArray = new Array();
                var ownerReference = new Object;
                ownerReference.id = userId
                ownerReference.name = userRecord["fullname"];
                ownerReference.entityType = "systemuser";
                ownerArray.push(ownerReference);
                parentXrmPage.getAttribute("ownerid").setValue(ownerArray);
                parentXrmPage.data.save();
                //// 3349 - Create COI for non-Contracting Group
                //if (assignmentName != "Contracting Group") {

                //    parentXrmPage.data.save().then(function () {
                //        var data = {
                //            "av_SubmissionId@odata.bind": "/av_submissions(" + submission_id + ")",
                //            "av_name": userRecord["fullname"],
                //            "av_UserId@odata.bind": "/systemusers(" + userId + ")"
                //        };
                //        Xrm.WebApi.createRecord("av_coiassessment", data).then(FinalTasks(submission_id, assignmentTypeId, assignmentName, userId), errorOnSave);
                //    }, errorOnSave);
                //} else
                //// end 3349
                //{ parentXrmPage.data.save().then(SaveSubmissionAssignment(submission_id, assignmentTypeId, assignmentName, userId), errorOnSave); }

            } else {
                // Cancel clicked - Set boolean flag back to false
                parentXrmPage.getAttribute("avtex_assignabstracttome").setValue(false);

            }
        }, errorOnSave);

    }
}

function FinalTasks(submission_id, assignmentTypeId, assignmentName, userId) {
    SaveSubmissionAssignment(submission_id, assignmentTypeId, assignmentName, userId);
    // Revoke access since they only need the COI
    var targetSubmission = { "av_submissionid": submission_id, "@odata.type": "Microsoft.Dynamics.CRM.av_submission" };
    var revokee = { "systemuserid": userId, "@odata.type": "Microsoft.Dynamics.CRM.systemuser" };
    UnShareSubmission(targetSubmission, revokee);
}

function SaveSubmissionAssignment(submission_id, assignmentTypeId, assignmentName, userId) {
    var data = {
        "av_SubmissionId@odata.bind": "/av_submissions(" + submission_id + ")",
        "av_AssignmentTypeId@odata.bind": "/av_assignmenttypes(" + assignmentTypeId + ")",
        "av_name": assignmentName,
        "av_AssignedToUserId@odata.bind": "/systemusers(" + userId + ")"
    };
    Xrm.WebApi.createRecord("av_workflowstepassignment", data).then(success, errorOnSave);
    console.log("Submission assignment created");
}

function SaveCOIAssessment(submission_id, fullname, userId) {
    var data = {
        "av_SubmissionId@odata.bind": "/av_submissions(" + submission_id + ")",
        "av_name": fullname,
        "av_UserId@odata.bind": "/systemusers(" + userId + ")"
    };
    Xrm.WebApi.createRecord("av_coiassessment", data).then(success, errorOnSave);
    console.log("COI created");
}

function success(result) {

}

function UnShareSubmission(target, accesstype) {
    var parameters = { "Target": target, "Revokee": revokee };
    var req = new XMLHttpRequest();
    var url = getClientUrl() + "/api/data/v9.2/RevokeAccess";

    req.open("POST", url, false);
    req.setRequestHeader("OData-MaxVersion", "4.0");
    req.setRequestHeader("OData-Version", "4.0");
    req.setRequestHeader("Accept", "application/json");
    req.setRequestHeader("Content-Type", "application/json; charset=utf-8");
    req.setRequestHeader("Prefer", "odata.include-annotations=\"OData.Community.Display.V1.FormattedValue\"");
    req.onreadystatechange = function () {
        if (this.readyState === 4) {
            req.onreadystatechange = null;
            if (this.status === 204) {
                // no return
            }
            else {
                console.log(this.responseText);
                alert(this.responseText);
            }
        }
    };
    req.send(JSON.stringify(parameters));
}

function VerifyMembershipContractingGroup(formContext) {
    LoadFormContext(formContext);
    debugger;
    // fetch user's team affiliations
    var associatedTeams = FetchUserTeamMembership(userId);
    // 
    var contractingGroupTeam = FetchRecordsWithFilter("team", "filter=name eq 'Contracting Group'", ["teamid"]);
    if (contractingGroupTeam.length > 0) {
        var memberIfPopulated = [];
        memberIfPopulated = associatedTeams.filter(function (value) { return value == contractingGroupTeam[0]["teamid"]; });
        if (memberIfPopulated.length > 0) {
            parentXrmPage.getControl("avtex_assignabstracttome").setDisabled(false);
        }

    } else {
        parentXrmPage.ui.setFormNotification("'Contracting Group' team has not been configured. Please consult with your System Administrator.", "WARNING", "noTeam");
    }
    //

}

function VerifyUsersTeamMembership(formContext) {
    LoadFormContext(formContext);
    debugger;
    // fetch user's team affiliations
    var associatedTeams = FetchUserTeamMembership(userId);
    var recordTeamOwnner = removeCurlyBrackets(parentXrmPage.getAttribute("ownerid").getValue()[0].id).toLowerCase();
    var memberIfPopulated = [];
    memberIfPopulated = associatedTeams.filter(function (value) { return value == recordTeamOwnner });
    if (memberIfPopulated.length > 0) {
        parentXrmPage.getControl("avtex_assignabstracttome").setDisabled(false);
    }
}

function FetchUserTeamMembership(userId) {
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

function errorOnSave(error) {
    alert(error);
    console.log(error);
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
    req.open("GET", getClientUrl() + "/api/data/v9.2/" + FetchEntitySetName(entityName) + "(" + removeCurlyBrackets(entityId) + ")" + selectFilter, false);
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
