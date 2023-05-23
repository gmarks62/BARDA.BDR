// 9.0 conversion
var parentXrmPage = null;
var parentXrmPageContext = null;
var userId = null;
var entitySetName = "";
var entityName = "";
var entityId = "";

var formType = null;
var FORM_TYPE_CREATE = 1;
var FORM_TYPE_UPDATE = 2;
var FORM_TYPE_READ_ONLY = 3;
var FORM_TYPE_DISABLED = 4;
var FORM_TYPE_QUICK_CREATE = 5;
var FORM_TYPE_BULK_EDIT = 6;


function submissionBusinessRules(formContext) {
    LoadFormContext(formContext);
    debugger;
    // Filter solicitations by validity range
    var today = new Date();
    today = today.getFullYear().toString() + "-" + (today.getMonth() + 1).toString() + "-" + today.getDate().toString();
    var fetchXml = "";
    fetchXml += "<filter type='and'>";
    fetchXml += "<filter type='or'>";
    fetchXml += "<filter type='and'>";
    fetchXml += "<condition attribute='avtex_opendate' operator='null' />";
    fetchXml += "<condition attribute='avtex_closedate' operator='null' />";
    fetchXml += "</filter>";
    fetchXml += "<filter type='and'>";
    fetchXml += "<condition attribute='avtex_opendate' operator='on-or-before' value='" + today + "' />";
    fetchXml += "<condition attribute='avtex_closedate' operator='on-or-after' value='" + today + "' />";
    fetchXml += "</filter>";
    fetchXml += "<filter type='and'>";
    fetchXml += "<condition attribute='avtex_opendate' operator='on-or-before' value='" + today + "' />";
    fetchXml += "<condition attribute='avtex_closedate' operator='null' />";
    fetchXml += "</filter>";
    fetchXml += "<filter type='and'>";
    fetchXml += "<condition attribute='avtex_opendate' operator='null' />";
    fetchXml += "<condition attribute='avtex_closedate' operator='on-or-after' value='" + today + "' />";
    fetchXml += "</filter>";
    fetchXml += "</filter>";
    fetchXml += "</filter>";

    // 
    parentXrmPage.getControl("avtex_submissionsolicitationid").addPreSearch(function () { parentXrmPage.getControl("avtex_submissionsolicitationid").addCustomFilter(fetchXml); });
    // 2397
    var submissionType = parentXrmPage.getAttribute("av_submissiontypeid").getValue();
    if (submissionType != null) {
        var submissionTypeRecord = FetchRecord("av_submissiontype", removeCurlyBrackets(submissionType[0].id), ["av_name"]);
        switch (submissionTypeRecord["av_name"]) {
            case "EZ BAA (Abstract)":
                // Set appropriate Technical Review subgrid
                var tabSubgrids = parentXrmPage.ui.tabs.get("tab_7"); // Label: EZ-BAA Technical Review
                if (tabSubgrids != null) {
                    var abstractSection = tabSubgrids.sections.get("tab_7_section_2");
                    var fullSection = tabSubgrids.sections.get("tab_7_section_3");
                    if (abstractSection != null && fullSection != null) {
                        abstractSection.setVisible(true);
                        fullSection.setVisible(false);
                    }
                }
                break;
            case "EZ BAA (Full Proposal)":
                // Set appropriate Technical Review subgrid
                var tabSubgrids = parentXrmPage.ui.tabs.get("tab_7"); // Label: EZ-BAA Technical Review
                if (tabSubgrids != null) {
                    var abstractSection = tabSubgrids.sections.get("tab_7_section_2");
                    var fullSection = tabSubgrids.sections.get("tab_7_section_3");
                    if (abstractSection != null && fullSection != null) {
                        abstractSection.setVisible(false);
                        fullSection.setVisible(true);
                    }
                }
                break;
        }
    }
    // 2285 Make 'Proposal Type' read-only when not in create mode
    formType = parentXrmPage.ui.getFormType();
    if (formType != FORM_TYPE_CREATE && formType != FORM_TYPE_QUICK_CREATE) {
        if (parentXrmPage.getControl("avtex_proposaltype")) {
            parentXrmPage.getControl("avtex_proposaltype").setDisabled(true);
        }
    }
}


