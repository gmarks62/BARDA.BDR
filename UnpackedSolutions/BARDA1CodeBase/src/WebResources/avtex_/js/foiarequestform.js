function setGatekeeper(executionContext){
formContext = executionContext.getFormContext(); 
if (formContext.ui.getFormType() == 1 && formContext.getAttribute("avtex_gatekeepr") != null){//Create form
    var gatekeeper = formContext.getAttribute("avtex_gatekeepr");
    var userSettings = Xrm.Utility.getGlobalContext().userSettings;
    var setLookup = new Array();
    setLookup[0] = new Object();
    setLookup[0].id = userSettings.userId;
    setLookup[0].name = userSettings.userName;
    setLookup[0].entityType = "systemuser";
    gatekeeper.setValue(setLookup);
}
}
function setPOCs(executionContext){
    formContext = executionContext.getFormContext();
    var taskTypeVal = formContext.getAttribute("avtex_requesttasktype").getValue();
    var DMCA = formContext.getAttribute("avtex_dcmapoc");
    var POC = formContext.getAttribute("avtex_leadershippoc");
    if (DMCA != null && POC != null){
    if (taskTypeVal != null){
        Xrm.WebApi.retrieveRecord("avtex_foiarequesttype", 
         formContext.getAttribute("avtex_requesttasktype").getValue()[0].id,
         "?$select=avtex_tasktype&$expand=avtex_DefaultDCMA($select=systemuserid,fullname),avtex_DefaultLeadershipPOC($select=systemuserid,fullname)").then(
                                function success(result){
                                if (result.avtex_DefaultDCMA != null){
                                    var setDCMALookup = new Array();
                                    setDCMALookup[0] = new Object();
                                    setDCMALookup[0].id = result.avtex_DefaultDCMA.systemuserid;
                                    setDCMALookup[0].name = result.avtex_DefaultDCMA.fullname;
                                    setDCMALookup[0].entityType = "systemuser";
                                    DMCA.setValue(setDCMALookup); 
                                }
                                else {
                                    DMCA.setValue(null);
                                }    
                                if (result.avtex_DefaultLeadershipPOC != null){
                                    var setLeadershipLookup = new Array();
                                    setLeadershipLookup[0] = new Object();
                                    setLeadershipLookup[0].id = result.avtex_DefaultLeadershipPOC.systemuserid;
                                    setLeadershipLookup[0].name = result.avtex_DefaultLeadershipPOC.fullname;
                                    setLeadershipLookup[0].entityType = "systemuser";
                                    POC.setValue(setLeadershipLookup); 
                                }
                                else {
                                    POC.setValue(null);
                                }   
                                },
                                function (error) {
                               alert(error.message);
                                // handle error conditions
                                }
        );
    }
}
//6074
reorderActionSteps(formContext);
//6074
}

//6074
function reorderActionSteps(formContext){
	debugger;
	if (formContext.getAttribute("avtex_requesttasktype") != null){
		if (formContext.getAttribute("avtex_requesttasktype").getValue() != null){
			var taskType = formContext.getAttribute("avtex_requesttasktype").getValue()[0].name;
			if (taskType == "Consultation Documents"){
				formContext.getControl("avtex_readyforcocorreview").setVisible(true);
				formContext.getControl("avtex_readyforcocorresearchandreview").setVisible(false);
				//formContext.getControl("avtex_readyforcocorreview1").setVisible(false);				
				//formContext.getControl("avtex_readyforcocorresearch").setVisible(false);
			}else{
				formContext.getControl("avtex_readyforcocorreview").setVisible(false);
				formContext.getControl("avtex_readyforcocorresearchandreview").setVisible(true);
				//formContext.getControl("avtex_readyforcocorreview1").setVisible(true);				
				//formContext.getControl("avtex_readyforcocorresearch").setVisible(true);
			}
		}
	}
	setReadyForLeadershipReviewToggle(formContext);
}
//6074

