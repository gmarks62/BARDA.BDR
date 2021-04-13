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
        // Get assignment type for 'Contracting Officer'
        var assignmentTypeRecord = FetchRecordsWithFilter("av_assignmenttype", "filter=av_name eq 'Contracting Officer'", ["av_assignmenttypeid"]);
        var assignmentTypeId = "";
        if (assignmentTypeRecord.length > 0) {
            assignmentTypeId = removeCurlyBrackets(assignmentTypeRecord[0]["av_assignmenttypeid"]);
        }

        var entityFormOptions = {};
        entityFormOptions["entityName"] = "av_coiassessment";
        entityFormOptions["useQuickCreateForm"] = true;

        // Set default values for the Contact form
        var formParameters = {};
        formParameters["av_name"] = userRecord["fullname"];
        var userObject = {};
        userObject.id = userId;
        userObject.entityType = "systemuser";
        formParameters["av_userid"] = userObject;
        var submissionObject = {};
        submissionObject.id = submission_id;
        submissionObject.entityType = "av_submission";
        formParameters["av_submissionid"] = submissionObject;

        // Open the form.
        Xrm.Navigation.openForm(entityFormOptions, formParameters).then(
            function (success) {
                debugger;
                if (success.savedEntityReference != null) {
                    // OK clicked - Save Abstract Assignment record, THEN create SubmissionAssignment record
                    parentXrmPage.data.save().then(function ()
                    {
                        var data = {
                            "av_SubmissionId@odata.bind": "/av_submissions(" + submission_id + ")",
                            "av_AssignmentTypeId@odata.bind": "/av_assignmenttypes(" + assignmentTypeId + ")",
                            "av_name": "Contracting Officer",
                            "av_AssignedToUserId@odata.bind": "/systemusers(" + userId + ")"
                        };
                        Xrm.WebApi.createRecord("av_workflowstepassignment", data);
                        console.log("Submission assignment created");
                    },
                        errorOnSave);
                } else {
                    // Cancel clicked - Set boolean flag back to false
                    parentXrmPage.getAttribute("avtex_assignabstracttome").setValue(false);

                }
            },
            function (error) {
                console.log(error);
            });
    }
}

function errorOnSave(error) {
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
