// Added by A.L. for 5374
// 9.0 conversion
var parentXrmPage = null;
var parentXrmPageContext = null;
var userId = null;
var entityName = "";
var entityId = "";
var formType = null;
var FORM_TYPE_CREATE = 1;
var FORM_TYPE_UPDATE = 2;
var FORM_TYPE_READ_ONLY = 3;
var FORM_TYPE_DISABLED = 4;
var FORM_TYPE_QUICK_CREATE = 5;
var FORM_TYPE_BULK_EDIT = 6;
// end 5374

//7976
var isSysAdmin = false;


function SwitchBPF(executionContext) {
    debugger;
    // 5695 Only run in edit mode
    formType = parentXrmPage.ui.getFormType();
    if (formType != FORM_TYPE_UPDATE) {
        return;
    }
	
	isSysAdmin = false;

    // 5374
    LoadFormContext(executionContext);
    entityName = parentXrmPage.data.entity.getEntityName();
    entityId = removeCurlyBrackets(parentXrmPage.data.entity.getId());
    var submissionRecord = FetchRecordsWithFilter("av_submission", "filter=av_submissionid eq '" + entityId + "'", ["processid"]);

    //4883 - this can cause script error and is not being used at all in this function - commented out
    //let submissionType = formContext.getAttribute("avtex_solicitationtype").getText();

    if (submissionRecord.length > 0) {//4883
        let processId = removeCurlyBrackets(submissionRecord[0]["processid"]);
        processId = processId.toUpperCase();

        if (parentXrmPage.data.process.getActiveProcess()) {
            let activeProcessId = parentXrmPage.data.process.getActiveProcess().getId();
            activeProcessId = activeProcessId.toUpperCase();
            // 5695 Only run if needed
            if (processId != activeProcessId) {
                parentXrmPage.data.process.setActiveProcess(processId, callbackFunction);
            }
        }
        else {
            // 5695 Actual activation for those without an active process
            parentXrmPage.data.process.setActiveProcess(processId, callbackFunction);
        }
    }//4883
	
	//7976
	var context = Xrm.Utility.getGlobalContext();
	var userSettings = context.userSettings;
	var currentUserRoles = context.userSettings.roles;
		
	currentUserRoles.forEach(function(currentElement) {
		if (currentElement.name.toLowerCase() == 'system administrator')
			isSysAdmin = true;					
	})	
	//isSysAdmin = false;	
	parentXrmPage.data.process.addOnPreStageChange(preStageChange);
}

///////////////////////////////////////////////////////////////////////////////////////////////////
//7976
function preStageChange(executionContext) {
	debugger;
	var direction = executionContext.getEventArgs().getDirection();
	if (direction == "Previous") {
		if (!isSysAdmin){
			Xrm.Navigation.openAlertDialog("Previous Stage is not allowed");
			executionContext.getEventArgs().preventDefault();
		}
	}else if (direction == "Next") {
		if (!isSysAdmin){
			Xrm.Navigation.openAlertDialog("Next Stage is not allowed");
			executionContext.getEventArgs().preventDefault();
		}
	}
}
//7976


function callbackFunction(result) {
    if (result == "success") {
        console.log("SwitchBPF - Success");
    }
    else {
        console.log("SwitchBPF - Failed");
    }
}


// Added by A.L. for 5374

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


// end 5374