//4217
function bpfStageChange(executionContext){
	debugger;
	var formContext = executionContext.getFormContext();	
	setReadyForLeadershipReviewToggle(formContext);
	setCOCORReview(formContext);//6198
	enableDisableCOCORResearch(formContext);
	enableDisableSentToVendorToggle(formContext);
}

function enableDisableCOCORResearch(formContext){
	var id = formContext.data.entity.getId();
	//alert("enter");
	var coCount = getFOIA_CO_Count(id);
	var corCount = getFOIA_COR_Count(id);
	
	//
	//var cocorResearhToggle = formContext.getControl("avtex_readyforcocorresearch");
	var cocorResearhReviewToggle = formContext.getControl("avtex_readyforcocorresearchandreview");
	var cocorReviewToggle = formContext.getControl("avtex_readyforcocorreview");
	
	cocorReviewToggle.setDisabled(true);
	cocorResearhReviewToggle.setDisabled(true);
	
	//9840
	if (formContext.getAttribute("avtex_requesttasktype") != null){
		if (formContext.getAttribute("avtex_requesttasktype").getValue() != null){
			var taskType = formContext.getAttribute("avtex_requesttasktype").getValue()[0].name;
			
			if (taskType !== "Consultation Documents"){
	//9840
				if (coCount > 0 && corCount > 0){
					cocorResearhReviewToggle.setDisabled(false);
				}else{
					cocorResearhReviewToggle.setDisabled(true);
				}					
			}
			else{
				if (coCount > 0 && corCount > 0){
					cocorReviewToggle.setDisabled(false);
				}else{
					cocorReviewToggle.setDisabled(true);
				}				
			}			
		}
	}
	//alert("exit");
}

function enableDisableSentToVendorToggle(formContext){
	var id = formContext.data.entity.getId();
	//var vendorCount = getFOIA_Vendor_Count(id);
	//var sentToVendorToggle = formContext.getControl("avtex_senttovendor");
	//if (vendorCount > 0){
	//	sentToVendorToggle.setDisabled(false);
	//}else{
	//	sentToVendorToggle.setDisabled(true);
	//}
}

function setReadyForLeadershipReviewToggle(formContext){
	if (formContext.getAttribute("avtex_requesttasktype") != null){
		if (formContext.getAttribute("avtex_requesttasktype").getValue() != null){
			var taskType = formContext.getAttribute("avtex_requesttasktype").getValue()[0].name;
			if (taskType == "Consultation Documents"){				
				var activeStage = formContext.data.process.getActiveStage();
				
				var leadershipToggle = formContext.getControl("avtex_readyforleadershipreview");
				if (leadershipToggle != null){
					if (activeStage != null){
						if (activeStage._stageStep != null){
							var desc = activeStage._stageStep.description;
							if (desc.includes("CMA Review") ||
								desc.includes("CO/COR Review") ||
								desc.includes("Gatekeeper Review") ||
								desc.includes("Vendor Review")){
								leadershipToggle.setDisabled(false);
							}else{
								leadershipToggle.setDisabled(true);
							}
						}
					}
				}
			}else{
				var leadershipToggle = formContext.getControl("avtex_readyforleadershipreview");
				if (leadershipToggle != null){
					leadershipToggle.setDisabled(true);
				}
			}
		}
	}
}

