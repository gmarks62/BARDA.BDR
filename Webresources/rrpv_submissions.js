var isSysAdmin = false;
var isPowerUser = false;
var isCMFUser = false;

////////////////////////////////////////////////////////////////////
//GLM  - story 8882 - 11/13/2024
var isOTAOUser = false;
////////////////////////////////////////////////////////////////////

////////////////////////////////////////////////////////////////////
//GLM  - story 9456 - 11/14/2024
var isProgramUser = false;
////////////////////////////////////////////////////////////////////

////////////////////////////////////////////////////////////////////
//GLM  - story 9259 - 11/18/2024
//var isObserverUser = false;
//var doNotLoad = false;
////////////////////////////////////////////////////////////////////

///////////////////////////////////////////////////////////////////////////////////////////////////
function onPageLoad(executionContext){
	"use strict";
	var formContext = executionContext.getFormContext();	
	debugger;
	resetForm(formContext);
	
	//if (doNotLoad === true)
	//{
	//	var alertStrings = { confirmButtonLabel: "Ok", text: "You cannot access this record yet.  You must clear COI first.", title: "You are an Observer Reviewer" };
	//	var alertOptions = { height: 120, width: 260 };
	//	Xrm.Navigation.openAlertDialog(alertStrings, alertOptions).then(
	//		function (success) {
	//			console.log("Alert dialog closed");
	//			formContext.ui.close();
	//		},
	//		function (error) {
	//			console.log(error.message);
	//			formContext.ui.close();
	//		}
	//	);		
	//	
	//	return;
	//}
	
	////////////////////////////////////////////////////////////////////
	//GLM  - story 8882 - 11/13/2024		
	//toggleInBasketReason(executionContext);
	////////////////////////////////////////////////////////////////////
}

///////////////////////////////////////////////////////////////////////////////////////////////////
function completenessCheckUpdatesRequested(executionContext){
	"use strict";
	var formContext = executionContext.getFormContext();
	var field = formContext.getAttribute('rrpv_isproposalcomplete');
	if(field.getValue() !== null)
	{
		if (field.getValue() === 100000001)
		{
			formContext.getAttribute('rrpv_submissionstatus').setValue(100000002);
		}
		else
		{		
			formContext.getAttribute('rrpv_submissionstatus').setValue(100000000);
		}
	}	
}

///////////////////////////////////////////////////////////////////////////////////////////////////
function resetForm(formContext){
	debugger;
	"use strict";
	var context = Xrm.Utility.getGlobalContext();
	var userSettings = context.userSettings;
	var currentUserId = userSettings.userId;
	var currentUserRoles = context.userSettings.roles;
		
	currentUserRoles.forEach(function(currentElement) {
		if (currentElement.name.toLowerCase() === 'system administrator')
			isSysAdmin = true;
		if (currentElement.name.toLowerCase() === 'rrpv power user')
			isPowerUser = true;		
		if (currentElement.name.toLowerCase() === 'rrpv cmf user')
			isCMFUser = true;

		////////////////////////////////////////////////////////////////////
		//GLM  - story 9456 - 11/14/2024
		if (currentElement.name.toLowerCase() === 'rrpv program user')
			isProgramUser = true;
		////////////////////////////////////////////////////////////////////
	})	
	
	currentUserId = currentUserId.replace("{","").replace("}","").toLowerCase();
	
	var submissionId = formContext.data.entity.getId();
	submissionId = submissionId.replace("{","").replace("}","").toLowerCase();
	
	
	////////////////////////////////////////////////////////////////////
	//GLM  - story 9259 - 11/18/2024
	//isObserverUser = isThisSpecificReviewerUser('Observer', currentUserId, submissionId);		
	//
	//if (isObserverUser === true)
	//{
	//	if (!hasUserClearedCOI(submissionId, currentUserId))
	//	{	
	//		doNotLoad = true;			
	//		return;
	//	}
	//	else
	//	{
	//		formContext.data.entity.attributes.forEach(function (attribute, index) {
	//			let control = formContext.getControl(attribute.getName());
	//			if (control) {
	//			  control.setDisabled(true)
	//			}
	//		  });			
	//	}
	//}	
	
	////////////////////////////////////////////////////////////////////
	//GLM  - story 8882 - 11/13/2024
	isOTAOUser = isThisSpecificReviewerUser('OTAO', currentUserId, submissionId);
	
	if (isOTAOUser === true || isCMFUser === true || isSysAdmin === true || isPowerUser === true || isProgramUser === true){
		formContext.getControl('rrpv_inbasket').setDisabled(false);
		formContext.getControl('rrpv_inbasketreason').setDisabled(false);		
	}
	else{
		formContext.getControl('rrpv_inbasket').setDisabled(true);
		formContext.getControl('rrpv_inbasketreason').setDisabled(true);			
	}

	////////////////////////////////////////////////////////////////////
	
	initializeForm(formContext);
	lockAllBPFFields(formContext);
	formContext.data.process.addOnPreStageChange(preStageChange);
	
	var currentRpp = formContext.getAttribute('rrpv_requestforprojectproposalid');
	
	if (currentRpp !== null){
		if (currentRpp.getValue() !== null){
			var currentRppId = currentRpp.getValue()[0].id;
			currentRppId = currentRppId.replace("{","").replace("}","");
			var activeStage = formContext.data.process.getActiveStage();	
			handleCurrentStage(formContext, activeStage, currentRppId, currentUserId);
		}
	}
}

////////////////////////////////////////////////////////////////////
//GLM  - story 8882 - 11/13/2024
function toggleInBasketReason(executionContext)
{
	"use strict";
	var formContext = executionContext.getFormContext();
	if (formContext.getAttribute('rrpv_inbasket') !== null)
	{
		if (formContext.getAttribute('rrpv_inbasket').getValue() !== null)
		{
			var inBasketValue = formContext.getAttribute('rrpv_inbasket').getValue();
			formContext.getControl('rrpv_inbasketreason').setVisible(inBasketValue);
			
			if (inBasketValue === false)
			{
				formContext.getAttribute('rrpv_inbasketreason').setValue(null);
				resetSubmissionStatus(formContext, false);
			}
			else
			{
				resetSubmissionStatus(formContext, true);
			}
		}
		else
		{
			formContext.getControl('rrpv_inbasketreason').setVisible(false);
		}
	}
	
	resetForm(formContext);
}

