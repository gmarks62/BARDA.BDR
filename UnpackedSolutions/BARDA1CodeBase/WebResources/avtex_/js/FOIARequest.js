function setGatekeeper(executionContext){
formContext = executionContext.getFormContext(); 
if (formContext.ui.getFormType() == 1 && formContext.getAttribute("avtex_gatekeepr") != null){//Create form
var gatekeeper = formContext.getAttribute("avtex_gatekeepr");
var globalContext = Xrm.Utility.getGlobalContext();
var setLookup = new Array();
setLookup[0] = new Object();
setLookup[0].id = globalContext.getUserId();
setLookup[0].name = globalContext.getUserName();
setLookup[0].entityType = "systemuser";
gatekeeper.setValue(setLookup);
}
}

function setDCMAPOC(executionContext){
formContext = executionContext.getFormContext(); 	
var taskTypeVal = formContext.getAttribute("avtex_requesttasktype").getValue();
var DMCA = formContext.getAttribute("avtex_dcmapoc");
if (DMCA != null){
if (taskTypeVal != null){
	 var requestType = FetchRecord("avtex_foiarequesttype", formContext.getAttribute("avtex_requesttasktype").getValue()[0].id, ["_avtex_defaultdcma_value"]);
	 var dcmaId = requestType._avtex_defaultdcma_value;
	 if (dcmaId != null){
		 var dcmaName = requestType["_avtex_defaultdcma_value@OData.Community.Display.V1.FormattedValue"];
		 var setLookup = new Array();
			setLookup[0] = new Object();
			setLookup[0].id = dcmaId;
			setLookup[0].name = dcmaName;
			setLookup[0].entityType = "systemuser";
			DMCA.setValue(setLookup);
		}
		else {
			DMCA.setValue(null);
		}
}
else {
	DMCA.setValue(null);
}
}	
}
function setLeadershipPOC(executionContext){
    formContext = executionContext.getFormContext(); 	
    var taskTypeVal = formContext.getAttribute("avtex_requesttasktype").getValue();
    var POC = formContext.getAttribute("avtex_leadershippoc");
    if (POC != null){
    if (taskTypeVal != null){
         var requestType = FetchRecord("avtex_foiarequesttype", formContext.getAttribute("avtex_requesttasktype").getValue()[0].id, ["_avtex_defaultleadershippoc_value"]);
         var pocId = requestType._avtex_defaultleadershippoc_value;
         if (pocId != null){
             var pocName = requestType["_avtex_defaultleadershippoc_value@OData.Community.Display.V1.FormattedValue"];
             var setLookup = new Array();
                setLookup[0] = new Object();
                setLookup[0].id = pocId;
                setLookup[0].name = pocName;
                setLookup[0].entityType = "systemuser";
                POC.setValue(setLookup);
            }
            else {
                POC.setValue(null);
            }
    }
    else {
        POC.setValue(null);
    }
    }	
    }
function removeCurlyBrackets(stringToClean) {
    if (stringToClean != null && stringToClean != "") {
        return stringToClean.replace("{", "").replace("}", "");
    }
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


function getClientUrl() {
    //Get the organization URL
	return Xrm.Utility.getGlobalContext().getClientUrl();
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

function getCurrentUserSecurityRolesIfFOIAGatekeeper(){
debugger;
    var value=false;
    var userRoles=Xrm.Utility.getGlobalContext().userSettings;
    if(Object.keys(userRoles.roles._collection).length>0)
    {
        for ( var rolidcollection in userRoles.roles._collection)
        {
           var currentUserRoles= Xrm.Utility.getGlobalContext().userSettings.roles._collection[rolidcollection].name;    
           if(currentUserRoles.toLowerCase() == "barda foia gatekeeper" || currentUserRoles.toLowerCase() == "system administrator")
           {
               value=true;
               break;
           }
        }
    }
    return value; 
}