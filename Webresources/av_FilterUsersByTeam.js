// 9.0 conversion
var parentXrmPage = null;
var parentXrmPageContext = null;
var userId = null;
var entitySetName = "";
var entityName = "";
var entityId = "";


// DEPRECATED: Was used when launched from workflow step
//function CreateUserFilter(formContext) {
//    // this runs from Workflow Step
//    LoadFormContext(formContext);
//    entityName = parentXrmPage.data.entity.getEntityName();
//    entityId = removeCurlyBrackets(parentXrmPage.data.entity.getId());
//    entitySetName = FetchEntitySetName(entityName);
//    userId = removeCurlyBrackets(userId);
//    debugger;
//    // fetch parent workflowstep
//    var parentWorkflowStep = FetchRecord("av_workflowstep", removeCurlyBrackets(parentXrmPage.getAttribute("av_workflowstepid").getValue()[0].id), ["_av_submissionid_value"]);
//    if (parentWorkflowStep != null) {
//        // fetch team (team that owns submission record)
//        var submissionRecord = FetchRecord("av_submission", parentWorkflowStep["_av_submissionid_value"], ["_owningteam_value"]);
//        var fetchXml = "";
//        fetchXml += "<filter type='and'>";
//        fetchXml += "<condition attribute='systemuserid' operator='in'>";
//        // Get all users and exclude current user
//        var userList = FetchRecordsWithFilter("teammembership", "filter=teamid eq '" + submissionRecord["_owningteam_value"] + "'", ["systemuserid"]);
//        for (var t = 0; t < userList.length; t++) {
//            //if (userList[t]["systemuserid"] != userId.toLowerCase()) {
//                fetchXml += "<value>{" + userList[t]["systemuserid"] + "}</value>";
//            //}
//        }
//        fetchXml += "</condition>";
//        fetchXml += "</filter>";
//        parentXrmPage.getControl("av_assignedtouserid").addPreSearch(function () { parentXrmPage.getControl("av_assignedtouserid").addCustomFilter(fetchXml); });
//    }
//}

function CreateUserFilter(formContext) {
    // this runs from Workflow Step
    LoadFormContext(formContext);
    entityName = parentXrmPage.data.entity.getEntityName();
    entityId = removeCurlyBrackets(parentXrmPage.data.entity.getId());
    entitySetName = FetchEntitySetName(entityName);
    userId = removeCurlyBrackets(userId);
    debugger;
    // fetch team (team that owns submission record)
    var submissionRecord = FetchRecord("av_submission", removeCurlyBrackets(parentXrmPage.getAttribute("av_submissionid").getValue()[0].id), ["_owningteam_value"]);
        var fetchXml = "";
        fetchXml += "<filter type='and'>";
        fetchXml += "<condition attribute='systemuserid' operator='in'>";
        // Get all users and exclude current user
        var userList = FetchRecordsWithFilter("teammembership", "filter=teamid eq '" + submissionRecord["_owningteam_value"] + "'", ["systemuserid"]);
        for (var t = 0; t < userList.length; t++) {
            //if (userList[t]["systemuserid"] != userId.toLowerCase()) {
            fetchXml += "<value>{" + userList[t]["systemuserid"] + "}</value>";
            //}
        }
        fetchXml += "</condition>";
        fetchXml += "</filter>";
        parentXrmPage.getControl("av_assignedtouserid").addPreSearch(function () { parentXrmPage.getControl("av_assignedtouserid").addCustomFilter(fetchXml); });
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