//GLM  - story 8882 - 11/13/2024
///////////////////////////////////////////////////////////////////////////////////////////////////
function resetSubmissionStatus(formContext, isInBasket)
{
	var submissionId = formContext.data.entity.getId();
	submissionId = submissionId.replace("{","").replace("}","").toLowerCase();
	
	if(isInBasket)
	{
		if(formContext.getAttribute('rrpv_submissionstatus') !== null && formContext.getAttribute('rrpv_submissionstatus').getValue() !== null)
		{
			var prebasketValue = formContext.getAttribute('rrpv_submissionstatus').getValue();
			formContext.getAttribute('rrpv_prebasketstatus').setValue(prebasketValue);			
			setOptionSetByLabel(formContext, 'rrpv_submissionstatus', 'In Basket');
		}
	}
	else
	{
		if(formContext.getAttribute('rrpv_prebasketstatus') != null && formContext.getAttribute('rrpv_prebasketstatus').getValue() !== null)
		{	
			var currStatus = formContext.getAttribute('rrpv_prebasketstatus').getValue(); 
			formContext.getAttribute('rrpv_submissionstatus').setValue(currStatus);			
			//formContext.getControl('rrpv_submissionstatus').setValue(currStatus);
		}
	}
}

function setOptionSetByLabel(formContext, fieldName, label) {
    try {
        var control = formContext.getAttribute(fieldName);

        if (control.getAttributeType() === "optionset") {
            var options = control.getOptions();

            for (var i = 0; i < options.length; i++) {
                if (options[i].text.toLowerCase() === label.toLowerCase()) {
                    control.setValue(options[i].value);					
                    break;
                }
            }
        } else {
            alert("Invalid field type or field not found. Field type should be OptionSet");
        }
    } catch (e) {
        alert("Error in setOptionSetByLabel: " + e);
    }
}

//GLM  - story 9259 - 11/18/2024
///////////////////////////////////////////////////////////////////////////////////////////////////
function hasUserClearedCOI(submissionId, userId)
{
	var coiCleared = false;
	
	var req = new XMLHttpRequest();
	req.open("GET", Xrm.Utility.getGlobalContext().getClientUrl() + "/api/data/v9.2/rrpv_coiassessments?$select=rrpv_coistatus&$filter=(_rrpv_submissionid_value eq "+submissionId+" and _rrpv_systemuserid_value eq "+userId+")", false);
	req.setRequestHeader("OData-MaxVersion", "4.0");
	req.setRequestHeader("OData-Version", "4.0");
	req.setRequestHeader("Content-Type", "application/json; charset=utf-8");
	req.setRequestHeader("Accept", "application/json");
	req.setRequestHeader("Prefer", "odata.include-annotations=*");
	req.onreadystatechange = function () {
		if (this.readyState === 4) {
			req.onreadystatechange = null;
			if (this.status === 200) {
				var results = JSON.parse(this.response);
				console.log(results);
				for (var i = 0; i < results.value.length; i++) {
					var result = results.value[i];
					// Columns
					var rrpv_coiassessmentid = result["rrpv_coiassessmentid"]; // Guid
					var rrpv_coistatus = result["rrpv_coistatus"]; // Choice
					var rrpv_coistatus_formatted = result["rrpv_coistatus@OData.Community.Display.V1.FormattedValue"];
					
					if (rrpv_coistatus === 100000001 || rrpv_coistatus === 100000002)
						coiCleared = true;
				}
			} else {
				console.log(this.responseText);
			}
		}
	};
	req.send();	
	
	return coiCleared;
}
/////////////////////////////////////////////////////////////////////////////////////////////////// 

function isThisSpecificReviewerUser(reviewerType, currentUserId, submissionId)
{
	"use strict";
	var isReviewerUser = false;
	
	var req = new XMLHttpRequest();
	req.open("GET", Xrm.Utility.getGlobalContext().getClientUrl() + "/api/data/v9.2/rrpv_reviewroles?$select=rrpv_reviewroleid&$filter=rrpv_name eq '"+reviewerType+"'", false);
	req.setRequestHeader("OData-MaxVersion", "4.0");
	req.setRequestHeader("OData-Version", "4.0");
	req.setRequestHeader("Content-Type", "application/json; charset=utf-8");
	req.setRequestHeader("Accept", "application/json");
	req.setRequestHeader("Prefer", "odata.include-annotations=*");
	req.onreadystatechange = function () {
		if (this.readyState === 4) {
			req.onreadystatechange = null;
			if (this.status === 200) {
				var results = JSON.parse(this.response);
				console.log(results);
				for (var i = 0; i < results.value.length; i++) {
					var result = results.value[i];
					// Columns
					var rrpv_reviewroleid = result["rrpv_reviewroleid"]; // Guid					
					
					var req2 = new XMLHttpRequest();
					req2.open("GET", Xrm.Utility.getGlobalContext().getClientUrl() + "/api/data/v9.2/rrpv_submissionreviewers?$select=_rrpv_systemuserid_value&$filter=(_rrpv_submissionid_value eq "+submissionId+" and _rrpv_reviewroleid_value eq "+rrpv_reviewroleid+")&$count=true", false);
					req2.setRequestHeader("OData-MaxVersion", "4.0");
					req2.setRequestHeader("OData-Version", "4.0");
					req2.setRequestHeader("Content-Type", "application/json; charset=utf-8");
					req2.setRequestHeader("Accept", "application/json");
					req2.setRequestHeader("Prefer", "odata.include-annotations=*");
					req2.onreadystatechange = function () {
						if (this.readyState === 4) {
							req.onreadystatechange = null;
							if (this.status === 200) {
								var results = JSON.parse(this.response);
								console.log(results);
								var odata_count = results["@odata.count"];
								for (var i = 0; i < results.value.length; i++) {
									var result = results.value[i];
									// Columns
									var rrpv_submissionreviewerid = result["rrpv_submissionreviewerid"]; // Guid
									var rrpv_systemuserid = result["_rrpv_systemuserid_value"]; // Lookup
									var rrpv_systemuserid_formatted = result["_rrpv_systemuserid_value@OData.Community.Display.V1.FormattedValue"];
									var rrpv_systemuserid_lookuplogicalname = result["_rrpv_systemuserid_value@Microsoft.Dynamics.CRM.lookuplogicalname"];
									
									if (currentUserId.toLowerCase() === rrpv_systemuserid.toLowerCase())
										isReviewerUser = true;
								}
							} else {
								console.log(this.responseText);
							}
						}
					};
					req2.send();					
					
				}
			} else {
				console.log(this.responseText);
			}
		}
	};
	req.send();	
	
	return isReviewerUser;
}