function setCOCORReview(formContext){
	debugger;
	var id = formContext.data.entity.getId();
	
	var coCount = getFOIA_CO_Count(id);
	var corCount = getFOIA_COR_Count(id);
	
	//6198
	var formName = formContext.ui.formSelector.getCurrentItem().getLabel().toLowerCase();
	var ctrl = formContext.getControl("avtex_readyforcocorreview");
	var ctrl1 = formContext.getControl("avtex_readyforcocorreview1");
	if (formName.includes("admin")){
		if (coCount > 0 && corCount > 0){
			ctrl.setDisabled(false);
			//ctrl1.setDisabled(false);
		}else{
			ctrl.setDisabled(true);
			//ctrl1.setDisabled(true);
		}
	}else{
		var isConsultationDocuments = false;
		if (formContext.getAttribute("avtex_requesttasktype") != null){
			if (formContext.getAttribute("avtex_requesttasktype").getValue() != null){
				var taskType = formContext.getAttribute("avtex_requesttasktype").getValue()[0].name;
				if (taskType == "Consultation Documents"){
					isConsultationDocuments = true;
				}
			}
		}		
		
		var activeStage = formContext.data.process.getActiveStage();
		
		if (activeStage != null){
			if (activeStage._stageStep != null){
				var desc = activeStage._stageStep.description;
				if (desc.includes("Vendor Review") || desc.includes("CO/COR Review") || desc.includes("Leadership Review")){
					if (!isConsultationDocuments){
						ctrl.setDisabled(true);
						//ctrl1.setDisabled(true);						
					}else{
						ctrl.setDisabled(false);
						//ctrl1.setDisabled(false);
					}
				}else{
					if (!isConsultationDocuments){
						ctrl.setDisabled(true);
						//ctrl1.setDisabled(true);
					}
					else{
						if (coCount > 0 && corCount > 0){
							ctrl.setDisabled(false);
							//ctrl1.setDisabled(false);
						}else{
							ctrl.setDisabled(true);
							//ctrl1.setDisabled(true);							
						}
					}
				}
			}
		}		
	}
	//6198	
}

function enableDisableLeaderReviewFlag(executionContext){
	var formContext = executionContext.getFormContext();
	formContext.data.process.addOnStageChange(bpfStageChange);
	setReadyForLeadershipReviewToggle(formContext);
	reorderActionSteps(formContext);//6074
	setCOCORReview(formContext);//6198
	enableDisableCOCORResearch(formContext);
	enableDisableSentToVendorToggle(formContext);
}
//4217

function getFOIA_COR_Count(foiaRequestId){
	//debugger;
	var count = 0;
	var req = new XMLHttpRequest();
	req.open("GET", Xrm.Utility.getGlobalContext().getClientUrl() + "/api/data/v9.2/avtex_foiarequest_nn_systemuser_corset?$filter=avtex_foiarequestid eq "+foiaRequestId+"&$count=true", false);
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
				var odata_count = results["@odata.count"];
				for (var i = 0; i < results.value.length; i++) {
					var result = results.value[i];
					// Columns
					var avtex_foiarequest_nn_systemuser_corid = result["avtex_foiarequest_nn_systemuser_corid"]; // Guid
				}
				count = odata_count;
			} else {
				console.log(this.responseText);
			}
		}
	};
	req.send();
	return count;
}

function getFOIA_CO_Count(foiaRequestId){
	//debugger;
	var count = 0;
	var req = new XMLHttpRequest();
	req.open("GET", Xrm.Utility.getGlobalContext().getClientUrl() + "/api/data/v9.2/avtex_foiarequest_nn_systemuser_coset?$filter=avtex_foiarequestid eq "+foiaRequestId+"&$count=true", false);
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
				var odata_count = results["@odata.count"];
				for (var i = 0; i < results.value.length; i++) {
					var result = results.value[i];
					// Columns
					var avtex_foiarequest_nn_systemuser_coid = result["avtex_foiarequest_nn_systemuser_coid"]; // Guid
				}
				count = odata_count;
			} else {
				console.log(this.responseText);
			}
		}
	};
	req.send();
	return count;
}

function getFOIA_Vendor_Count(foiaRequestId){
	//debugger;
	var count = 0
	var req = new XMLHttpRequest();
	req.open("GET", Xrm.Utility.getGlobalContext().getClientUrl() + "/api/data/v9.2/avtex_avtex_foiarequest_contactset?$filter=avtex_foiarequestid eq "+foiaRequestId+"&$count=true", false);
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
				var odata_count = results["@odata.count"];
				for (var i = 0; i < results.value.length; i++) {
					var result = results.value[i];
					// Columns
					var avtex_avtex_foiarequest_contactid = result["avtex_avtex_foiarequest_contactid"]; // Guid
				}
				count = odata_count;
			} else {
				console.log(this.responseText);
			}
		}
	};
	req.send();
	return count;
}
