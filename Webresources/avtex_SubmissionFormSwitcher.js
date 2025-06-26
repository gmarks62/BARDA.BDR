// 9.0 conversion
var parentXrmPage = null;
var parentXrmPageContext = null;
var userId = null;
var entityName = "";
var entityId = "";
var defaultForm = null;

function selectForm(formContext) {
    LoadFormContext(formContext);
    debugger;
    // Check if user is System Administrator
    var rolesToCheck = [];
    rolesToCheck.push("System Administrator");
    var userRoleIds = FetchRecordsWithFilter("systemuserroles", "filter=systemuserid eq '" + removeCurlyBrackets(userId) + "'", ["roleid"]);
    var userRoles = [];
    for (var x = 0; x < userRoleIds.length; x++) {
        userRoles.push(FetchRecord("role", userRoleIds[x]["roleid"], ["name"])["name"]);
    }

    for (var i = 0; i < userRoles.length; i++) {
        if (userRoles[i] == rolesToCheck[0]) {
            // bail
            return;
        }
    }
    // Get current form
    var currentForm = parentXrmPage.ui.formSelector.getCurrentItem();
    var currentFormName = currentForm.getLabel();
    // Adjust access based on security roles
    var submissionEntry = false;
    var crmUser = false;
    for (var i = 0; i < userRoles.length; i++) {
        // ASSUMPTION: Role associated with "Contracting Group" team
        if (userRoles[i] == "BARDA Submission Entry") {
            submissionEntry = true;
        }
    }
    if (!submissionEntry) {
        for (var i = 0; i < userRoles.length; i++) {
            if (userRoles[i] == "BARDA CRM User") {
                crmUser = true;
            }
        }
    }

    // Verify if submission type is populated
    var submissionType = parentXrmPage.getAttribute("av_submissiontypeid").getValue();
    if (submissionType != null) {
        var submissionForm = null;
        var submissionTypeRecord = FetchRecord("av_submissiontype", removeCurlyBrackets(submissionType[0].id), ["av_name"]);
        // 5331 & 5364 added new options to switch including new submission types
        switch (submissionTypeRecord["av_name"]) {
            case "EZ BAA (Abstract)":
            case "EZ BAA (Full Proposal)":
                for (var i = 0; i < parentXrmPage.ui.formSelector.items.getLength(); i++) {
                    if (parentXrmPage.ui.formSelector.items.get(i).getLabel() == currentFormName && currentFormName == "EZ-BAA") {
                        submissionForm = parentXrmPage.ui.formSelector.items.get(i);
                        break;
                    }
                    if (parentXrmPage.ui.formSelector.items.get(i).getLabel() == "EZ-BAA") {
                        defaultForm = parentXrmPage.ui.formSelector.items.get(i);
                    }
                }
                if (submissionForm == null) {
                    submissionForm = defaultForm;
                }
                break;
            case "BAA (White Paper)":
            case "BAA (Full Proposal)":
            case "BAA (Market Research Abstract)":
            case "BAA (Proposal)":
                if (crmUser) {
                    for (var i = 0; i < parentXrmPage.ui.formSelector.items.getLength(); i++) {
                        if (parentXrmPage.ui.formSelector.items.get(i).getLabel() == currentFormName && (currentFormName == "BAA Review" || currentFormName == "BAA Legacy Review")) {
                            submissionForm = parentXrmPage.ui.formSelector.items.get(i);
                            break;
                        }
                        if (parentXrmPage.ui.formSelector.items.get(i).getLabel() == "BAA Review") {
                            defaultForm = parentXrmPage.ui.formSelector.items.get(i);
                        }
                    }
                    if (submissionForm == null) {
                        submissionForm = defaultForm;
                    }
                }
                if (submissionEntry) {
                    for (var i = 0; i < parentXrmPage.ui.formSelector.items.getLength(); i++) {
                        if (parentXrmPage.ui.formSelector.items.get(i).getLabel() == currentFormName && currentFormName == "Contracting Group") {
                            submissionForm = parentXrmPage.ui.formSelector.items.get(i);
                            break;
                        }
                        if (parentXrmPage.ui.formSelector.items.get(i).getLabel() == "Contracting Group") {
                            defaultForm = parentXrmPage.ui.formSelector.items.get(i);
                        }
                    }
                    if (submissionForm == null) {
                        submissionForm = defaultForm;
                    }
                }
                break;
            case "RFI":
                     // 10659
                    for (var i = 0; i < parentXrmPage.ui.formSelector.items.getLength(); i++) {
                        if (parentXrmPage.ui.formSelector.items.get(i).getLabel() == currentFormName && (currentFormName == "RFI")) {
                            submissionForm = parentXrmPage.ui.formSelector.items.get(i);
                            break;
                        }
                        if (parentXrmPage.ui.formSelector.items.get(i).getLabel() == "RFI") {
                            defaultForm = parentXrmPage.ui.formSelector.items.get(i);
                        }
                    }
                    if (submissionForm == null) {
                        submissionForm = defaultForm;
                    }
                break;
            case "RFP":
                     // 10659
                    for (var i = 0; i < parentXrmPage.ui.formSelector.items.getLength(); i++) {
                        if (parentXrmPage.ui.formSelector.items.get(i).getLabel() == currentFormName && (currentFormName == "RFP")) {
                            submissionForm = parentXrmPage.ui.formSelector.items.get(i);
                            break;
                        }
                        if (parentXrmPage.ui.formSelector.items.get(i).getLabel() == "RFP") {
                            defaultForm = parentXrmPage.ui.formSelector.items.get(i);
                        }
                    }
                    if (submissionForm == null) {
                        submissionForm = defaultForm;
                    }
                break;
            case "RTOR":
                // 10659
                    for (var i = 0; i < parentXrmPage.ui.formSelector.items.getLength(); i++) {
                        if (parentXrmPage.ui.formSelector.items.get(i).getLabel() == currentFormName && (currentFormName == "RTOR")) {
                            submissionForm = parentXrmPage.ui.formSelector.items.get(i);
                            break;
                        }
                        if (parentXrmPage.ui.formSelector.items.get(i).getLabel() == "RTOR") {
                            defaultForm = parentXrmPage.ui.formSelector.items.get(i);
                        }
                    }
                    if (submissionForm == null) {
                        submissionForm = defaultForm;
                    }
                break;
        }
        if (submissionForm != null && submissionForm.getLabel() != currentFormName) {
            submissionForm.navigate();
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