///////////////////////////////////////////////////////////////////////////////////////////////////
function onChangeRPP(executionContext){
	"use strict";
	var formContext = executionContext.getFormContext();
	resetForm(formContext);
}

///////////////////////////////////////////////////////////////////////////////////////////////////
function showHideRejectReasonsReview(executionContext){	
	"use strict";
	var formContext = executionContext.getFormContext();
	var toggleReject = false;
	
	var contractAccept = formContext.getAttribute('rrpv_isproposalcontractuallyacceptable');
	
	if (contractAccept.getValue() !== null){
		if (contractAccept.getValue() === 100000001){
			toggleReject = true;
		}		
	}
	
	if (toggleReject === false){
		formContext.getAttribute('rrpv_rejectionreason').setRequiredLevel("none");	
		formContext.getAttribute('rrpv_rejectionreason').setValue("");
		formContext.getControl('rrpv_rejectionreason').setDisabled(true);	
		formContext.getControl('rrpv_rejectionnoticesent').setDisabled(true);
	}else{
		formContext.getAttribute('rrpv_rejectionreason').setRequiredLevel("required");	
		formContext.getControl('rrpv_rejectionreason').setDisabled(false);	
		formContext.getControl('rrpv_rejectionnoticesent').setDisabled(false);		
	}
	
	if (isSysAdmin === true || isPowerUser === true)
	{
		formContext.getControl('rrpv_rejectionreason').setDisabled(false);	
		formContext.getControl('rrpv_rejectionnoticesent').setDisabled(false);
	}
}

///////////////////////////////////////////////////////////////////////////////////////////////////
function showHideRejectReasonsCompliance(executionContext){
	"use strict";
	var formContext = executionContext.getFormContext();
	var field = formContext.getAttribute('rrpv_isproposalcompliant');
	if(field.getValue() !== null){
		if (field.getValue() === 100000000){
			formContext.getAttribute('rrpv_rejectionreason').setRequiredLevel("none");
			formContext.getAttribute('rrpv_rejectionreason').setValue("");
			formContext.getControl('rrpv_rejectionreason').setDisabled(true);
			formContext.getControl('rrpv_rejectionnoticesent').setDisabled(true);
		}else{
			formContext.getAttribute('rrpv_rejectionreason').setRequiredLevel("required");
			formContext.getControl('rrpv_rejectionreason').setDisabled(false);
			formContext.getControl('rrpv_rejectionnoticesent').setDisabled(false);
		}
	}
	else
	{
		formContext.getAttribute('rrpv_rejectionreason').setRequiredLevel("none");		
		formContext.getAttribute('rrpv_rejectionreason').setValue("");
		formContext.getControl('rrpv_rejectionreason').setDisabled(true);
		formContext.getControl('rrpv_rejectionnoticesent').setDisabled(true);
	}
}

///////////////////////////////////////////////////////////////////////////////////////////////////
function showHideInNegotiations(executionContext){
	"use strict";
	var formContext = executionContext.getFormContext();
	var field = formContext.getAttribute('rrpv_werenegotiationssuccessful');
	if(field.getValue() !== null){
		if (field.getValue() === 100000000){
			formContext.getAttribute('rrpv_rejectionreason').setRequiredLevel("none");
			formContext.getControl('rrpv_rejectionreason').setDisabled(true);
		}else{
			formContext.getAttribute('rrpv_rejectionreason').setRequiredLevel("required");
			formContext.getControl('rrpv_rejectionreason').setDisabled(false);
		}
	}
	
	var areNegotiationsNecessary = formContext.getAttribute('rrpv_arenegotiationsnecessary');
	var wereNegotiationsSuccessful = formContext.getAttribute('rrpv_werenegotiationssuccessful');
	
	if(areNegotiationsNecessary.getValue() !== null){
		if (areNegotiationsNecessary.getValue() === 100000000){//yes
			formContext.getControl('rrpv_werenegotiationssuccessful').setDisabled(false);
		}else{
			formContext.getControl('rrpv_werenegotiationssuccessful').setDisabled(true);
			formContext.getAttribute('rrpv_werenegotiationssuccessful').setValue(null);
		}
	}
	else
	{
		formContext.getControl('rrpv_werenegotiationssuccessful').setDisabled(true);
		formContext.getAttribute('rrpv_werenegotiationssuccessful').setValue(null);
	}
		
	
	if (areNegotiationsNecessary.getValue() !== null && wereNegotiationsSuccessful.getValue() !== null)
	{
		if (areNegotiationsNecessary.getValue() === 100000000 && wereNegotiationsSuccessful.getValue() === 100000000)
		{
			formContext.getControl('rrpv_rejectionnoticesent').setDisabled(true);
			formContext.getAttribute('rrpv_rejectionreason').setValue('');
			formContext.getControl('rrpv_awardnoticesent').setDisabled(false);
		}
		else if (areNegotiationsNecessary.getValue() === 100000000 && wereNegotiationsSuccessful.getValue() === 100000001)
		{
			formContext.getControl('rrpv_rejectionnoticesent').setDisabled(false);
			formContext.getControl('rrpv_awardnoticesent').setDisabled(true);
		}
		else if (areNegotiationsNecessary.getValue() === 100000001 && wereNegotiationsSuccessful.getValue() === 100000000)
		{
			formContext.getControl('rrpv_rejectionnoticesent').setDisabled(true);
			formContext.getAttribute('rrpv_rejectionreason').setValue('');	
			formContext.getControl('rrpv_awardnoticesent').setDisabled(false);
		}
	}
	else if (areNegotiationsNecessary.getValue() !== null && wereNegotiationsSuccessful.getValue() === null)
	{
		if (areNegotiationsNecessary.getValue() === 100000001)
		{
			formContext.getControl('rrpv_awardnoticesent').setDisabled(false);
			formContext.getControl('rrpv_rejectionnoticesent').setDisabled(true);
			formContext.getAttribute('rrpv_rejectionreason').setValue('');	
			formContext.getControl('rrpv_rejectionreason').setDisabled(true);
		}	
	}
	else
	{
		formContext.getControl('rrpv_rejectionnoticesent').setDisabled(true);
		formContext.getAttribute('rrpv_rejectionreason').setValue('');
		formContext.getControl('rrpv_awardnoticesent').setDisabled(true);
	}	
	
	if (isSysAdmin === true || isPowerUser === true)
	{
		formContext.getControl('rrpv_rejectionreason').setDisabled(false);
		formContext.getControl('rrpv_werenegotiationssuccessful').setDisabled(false);
		formContext.getControl('rrpv_awardnoticesent').setDisabled(false);
		formContext.getControl('rrpv_rejectionreason').setDisabled(false);
	}
}

