// 9.0 conversion
var parentXrmPage = null;
var parentXrmPageContext = null;
var userId = null;
var entitySetName = "";
var entityName = "";
var entityId = "";


//https://docs.microsoft.com/en-us/powerapps/developer/model-driven-apps/clientapi/reference
function RetrieveCOI(executionContext) {
    LoadFormContext(executionContext);
    let formContext = executionContext.getFormContext();
    //get submission name and id
    //https://docs.microsoft.com/en-us/powerapps/developer/model-driven-apps/clientapi/reference/attributes/getvalue
    let submissionUID = formContext.data.entity.getId();
    submissionUID = submissionUID.replace("{", "").replace("}", "");
    let submissionName = formContext.getAttribute("av_name").getValue();
    
    // 1624 Find if user is exempted
    var isExempted = CheckIfExcluded(removeCurlyBrackets(userId).toLowerCase(), submissionUID);
    if (isExempted){
        return;
    }

    let fetchXML = "<fetch version='1.0' output-format='xml-platform' mapping='logical' distinct='false' no-lock='true'>";
    fetchXML += "<entity name='av_coiassessment'>";
    fetchXML += "<attribute name='av_coiassessmentid'/>";
    fetchXML += "<attribute name='av_name'/>";
    fetchXML += "<attribute name='av_submissionid'/>";
    fetchXML += "<order attribute='av_name' descending='false' />";
    fetchXML += "<filter type='and'>";
    fetchXML += "<filter type='or'>";
    fetchXML += "<condition attribute='avtex_overallstatus' operator='eq' value='857220000'/>";
    fetchXML += "<condition attribute='av_status' operator='null' />";
    fetchXML += "</filter>";
    fetchXML += "<condition attribute='av_userid' operator='eq-userid' />";
    fetchXML += "</filter>";
    fetchXML += "<link-entity name='av_submission' from='av_submissionid' to='av_submissionid' link-type='inner' alias='ae'>";
    fetchXML += "<filter type='and'>";
    fetchXML += "<condition attribute='av_submissionid' operator='eq' uitype='av_submission' value='"+submissionUID+"'/>";
    fetchXML += "</filter>";
    fetchXML += "</link-entity>";
    fetchXML += "</entity>";
    fetchXML += "</fetch>";

    //https://docs.microsoft.com/en-us/powerapps/developer/model-driven-apps/clientapi/reference/xrm-webapi/retrievemultiplerecords
    Xrm.WebApi.retrieveMultipleRecords("av_coiassessment", "?fetchXml=" + fetchXML).then(
        function success(result) {
            //if resultset > 0
            if (result.entities.length > 0) {
                //Confirm Dialog stops execution and causes PCF controls to error when loading.
                //this.OpenConfirmDialog(executionContext, result.entities[0]);
                this.AddFormNotification(executionContext, result.entities[0]);
            }          
        },
        function (error) {           
            return;            
        }
    );
}
//https://docs.microsoft.com/en-us/powerapps/developer/model-driven-apps/clientapi/reference/formcontext-i/setformnotification
function AddFormNotification(executionContext, entity) {
    let formContext = executionContext.getFormContext();
    let submissionName = formContext.getAttribute("av_name").getValue();
    formContext.ui.clearFormNotification("COI ASSESSMENT REQUIRED");
    let message = "COI ASSESSMENT REQUIRED. A completed Conflict of Interest Assessment is required prior to performing any activities on the submission.";
    formContext.ui.setFormNotification(message, "WARNING","COI ASSESSMENT REQUIRED");
}
function ClearFormNotification(executionContext, entity) {
    let formContext = executionContext.getFormContext();    
    formContext.ui.clearFormNotification("COI ASSESSMENT REQUIRED");
}
//https://docs.microsoft.com/en-us/powerapps/developer/model-driven-apps/clientapi/reference/xrm-app/addglobalnotification
function AddGlobalNotification(executionContext, entity) {
    let formContext = executionContext.getFormContext();
    let submissionName = formContext.getAttribute("av_name").getValue();
    var result;
    // define notification object
    // define action object
    let gotoLink =
        {
            actionLabel: "Complete COI Assessment",
            eventHandler: function () {
                let entityFormOptions = {};
                entityFormOptions["entityName"] = "av_coiassessment";
                entityFormOptions["entityId"] = entity["av_coiassessmentid"];
                Xrm.Navigation.openForm(entityFormOptions).then(
                    function (success) {
                        //clear the global notification
                        Xrm.App.clearGlobalNotification(this.result);
                        return;
                    },
                    function (error) {
                        return;
                    });
            }
        }
    let notification =
        {
            type: 2,
            level: 3, //warning
            message: "COI ASSESSMENT REQUIRED. A completed Conflict Of Interest Assessment is required prior to performing any activities on submission: "+submissionName+".",
            showCloseButton: true,
            action: gotoLink
        }

    Xrm.App.addGlobalNotification(notification).then(
        function success(result) {
            this.result = result;
            return;
        },
        function (error) {
            return;
        }
    );
}
function OpenConfirmDialog(executionContext, entity) {
    //https://docs.microsoft.com/en-us/powerapps/developer/model-driven-apps/clientapi/reference/xrm-navigation/openconfirmdialog
    const confirmStrings = { text: "You need to complete a COI assessment prior to performing any activities on this Submission.", title: "COI Assessment Required." };
    const confirmOptions = { height: 200, width: 450 };
    Xrm.Navigation.openConfirmDialog(confirmStrings, confirmOptions).then(
        function (success) {
            //OK
            if (success.confirmed) {
                //Open the COI Assesment for the user
                //https://docs.microsoft.com/en-us/powerapps/developer/model-driven-apps/clientapi/reference/xrm-navigation/openform
                let entityFormOptions = {};
                entityFormOptions["entityName"] = "av_coiassessment";
                entityFormOptions["entityId"] = entity["av_coiassessmentid"];

                Xrm.Navigation.openForm(entityFormOptions).then(
                    function (success) {
                        return;
                    },
                    function (error) {
                        return;
                    });
            }
            //CANCEL
            else {
                return;
            }
        }
    );

}

// 1624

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