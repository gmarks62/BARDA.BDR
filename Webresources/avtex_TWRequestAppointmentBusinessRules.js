// 9.0 conversion
var parentXrmPage = null;
var parentXrmPageContext = null;
var userId = null;
var entityName = "";
var entityId = "";
 
function TWRequestBusinessRules(formContext) {
    // US#3558
    LoadFormContext(formContext);
    debugger;
    if (parentXrmPage.getAttribute("regardingobjectid").getValue() != null){//7710
        var entityType = parentXrmPage.getAttribute("regardingobjectid").getValue()[0].entityType;;
        if (entityType == "avtex_techwatchsubmission") {
            // Fetch Techwatch Submission
            var techWatchSubmissionRecord =
                FetchRecord("avtex_techwatchsubmission", parentXrmPage.getAttribute("regardingobjectid").getValue()[0].id,
                    ["_avtex_submittedbyid_value", "_avtex_technicalpointofcontactid_value"]);
            // Populate required attendees
            var attendees = new Array();
            var singleAttendee = new Object();
            if (techWatchSubmissionRecord["_avtex_submittedbyid_value"] != null) {
                singleAttendee.id = techWatchSubmissionRecord["_avtex_submittedbyid_value"];
                singleAttendee.name = techWatchSubmissionRecord["_avtex_submittedbyid_value@OData.Community.Display.V1.FormattedValue"];
                singleAttendee.entityType = "contact";
                attendees.push(singleAttendee);
            }
            if (techWatchSubmissionRecord["_avtex_technicalpointofcontactid_value"] != null) {
                singleAttendee = new Object();
                singleAttendee.id = techWatchSubmissionRecord["_avtex_technicalpointofcontactid_value"];
                singleAttendee.name = techWatchSubmissionRecord["_avtex_technicalpointofcontactid_value@OData.Community.Display.V1.FormattedValue"];
                singleAttendee.entityType = "contact";
                attendees.push(singleAttendee);
            }
            // Fetch Meeting Participants
            var twMeetingParticipantArray =
                FetchRecordsWithFilter("avtex_techwatchmeetingparticipants",
                    "filter=_avtex_techwatchsubmissionid_value eq '" + parentXrmPage.getAttribute("regardingobjectid").getValue()[0].id + "'", ["_avtex_contactid_value"])
            for (var i = 0; i < twMeetingParticipantArray.length; i++) {
                if (twMeetingParticipantArray[i]["_avtex_contactid_value"] != null)
                {
                    singleAttendee = new Object();
                    singleAttendee.id = twMeetingParticipantArray[i]["_avtex_contactid_value"];
                    singleAttendee.name = twMeetingParticipantArray[i]["_avtex_contactid_value@OData.Community.Display.V1.FormattedValue"];
                    singleAttendee.entityType = "contact";
                    attendees.push(singleAttendee);
                }
            }
            //
            parentXrmPage.getAttribute("requiredattendees").setValue(attendees);
        }
    }
 
 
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