///////////////////////////////////////////////////////////////////////////////////////////////////
function handleCurrentStage(formContext, activeStage, currentRppId, currentUserId){
	
	"use strict";
	var name = activeStage._stageStep.description;
	var id = formContext.data.entity.getId();
	
	id = id.replace("{","").replace("}","").toLowerCase();
	
	//isPowerUser = false;
	//isSysAdmin = false;
	
	///////////////////////////////////////////////////////////////////////
	//GLM - story 8882 - 11/14/2024	
	var isInBasket = false;
	
	if (formContext.getAttribute('rrpv_inbasket') !== null)
	{
		if (formContext.getAttribute('rrpv_inbasket').getValue() !== null)
		{
			if (formContext.getAttribute('rrpv_inbasket').getValue() === true)
				isInBasket = true;
		}
	}
	///////////////////////////////////////////////////////////////////////
	
	//GLM - story 8882 - 11/14/2024
	if (isInBasket === true)
	{
		formContext.getControl('rrpv_isproposalcompliant').setDisabled(true);
		formContext.getControl('rrpv_isproposalcontractuallyacceptable').setDisabled(true);
		formContext.getControl('rrpv_isproposaltechnicallyacceptable').setDisabled(true);
		//formContext.getControl('rrpv_isfundingavailable').setDisabled(true);
		formContext.getControl('rrpv_arenegotiationsnecessary').setDisabled(true);
		formContext.getControl('rrpv_werenegotiationssuccessful').setDisabled(true);	
		formContext.getControl('rrpv_isproposalcomplete').setDisabled(true);	
		
		formContext.getControl('rrpv_rejectionreason').setDisabled(true);
		formContext.getControl('rrpv_isproposalwithdrawn').setDisabled(true);
		formContext.getControl('rrpv_withdrawnreason').setDisabled(true);
		formContext.getControl('rrpv_awardnoticesent').setDisabled(true);
		formContext.getControl('rrpv_rejectionnoticesent').setDisabled(true);	
		
		return;
	}
	
	switch(name){
		case "Completeness Check":
			if ( isPowerUser === true || isSysAdmin === true || isCMFUser === true || isProgramUser === true)
			{
				formContext.getControl('rrpv_isproposalcomplete').setDisabled(false);
				formContext.getControl("rrpv_isproposalwithdrawn").setDisabled(false);
				formContext.getControl('rrpv_withdrawnreason').setDisabled(false);			
			}
			else
			{
				formContext.getControl('rrpv_isproposalcomplete').setDisabled(true);
				formContext.getControl("rrpv_isproposalwithdrawn").setDisabled(true);
				formContext.getControl('rrpv_withdrawnreason').setDisabled(true);						
			}
			break;
			
		case "Compliance Review":	
			//GLM - story 9456 - 11/14/2024
			//if (isSysAdmin === true || isPowerUser === true)
			if (isSysAdmin === true || isPowerUser === true || isCMFUser === true || isOTAOUser === true)
			{
				formContext.getControl('rrpv_isproposalcompliant').setDisabled(false);
			}
			else
			{
				var determinationRoles = getDeterminationRoles("Compliance Review");
				if (determinationRoles.length > 0){
					for(var i = 0; i < determinationRoles.length; i++){
						var roleId = getReviewerRoleId(formContext, determinationRoles[i]);
						if (roleId !== null){
							var roleUsers = getEligibleUsers(formContext, id, roleId);
							if (roleUsers !== null){
								
								for (var j = 0; j < roleUsers.length; j++){
									if (roleUsers[j].toLowerCase() === currentUserId){
										formContext.getControl('rrpv_isproposalcompliant').setDisabled(false);
										return;
									}
								}					
							}
						}						
					}
				}			
				
			}
			break;
			
		case "Submission Review": 
			if (isSysAdmin === true || isPowerUser === true)
			{
				formContext.getControl('rrpv_isproposaltechnicallyacceptable').setDisabled(false);				
			}
			else
			{
				var determinationRoles = getDeterminationRoles("Submission Review", "technical");
				
				if (determinationRoles.length > 0){
					for(var i = 0; i < determinationRoles.length; i++){
						var roleId = getReviewerRoleId(formContext, determinationRoles[i]);
						if (roleId !== null){
							var roleUsers = getEligibleUsers(formContext, id, roleId);
							if (roleUsers !== null){
								
								for (var j = 0; j < roleUsers.length; j++){
									if (roleUsers[j].toLowerCase() === currentUserId){
										formContext.getControl('rrpv_isproposaltechnicallyacceptable').setDisabled(false);
										//return;
									}
								}					
							}
						}						
					}
				}	
				
			}
			
			if (isSysAdmin === true || isPowerUser === true)
			{
				formContext.getControl('rrpv_isproposalcontractuallyacceptable').setDisabled(false);
			}
			else
			{
				var determinationRoles = getDeterminationRoles("Submission Review", "contractual");
				
				if (determinationRoles.length > 0){
					for(var i = 0; i < determinationRoles.length; i++){
						var roleId = getReviewerRoleId(formContext, determinationRoles[i]);
						if (roleId !== null){
							var roleUsers = getEligibleUsers(formContext, id, roleId);
							if (roleUsers !== null){
								
								for (var j = 0; j < roleUsers.length; j++){
									if (roleUsers[j].toLowerCase() === currentUserId){
										formContext.getControl('rrpv_isproposalcontractuallyacceptable').setDisabled(false);
										//return;
									}
								}					
							}
						}						
					}
				}	
			
			}
			break;
			
		case "Funding Evaluation":
			//AO, OTAO, Power User and Sys Admin
			if (isSysAdmin === true || isPowerUser === true)			
			{
				//formContext.getControl('rrpv_isfundingavailable').setDisabled(false);
			}
			else
			{
				var determinationRoles = getDeterminationRoles("Funding Evaluation");
				
				if (determinationRoles.length > 0){
					for(var i = 0; i < determinationRoles.length; i++){
						var roleId = getReviewerRoleId(formContext, determinationRoles[i]);
						if (roleId !== null){
							var roleUsers = getEligibleUsers(formContext, id, roleId);
							if (roleUsers !== null){
								
								for (var j = 0; j < roleUsers.length; j++){
									if (roleUsers[j].toLowerCase() === currentUserId){
										//formContext.getControl('rrpv_isfundingavailable').setDisabled(false);
										return;
									}
								}					
							}
						}						
					}
				}	
				
			}
			break;
			
		case "Negotiation":
			//AO, OTAO, Power User and Sys Admin
			if (isSysAdmin === true || isPowerUser === true)
			{
				formContext.getControl('rrpv_arenegotiationsnecessary').setDisabled(false);
				formContext.getControl('rrpv_werenegotiationssuccessful').setDisabled(false);				
			}
			else
			{
				var determinationRoles = getDeterminationRoles("Negotiation");
				
				if (determinationRoles.length > 0){
					for(var i = 0; i < determinationRoles.length; i++){
						var roleId = getReviewerRoleId(formContext, determinationRoles[i]);
						if (roleId !== null){
							var roleUsers = getEligibleUsers(formContext, id, roleId);
							if (roleUsers !== null){
								
								for (var j = 0; j < roleUsers.length; j++){
									if (roleUsers[j].toLowerCase() === currentUserId){
										formContext.getControl('rrpv_arenegotiationsnecessary').setDisabled(false);
																				
										var areNegotiationsNecessary = formContext.getAttribute('rrpv_arenegotiationsnecessary');
										var wereNegotiationsSuccessful = formContext.getAttribute('rrpv_werenegotiationssuccessful');
										
										if(areNegotiationsNecessary.getValue() !== null){
											if (areNegotiationsNecessary.getValue() === 100000000){//yes
												formContext.getControl('rrpv_werenegotiationssuccessful').setDisabled(false);
											}else{
												if (isSysAdmin === false && isPowerUser === false)
													formContext.getControl('rrpv_werenegotiationssuccessful').setDisabled(true);
												
												formContext.getAttribute('rrpv_werenegotiationssuccessful').setValue(null);
											}
										}
										else
										{
											if (isSysAdmin === false && isPowerUser === false)
												formContext.getControl('rrpv_werenegotiationssuccessful').setDisabled(true);
											
											formContext.getAttribute('rrpv_werenegotiationssuccessful').setValue(null);
										}
										return;
									}
								}					
							}
						}						
					}
				}	
				
			}			
			break;
			
		case "Closed":
			break;		
	}
}

