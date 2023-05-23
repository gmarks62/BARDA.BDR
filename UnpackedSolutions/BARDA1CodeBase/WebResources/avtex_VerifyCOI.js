// 9.0 conversion
var parentXrmPage = null;
var parentXrmPageContext = null;
var userId = null;
var entityName = "";
var entityId = "";

function verifyCOIStatus(formContext) {
    LoadFormContext(formContext);
    var errorMessage = "";
    var isAllowed = false;
    userId = removeCurlyBrackets(userId);
    debugger;

    var submissionId = removeCurlyBrackets(parentXrmPage.getAttribute("avtex_submissionid").getValue()[0].id);
    if (submissionId != null) {
        // 1624 Find if user is exempted
        var isExempted = CheckIfExcluded(userId.toLowerCase(), submissionId);
        if (!isExempted) {
            //
            var coiRecord = FetchRecordsWithFilter("av_coiassessment", "filter=_av_submissionid_value eq '" + submissionId + "' and _av_userid_value eq '" + userId + "' and statecode eq 0", ["avtex_overallstatus", "av_status"]);
            if (coiRecord.length == 0) {
                isAllowed = false;
                errorMessage = "User does not have a Conflict of Interest assessment record";
            } else {
                // use overall status
                var overallStatus = coiRecord[0]["avtex_overallstatus@OData.Community.Display.V1.FormattedValue"];
                if (overallStatus != "No Conflict" && overallStatus != "Override Conflict") {
                    isAllowed = false;
                    errorMessage = "Conflict of Interest has not been verified";
                }
                else {
                    isAllowed = true;
                }
            }
            //
            if (isAllowed) {
                parentXrmPage.ui.clearFormNotification("noCOI");
            } else {
                parentXrmPage.ui.setFormNotification(errorMessage, "INFO", "noCOI");
            }
        }
    }

}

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
        // 1562 Exclude members of Contracting roup
        if (VerifyMembershipContractingGroupTeam()) {
            isExcluded = true;
        }// end 1562
    }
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