function UpdateSubmissionTypeOptionset(formContext) {
    LoadFormContext(formContext);
    debugger;
    var solicitation = parentXrmPage.getAttribute("avtex_submissionsolicitationid").getValue();
    if (solicitation != null) {
        var solicitationRecord = FetchRecord("avtex_solicitation", removeCurlyBrackets(solicitation[0].id), ["avtex_solicitationtype"]);
        if (solicitationRecord["avtex_solicitationtype"] != null) {
            var solicitationTypeLabel = solicitationRecord["avtex_solicitationtype@OData.Community.Display.V1.FormattedValue"];
            var submissionTypes = parentXrmPage.getAttribute("avtex_solicitationtype").getOptions();
            for (var i = 0; i < submissionTypes.length; i++) {
                if (submissionTypes[i].text == solicitationTypeLabel) {
                    parentXrmPage.getAttribute("avtex_solicitationtype").setValue(submissionTypes[i].value);
                    parentXrmPage.getAttribute("avtex_solicitationtype").fireOnChange();
                    break;
                }
            }
        }
    }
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

///////////////////////////////////////////////////////////
//GLM - Added 08/26/2022 - User Story #3192
function showHideSubGridsBasedOnProposalType(formContext){
	debugger;
	LoadFormContext(formContext);
	
	var proposalType = parentXrmPage.getAttribute("avtex_proposaltype");
    var proposalTypeLabel = proposalType.getText();
	if (proposalType != null){
		var proposalTypeValue = proposalType.getValue();
		if (proposalTypeValue != null){
			if (proposalTypeLabel === "White Paper" || proposalTypeLabel === "Market Research Abstract"){ //5944 Added Market Research Abstract
				parentXrmPage.getControl('CostProposals').setVisible(false);//Hide
				parentXrmPage.getControl('IGCE_Documents').setVisible(false);//Hide
			}else{
				parentXrmPage.getControl('CostProposals').setVisible(true);//Show
				parentXrmPage.getControl('IGCE_Documents').setVisible(true);//Show				
			}
			
			//Begin 5215
			var thisTab = parentXrmPage.ui.tabs.get("tab_11"); // Organization Tab
			if (thisTab != null){
				var sectionObj = thisTab.sections.get("WorkSiteList");//Worksite Locations container
				if (sectionObj != null){
					if (proposalTypeLabel != "Full Proposal"){
						//hide the section Worksite locations
						sectionObj.setVisible(false);//Hide
					}else{
						//show the section Worksite locations
						sectionObj.setVisible(true);//Show
					}
				}
			}
			//End 5215
		}
	}
}
//end #3192
///////////////////////////////////////////////////////////

///////////////////////////////////////////////////////////
//Begin 5215
function showHideWorkSiteLocationsBasedOnProposalType(formContext){
	debugger;
	LoadFormContext(formContext);
	
	var proposalType = parentXrmPage.getAttribute("avtex_proposaltype");
    var proposalTypeLabel = proposalType.getText();
	if (proposalType != null){
		var proposalTypeValue = proposalType.getValue();
		if (proposalTypeValue != null){		
			
			var thisTab = parentXrmPage.ui.tabs.get("tab_11"); // Organization Tab
			if (thisTab != null){
				var sectionObj = thisTab.sections.get("WorkSiteList");//Worksite Locations container
				if (sectionObj != null){
					if (proposalTypeLabel != "Full Proposal"){
						//hide the section Worksite locations
						sectionObj.setVisible(false);//Hide
					}else{
						//show the section Worksite locations
						sectionObj.setVisible(true);//Show
					}
				}
			}			
		}
	}
}
//End 5215
///////////////////////////////////////////////////////////