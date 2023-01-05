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
    var userRoleIds = FetchRecordsWithFilter("systemuserroles","filter=systemuserid eq '"+ removeCurlyBrackets(userId)+"'",["roleid"]);
    var userRoles = [];
    for (var x=0; x < userRoleIds.length; x++){
        userRoles.push(FetchRecord("role",userRoleIds[x]["roleid"],["name"])["name"]);
    }

    for (var i = 0; i < userRoles.length; i++) {
        if (userRoles[i] == rolesToCheck[0]) {
            // bail
            return;
        }
    }
	
	var avtex_proposaltype = null;
	var avtex_proposaltype_formatted = null;	
	
	var submission = parentXrmPage.getAttribute("avtex_submissionid");
	if (submission != null){
		var submissionId = submission.getValue()[0].id;
		//get proposal type
		
		
		var req = new XMLHttpRequest();
		req.open("GET", Xrm.Utility.getGlobalContext().getClientUrl() + "/api/data/v9.2/av_submissions("+removeCurlyBrackets(submissionId)+")?$select=avtex_proposaltype", false);
		req.setRequestHeader("OData-MaxVersion", "4.0");
		req.setRequestHeader("OData-Version", "4.0");
		req.setRequestHeader("Content-Type", "application/json; charset=utf-8");
		req.setRequestHeader("Accept", "application/json");
		req.setRequestHeader("Prefer", "odata.include-annotations=*");
		req.onreadystatechange = function () {
			if (this.readyState === 4) {
				req.onreadystatechange = null;
				if (this.status === 200) {
					var result = JSON.parse(this.response);
					console.log(result);
					// Columns
					var av_submissionid = result["av_submissionid"]; // Guid
					avtex_proposaltype = result["avtex_proposaltype"]; // Choice
					avtex_proposaltype_formatted = result["avtex_proposaltype@OData.Community.Display.V1.FormattedValue"];
				} else {
					console.log(this.responseText);
				}
			}
		};
		req.send();
		
		// Get current form
		var currentForm = parentXrmPage.ui.formSelector.getCurrentItem();
		var currentFormName = currentForm.getLabel();
		var reviewForm = null;
		
		switch(avtex_proposaltype_formatted.toUpperCase()){
			case "FULL PROPOSAL":
			case "WHITE PAPER":
				for (var i = 0; i < parentXrmPage.ui.formSelector.items.getLength(); i++) {
					if (parentXrmPage.ui.formSelector.items.get(i).getLabel() == currentFormName  && currentFormName == "Technical Review - Legacy") {
						reviewForm = parentXrmPage.ui.formSelector.items.get(i);
						break;
					}
					
					if (parentXrmPage.ui.formSelector.items.get(i).getLabel() == currentFormName  && currentFormName == "Technical Review - Legacy Admin") {
						reviewForm = parentXrmPage.ui.formSelector.items.get(i);
						break;
					}
					
					if (parentXrmPage.ui.formSelector.items.get(i).getLabel() == "Technical Review - Legacy"){
						defaultForm = parentXrmPage.ui.formSelector.items.get(i);
					}
				}
				if (reviewForm == null){
					reviewForm = defaultForm;
				}			
				break;
				
			case "MARKET RESEARCH ABSTRACT":
			case "PROPOSAL":
				for (var i = 0; i < parentXrmPage.ui.formSelector.items.getLength(); i++) {
					if (parentXrmPage.ui.formSelector.items.get(i).getLabel() == currentFormName  && currentFormName == "Technical Review") {
						reviewForm = parentXrmPage.ui.formSelector.items.get(i);
						break;
					}
					
					if (parentXrmPage.ui.formSelector.items.get(i).getLabel() == currentFormName  && currentFormName == "Technical Review - Admin") {
						reviewForm = parentXrmPage.ui.formSelector.items.get(i);
						break;
					}
					
					if (parentXrmPage.ui.formSelector.items.get(i).getLabel() == "Technical Review"){
						defaultForm = parentXrmPage.ui.formSelector.items.get(i);
					}
				}
				if (reviewForm == null){
					reviewForm = defaultForm;
				}				
				break;
				
			default:
				break;
		}
		
		if (reviewForm != null && reviewForm.getLabel() != currentFormName) {
            reviewForm.navigate();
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