///////////////////////////////////////////////////////////////////////////////////////////////////
function getReviewerRoleId(formContext, name){
	"use strict";
	var roleId = null;
	var req = new XMLHttpRequest();
	req.open("GET", Xrm.Utility.getGlobalContext().getClientUrl() + "/api/data/v9.2/rrpv_reviewroles?$select=rrpv_reviewroleid,rrpv_name&$filter=rrpv_name eq '"+name+"'", false);
	req.setRequestHeader("OData-MaxVersion", "4.0");
	req.setRequestHeader("OData-Version", "4.0");
	req.setRequestHeader("Content-Type", "application/json; charset=utf-8");
	req.setRequestHeader("Accept", "application/json");
	req.setRequestHeader("Prefer", "odata.include-annotations=*");
	req.onreadystatechange = function () {
		if (this.readyState === 4) {
			req.onreadystatechange = null;
			if (this.status === 200) {
				var results = JSON.parse(this.response);
				//console.log(results);
				for (var i = 0; i < results.value.length; i++) {
					var result = results.value[i];
					// Columns
					var rrpv_reviewroleid = result["rrpv_reviewroleid"]; // Guid
					var rrpv_name = result["rrpv_name"]; // Text
					roleId = rrpv_reviewroleid;
				}
			} else {
				//console.log(this.responseText);
			}
		}
	};
	req.send();
	return roleId;
}

