// 9.0 conversion
var parentXrmPage = null;
var parentXrmPageContext = null;
var userId = null;
var entityName = "";
var entityId = "";

function formBusinessRules(formContext) {
    LoadFormContext(formContext);
    // 6991
    if (parentXrmPage.getAttribute("avtex_casetypeid") != null) { 
        parentXrmPage.getAttribute("avtex_casetypeid").setRequiredLevel("required"); 
    }
    if (parentXrmPage.getAttribute("avtex_casetypeid") != null) {
        parentXrmPage.getAttribute("avtex_casesubtypeid").setRequiredLevel("required");
    }
    if (parentXrmPage.getAttribute("prioritycode") != null) {
        parentXrmPage.getAttribute("prioritycode").setRequiredLevel("required");
    }
    if (parentXrmPage.getAttribute("avtex_categoryid") != null) {
        parentXrmPage.getAttribute("avtex_categoryid").setRequiredLevel("required");
    }
    if (parentXrmPage.getAttribute("avtex_subcategory") != null) {
        parentXrmPage.getAttribute("avtex_subcategory").setRequiredLevel("required");
    }
    if (parentXrmPage.getAttribute("avtex_casesystemimpact") != null) {
        parentXrmPage.getAttribute("avtex_casesystemimpact").setRequiredLevel("required");
    }
    if (parentXrmPage.getAttribute("description") != null) {
        parentXrmPage.getAttribute("description").setRequiredLevel("required");
    }
}

//////////////////////////////////////////////////
//User Story 11159 - Task 11371 - GLM - 09/26/2025
function adjustApprovalGrantedRequirements(executionContext)
{
	LoadFormContext(executionContext);
	
	var approvalGranted = false;
	
	if (parentXrmPage.getAttribute("avtex_approvalgranted") !== null && parentXrmPage.getAttribute("avtex_approvalgranted").getValue() !== null)
		approvalGranted = parentXrmPage.getAttribute("avtex_approvalgranted").getValue();
	
	if (approvalGranted === true)
	{
		if (parentXrmPage.getAttribute("avtex_caseapprovedbyrole") != null) { 
			parentXrmPage.getAttribute("avtex_caseapprovedbyrole").setRequiredLevel("required"); 
		}
		
		if (parentXrmPage.getAttribute("avtex_approvedby") != null) {
			parentXrmPage.getAttribute("avtex_approvedby").setRequiredLevel("required");
		}
		
		if (parentXrmPage.getAttribute("avtex_approvedon") != null) {
			parentXrmPage.getAttribute("avtex_approvedon").setRequiredLevel("required");

			if (parentXrmPage.getAttribute("avtex_approvedon").getValue() === null)
			{
				parentXrmPage.getAttribute("avtex_approvedon").setValue(new Date());
			}
		}
	}else{
		if (parentXrmPage.getAttribute("avtex_caseapprovedbyrole") != null) { 
			parentXrmPage.getAttribute("avtex_caseapprovedbyrole").setRequiredLevel("none"); 
		}
		
		if (parentXrmPage.getAttribute("avtex_approvedby") != null) {
			parentXrmPage.getAttribute("avtex_approvedby").setRequiredLevel("none");
		}
		
		if (parentXrmPage.getAttribute("avtex_approvedon") != null) {
			parentXrmPage.getAttribute("avtex_approvedon").setRequiredLevel("none");

			parentXrmPage.getAttribute("avtex_approvedon").setValue(null);
		}		
	}
}
//////////////////////////////////////////////////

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