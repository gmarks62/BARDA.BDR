// 9.0 conversion
var parentXrmPage = null;
var parentXrmPageContext = null;
var userId = null;
var entityName = "";
var entityId = "";


function populateHistory() {
    LoadFormContext();
    entityName = parentXrmPage.data.entity.getEntityName();
    entityId = removeCurlyBrackets(parentXrmPage.data.entity.getId());
    // get all workflow steps for this submission
    debugger;
    var workflowSteps = FetchRecordsWithFilter("av_workflowstep", "filter=_av_submissionid_value eq '" + entityId + "'",["av_workflowstepid"]);
    for (var i = 0; i < workflowSteps.length; i++) {
        var audittrailList = FetchRecordsWithFilter("av_audittrailextension",
            "filter=av_entityid eq '" + workflowSteps[i]["av_workflowstepid"] + "' and av_entityname eq 'av_workflowstep' &$orderby=createdon",
            ["av_field", "av_value", "av_operation", "av_parentname", "_av_targetteam_value", "_av_targetuser_value", "createdon"]);
        for (var j = 0; j < audittrailList.length; j++) {
            AddRow(audittrailList[j]);
        }
    }
}

function AddRow(auditTrailArray) {
    var bodyContent = document.getElementById("SubmissionHistoryGrid");
    if (bodyContent) {
        var newRow = document.createElement("tr");
        var newColumnDate = document.createElement("td");
        var newColumnName = document.createElement("td");
        var newColumnField = document.createElement("td");
        var newColumnValue = document.createElement("td");
        var newColumnOperation = document.createElement("td");
       //var newColumnUser = document.createElement("td");
        //var newColumnTeam = document.createElement("td");

        newColumnDate.style = "width:15%!important;";
        newColumnName.style = "width:50%!important;";
        newColumnField.style = "width:10%!important;";
        newColumnValue.style = "width:15%!important;";
        newColumnOperation.style = "width:10%!important;";
        //newColumnUser.style = "width:10%!important;";
        //newColumnTeam.style = "width:15%!important;";

        newColumnDate.innerHTML = formatDateFromCRM(auditTrailArray["createdon"]);
        newColumnName.innerHTML = auditTrailArray["av_parentname"];
        newColumnField.innerHTML = auditTrailArray["av_field"];
        newColumnValue.innerHTML = auditTrailArray["av_value"];
        newColumnOperation.innerHTML = auditTrailArray["av_operation@OData.Community.Display.V1.FormattedValue"];
        //newColumnUser.innerHTML = typeof auditTrailArray["_av_targetuser_value@OData.Community.Display.V1.FormattedValue"] != "undefined" ? auditTrailArray["_av_targetuser_value@OData.Community.Display.V1.FormattedValue"] : "";
        //newColumnTeam.innerHTML = typeof auditTrailArray["_av_targetteam_value@OData.Community.Display.V1.FormattedValue"] != "undefined" ? auditTrailArray["_av_targetteam_value@OData.Community.Display.V1.FormattedValue"] : "";

        newRow.appendChild(newColumnDate);
        newRow.appendChild(newColumnName);
        newRow.appendChild(newColumnField);
        newRow.appendChild(newColumnValue);
        newRow.appendChild(newColumnOperation);
        //newRow.appendChild(newColumnUser);
        //newRow.appendChild(newColumnTeam);

        bodyContent.appendChild(newRow);
    }
}

function formatDateFromCRM(date2Format) {
    var formattedDate = "";
    if (date2Format != null) {
        formattedDate = new Date(date2Format);
        //formattedDate = ("00" + (formattedDate.getMonth() + 1)).slice(-2) + "/" + ("00" + formattedDate.getDate()).slice(-2) + "/" + formattedDate.getFullYear() + " " + ("00" + formattedDate.getHours()).slice(-2) + ":" + ("00" + formattedDate.getMinutes()).slice(-2) + ":" + ("00" + formattedDate.getSeconds()).slice(-2);
        var timeIndicator = " AM";
        var formattedHour = formattedDate.getHours();
        if (formattedHour > 12) {
            timeIndicator = " PM";
            formattedHour = formattedHour - 12;
        }
        formattedDate = ("00" + (formattedDate.getMonth() + 1)).slice(-2).replace(/^0+/, '') +
            "/" + ("00" + formattedDate.getDate()).slice(-2).replace(/^0+/, '') +
            "/" + formattedDate.getFullYear() +
            " " + FormatTime(formattedHour)  +
            ":" + ("00" + formattedDate.getMinutes()).slice(-2) +
            ":" + ("00" + formattedDate.getSeconds()).slice(-2) +
            timeIndicator;

    }
    return formattedDate;
}

function FormatTime(timeValue) {
    // Works on hour, minute and second
    var formattedTime = ("00" + timeValue).slice(-2);
    if (timeValue != 0) {
        formattedTime = formattedTime.replace(/^0+/, '');
    } 
    return formattedTime;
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