///////////////////////////////////////////////////////////////////////////////////////////////////
function getEligibleUsers(formContext, submissionId, roleId){
	"use strict";
	var eligibleUsers = [];	
	
	var req = new XMLHttpRequest();
	req.open("GET", Xrm.Utility.getGlobalContext().getClientUrl() + "/api/data/v9.2/rrpv_submissionreviewers?$select=_rrpv_systemuserid_value&$filter=(_rrpv_submissionid_value eq "+submissionId+" and _rrpv_reviewroleid_value eq "+roleId+")&$count=true", false);
	req.setRequestHeader("OData-MaxVersion", "4.0");
	req.setRequestHeader("OData-Version", "4.0");
	req.setRequestHeader("Content-Type", "application/json; charset=utf-8");
	req.setRequestHeader("Accept", "application/json");
	req.setRequestHeader("Prefer", "odata.include-annotations=*");
	req.onreadystatechange = function () {
		if (this.readyState === 4) {
			req.onreadystatechange = null;
			if (this.status === 200) {
				var results = JSON.parse(this.response);
				//console.log(results);
				var odata_count = results["@odata.count"];
				for (var i = 0; i < results.value.length; i++) {
					var result = results.value[i];
					// Columns
					var rrpv_submissionreviewerid = result["rrpv_submissionreviewerid"]; // Guid
					var rrpv_systemuserid = result["_rrpv_systemuserid_value"]; // Lookup
					var rrpv_systemuserid_formatted = result["_rrpv_systemuserid_value@OData.Community.Display.V1.FormattedValue"];
					var rrpv_systemuserid_lookuplogicalname = result["_rrpv_systemuserid_value@Microsoft.Dynamics.CRM.lookuplogicalname"];
					eligibleUsers.push(rrpv_systemuserid);
				}
			} else {
				//console.log(this.responseText);
			}
		}
	};
	req.send();
	
	return eligibleUsers;
}

///////////////////////////////////////////////////////////////////////////////////////////////////
function initializeForm(formContext){
	"use strict";
	var activeStage = formContext.data.process.getActiveStage();
	var name = activeStage._stageStep.description;
	debugger;
	//isPowerUser = false;
	//isSysAdmin = false;
	
	///////////////////////////////////////////////////////////////////////
	//GLM - story 8882 - 11/14/2024	
	var isInBasket = false;
	
	if (formContext.getAttribute('rrpv_inbasket') !== null)
	{
		if (formContext.getAttribute('rrpv_inbasket').getValue() !== null)
		{
			if (formContext.getAttribute('rrpv_inbasket').getValue() === true)
				isInBasket = true;
		}
	}
	///////////////////////////////////////////////////////////////////////
	
	//GLM - story 8882 - 11/14/2024
	//if (isSysAdmin === false && isPowerUser === false)
	if (isSysAdmin === false && isPowerUser === false)
	{
		formContext.getControl('rrpv_isproposalcompliant').setDisabled(true);
		formContext.getControl('rrpv_isproposalcontractuallyacceptable').setDisabled(true);
		formContext.getControl('rrpv_isproposaltechnicallyacceptable').setDisabled(true);
		//formContext.getControl('rrpv_isfundingavailable').setDisabled(true);
		formContext.getControl('rrpv_arenegotiationsnecessary').setDisabled(true);
		formContext.getControl('rrpv_werenegotiationssuccessful').setDisabled(true);	
		formContext.getControl('rrpv_isproposalcomplete').setDisabled(true);	
		
		formContext.getControl('rrpv_rejectionreason').setDisabled(true);
		formContext.getControl('rrpv_isproposalwithdrawn').setDisabled(true);
		formContext.getControl('rrpv_withdrawnreason').setDisabled(true);
		formContext.getControl('rrpv_awardnoticesent').setDisabled(true);
		formContext.getControl('rrpv_rejectionnoticesent').setDisabled(true);	
	}
	
	///////////////////////////////////////////////////////////////////////
	//GLM - story 8882 - 11/14/2024
	if(isInBasket === true)
	{
		formContext.getControl('rrpv_isproposalcompliant').setDisabled(true);
		formContext.getControl('rrpv_isproposalcontractuallyacceptable').setDisabled(true);
		formContext.getControl('rrpv_isproposaltechnicallyacceptable').setDisabled(true);
		//formContext.getControl('rrpv_isfundingavailable').setDisabled(true);
		formContext.getControl('rrpv_arenegotiationsnecessary').setDisabled(true);
		formContext.getControl('rrpv_werenegotiationssuccessful').setDisabled(true);	
		formContext.getControl('rrpv_isproposalcomplete').setDisabled(true);	
		
		formContext.getControl('rrpv_rejectionreason').setDisabled(true);
		formContext.getControl('rrpv_isproposalwithdrawn').setDisabled(true);
		formContext.getControl('rrpv_withdrawnreason').setDisabled(true);
		formContext.getControl('rrpv_awardnoticesent').setDisabled(true);
		formContext.getControl('rrpv_rejectionnoticesent').setDisabled(true);	
		return;
	}
	///////////////////////////////////////////////////////////////////////
	
	if (name === 'Completeness Check')
	{
		if ( isPowerUser === true || isSysAdmin === true || isCMFUser === true)
		{
			formContext.getControl('rrpv_isproposalcomplete').setDisabled(false);
			formContext.getControl("rrpv_isproposalwithdrawn").setDisabled(false);
			formContext.getControl('rrpv_withdrawnreason').setDisabled(false);			
		}
		else
		{
			formContext.getControl('rrpv_isproposalcomplete').setDisabled(true);
			formContext.getControl("rrpv_isproposalwithdrawn").setDisabled(true);
			formContext.getControl('rrpv_withdrawnreason').setDisabled(true);						
		}
	}
	else if (name === "Compliance Review")
	{		
		if (formContext.getAttribute('rrpv_isproposalcompliant') !== null)
		{
			//non-compliant
			if (formContext.getAttribute('rrpv_isproposalcompliant').getValue() === 	100000001)
			{
				formContext.getAttribute('rrpv_rejectionreason').setRequiredLevel("required");
				formContext.getControl('rrpv_rejectionreason').setDisabled(false);
				formContext.getControl('rrpv_rejectionnoticesent').setDisabled(false);
			}
			else
			{
				formContext.getAttribute('rrpv_rejectionreason').setRequiredLevel("none");
				if (isSysAdmin === false && isPowerUser === false)
				{
					formContext.getControl('rrpv_rejectionreason').setDisabled(true);
					formContext.getControl('rrpv_rejectionnoticesent').setDisabled(true);
				}
			}
		}
	}
	else if (name === "Submission Review")
	{
		if (formContext.getAttribute('rrpv_isproposalcontractuallyacceptable') !== null)
		{
			//non-compliant
			if (formContext.getAttribute('rrpv_isproposalcontractuallyacceptable').getValue() === 100000001)
			{
				formContext.getAttribute('rrpv_rejectionreason').setRequiredLevel("required");
				formContext.getControl('rrpv_rejectionreason').setDisabled(false);
				formContext.getControl('rrpv_rejectionnoticesent').setDisabled(false);
			}
			else
			{
				formContext.getAttribute('rrpv_rejectionreason').setRequiredLevel("none");
				if (isSysAdmin === false && isPowerUser === false)
				{
					formContext.getControl('rrpv_rejectionreason').setDisabled(true);
					formContext.getControl('rrpv_rejectionnoticesent').setDisabled(true);
				}
			}
		}		
	}
/*	
	else if (name === 'Funding Evaluation')
	{
		if ( isPowerUser === true || isSysAdmin === true || isCMFUser === true)
		{
			formContext.getControl("rrpv_isproposalwithdrawn").setDisabled(false);
			formContext.getControl('rrpv_withdrawnreason').setDisabled(false);			
		}
		else
		{
			if (isSysAdmin === false && isPowerUser === false)
			{
				formContext.getControl("rrpv_isproposalwithdrawn").setDisabled(true);
				formContext.getControl('rrpv_withdrawnreason').setDisabled(true);
			}			
		}
	}
	*/
	else if (name === "Negotiation"){
		var areNegotiationsNecessary = formContext.getAttribute('rrpv_arenegotiationsnecessary');
		var wereNegotiationsSuccessful = formContext.getAttribute('rrpv_werenegotiationssuccessful');
		
		if(areNegotiationsNecessary.getValue() !== null){
			if (areNegotiationsNecessary.getValue() === 100000000){//yes
				formContext.getControl('rrpv_werenegotiationssuccessful').setDisabled(false);
			}else{
				if (isSysAdmin === false && isPowerUser === false)
					formContext.getControl('rrpv_werenegotiationssuccessful').setDisabled(true);
				
				formContext.getAttribute('rrpv_werenegotiationssuccessful').setValue(null);
			}
		}
		else
		{
			if (isSysAdmin === false && isPowerUser === false)
				formContext.getControl('rrpv_werenegotiationssuccessful').setDisabled(true);
			
			formContext.getAttribute('rrpv_werenegotiationssuccessful').setValue(null);
		}
		
		if (areNegotiationsNecessary.getValue() !== null && wereNegotiationsSuccessful.getValue() !== null)
		{
			if (areNegotiationsNecessary.getValue() === 100000000 && wereNegotiationsSuccessful.getValue() === 100000000)
			{
				formContext.getControl('rrpv_awardnoticesent').setDisabled(false);
				if (isSysAdmin === false && isPowerUser === false)
				{
					formContext.getControl('rrpv_rejectionnoticesent').setDisabled(true);
					formContext.getControl('rrpv_rejectionreason').setDisabled(true);
				}
				formContext.getAttribute('rrpv_rejectionreason').setValue('');
			}
			else if (areNegotiationsNecessary.getValue() === 100000000 && wereNegotiationsSuccessful.getValue() === 100000001)
			{
				if (isSysAdmin === false && isPowerUser === false)
					formContext.getControl('rrpv_awardnoticesent').setDisabled(true);
				
				formContext.getControl('rrpv_rejectionnoticesent').setDisabled(false);
				formContext.getControl('rrpv_rejectionreason').setDisabled(false);
			}
			else if (areNegotiationsNecessary.getValue() === 100000001 && wereNegotiationsSuccessful.getValue() === 100000000)
			{
				formContext.getControl('rrpv_awardnoticesent').setDisabled(false);
				if (isSysAdmin === false && isPowerUser === false)
				{
					formContext.getControl('rrpv_rejectionnoticesent').setDisabled(true);
					formContext.getControl('rrpv_rejectionreason').setDisabled(true);
				}
				formContext.getAttribute('rrpv_rejectionreason').setValue('');					
			}
		}
		else if (areNegotiationsNecessary.getValue() !== null && wereNegotiationsSuccessful.getValue() === null)
		{
			if (areNegotiationsNecessary.getValue() === 100000001)
			{
				formContext.getControl('rrpv_awardnoticesent').setDisabled(false);
				
				if (isSysAdmin === false && isPowerUser === false)
				{
					formContext.getControl('rrpv_rejectionnoticesent').setDisabled(true);
					formContext.getControl('rrpv_rejectionreason').setDisabled(true);
				}
				formContext.getAttribute('rrpv_rejectionreason').setValue('');					
			}
		}
		else			
		{
			if (isSysAdmin === false && isPowerUser === false)
			{
				formContext.getControl('rrpv_awardnoticesent').setDisabled(true);
				formContext.getControl('rrpv_rejectionnoticesent').setDisabled(true);			
				formContext.getControl('rrpv_rejectionreason').setDisabled(true);
			}
			formContext.getAttribute('rrpv_rejectionreason').setValue('');
		}
		
		if (isCMFUser || isPowerUser || isSysAdmin){
			formContext.getControl("rrpv_isproposalwithdrawn").setDisabled(false);
			formContext.getControl('rrpv_withdrawnreason').setDisabled(false);
		}else{
			if (isSysAdmin === false && isPowerUser === false)
			{
				formContext.getControl("rrpv_isproposalwithdrawn").setDisabled(true);
				formContext.getControl('rrpv_withdrawnreason').setDisabled(true);	
			}			
		}
	}
	else
	{
		if (isSysAdmin === false && isPowerUser === false)
		{
			formContext.getControl("rrpv_isproposalwithdrawn").setDisabled(true);
			formContext.getControl('rrpv_isproposalcomplete').setDisabled(true);
		}		
	}	
	
	//enable / disable were negotiations necessary if not in negotiation stage as well
	var areNegotiationsNecessary = formContext.getAttribute('rrpv_arenegotiationsnecessary');
	var wereNegotiationsSuccessful = formContext.getAttribute('rrpv_werenegotiationssuccessful');
	
	if(areNegotiationsNecessary.getValue() !== null){
		if (areNegotiationsNecessary.getValue() === 100000000){//yes
			formContext.getControl('rrpv_werenegotiationssuccessful').setDisabled(false);
		}else{
			if (isSysAdmin === false && isPowerUser === false)
				formContext.getControl('rrpv_werenegotiationssuccessful').setDisabled(true);
			
			formContext.getAttribute('rrpv_werenegotiationssuccessful').setValue(null);
		}
	}
	else
	{
		if (isSysAdmin === false && isPowerUser === false)
			formContext.getControl('rrpv_werenegotiationssuccessful').setDisabled(true);
		
		formContext.getAttribute('rrpv_werenegotiationssuccessful').setValue(null);
	}
	
	if (name === "Closed")
	{
		if (isSysAdmin === false && isPowerUser === false)
		{
			formContext.getControl('rrpv_isproposalcompliant').setDisabled(true);
			formContext.getControl('rrpv_isproposalcontractuallyacceptable').setDisabled(true);
			formContext.getControl('rrpv_isproposaltechnicallyacceptable').setDisabled(true);
			//formContext.getControl('rrpv_isfundingavailable').setDisabled(true);
			formContext.getControl('rrpv_arenegotiationsnecessary').setDisabled(true);
			formContext.getControl('rrpv_werenegotiationssuccessful').setDisabled(true);	
			formContext.getControl('rrpv_isproposalcomplete').setDisabled(true);
formContext.getControl('rrpv_inbasket').setDisabled(true);
			formContext.getControl('rrpv_rejectionreason').setDisabled(true);
			formContext.getControl('rrpv_isproposalwithdrawn').setDisabled(true);
			formContext.getControl('rrpv_withdrawnreason').setDisabled(true);
			formContext.getControl('rrpv_awardnoticesent').setDisabled(true);
			formContext.getControl('rrpv_rejectionnoticesent').setDisabled(true);
		}
	}	
}

///////////////////////////////////////////////////////////////////////////////////////////////////
function lockAllBPFFields(formContext){
	"use strict";
	var activeStage = formContext.data.process.getActiveStage();
	var name = activeStage._stageStep.description;
	var isRejected = false;
	
	if(formContext.getAttribute('rrpv_isproposalrejected') !== null)
	{
		isRejected = formContext.getAttribute('rrpv_isproposalrejected').getValue();
	}
	
	formContext.ui.controls.forEach(function (control, index) {
        var controlName = control.getName();
        if (controlName.indexOf("header_process_") !== -1) {			
			if (controlName.includes("awardnoticesent") && name !== "Negotiation"){
				control.setDisabled(true);					
			}
			else if (controlName.includes("awardnoticesent") && name === "Negotiation"){
				control.setDisabled(false);					
			}			
			else if(controlName.includes("rejectionnoticesent"))
			{
				if (isRejected)
				{
					control.setDisabled(false);					
				}
				else
				{
					control.setDisabled(true);					
				}
			}			
			else
			{
				control.setDisabled(true);
			}
        }
    });
}

///////////////////////////////////////////////////////////////////////////////////////////////////
function preStageChange(executionContext) {
	"use strict";	
	var direction = executionContext.getEventArgs().getDirection();
	if (direction === "Previous") {
		if (!isSysAdmin && !isPowerUser){
			Xrm.Navigation.openAlertDialog("Previous Stage is not allowed");
			executionContext.getEventArgs().preventDefault();
		}
	}else if (direction === "Next") {
		if (!isSysAdmin && !isPowerUser){
			Xrm.Navigation.openAlertDialog("Next Stage is not allowed");
			executionContext.getEventArgs().preventDefault();
		}
	}
}

///////////////////////////////////////////////////////////////////////////////////////////////////
function getDeterminationRoles(stage, question){
	"use strict";
	var determinationRoles = [];
	var req = new XMLHttpRequest();
	if (question === null || question === undefined) 
		req.open("GET", Xrm.Utility.getGlobalContext().getClientUrl() + "/api/data/v9.2/rrpv_reviewdeterminationtoreviewroles?$select=_rrpv_reviewroleid_value&$filter=contains(rrpv_name,'"+stage+"')", false);
	else
		req.open("GET", Xrm.Utility.getGlobalContext().getClientUrl() + "/api/data/v9.2/rrpv_reviewdeterminationtoreviewroles?$filter=(contains(rrpv_name,'"+stage+"') and contains(rrpv_ReviewDeterminationId/rrpv_question,'"+question+"'))", false);

	req.setRequestHeader("OData-MaxVersion", "4.0");
	req.setRequestHeader("OData-Version", "4.0");
	req.setRequestHeader("Content-Type", "application/json; charset=utf-8");
	req.setRequestHeader("Accept", "application/json");
	req.setRequestHeader("Prefer", "odata.include-annotations=*");
	req.onreadystatechange = function () {
		if (this.readyState === 4) {
			req.onreadystatechange = null;
			if (this.status === 200) {
				var results = JSON.parse(this.response);
				
				for (var i = 0; i < results.value.length; i++) {
					var result = results.value[i];
					// Columns
					var rrpv_reviewdeterminationtoreviewroleid = result["rrpv_reviewdeterminationtoreviewroleid"]; // Guid
					var rrpv_reviewroleid = result["_rrpv_reviewroleid_value"]; // Lookup
					var rrpv_reviewroleid_formatted = result["_rrpv_reviewroleid_value@OData.Community.Display.V1.FormattedValue"];
					var rrpv_reviewroleid_lookuplogicalname = result["_rrpv_reviewroleid_value@Microsoft.Dynamics.CRM.lookuplogicalname"];
					determinationRoles.push(rrpv_reviewroleid_formatted);
				}
			} else {
				//console.log(this.responseText);
			}
		}
	};
	req.send();
	return determinationRoles;
}