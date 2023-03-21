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
				formContext.getControl("avtex_readyforcocorreview1").setVisible(false);
				
				formContext.getControl("avtex_readyforcocorresearch").setVisible(false);
			}else{
				formContext.getControl("avtex_readyforcocorreview").setVisible(false);
				formContext.getControl("avtex_readyforcocorreview1").setVisible(true);
				
				formContext.getControl("avtex_readyforcocorresearch").setVisible(true);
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
	
	//6198
	var formName = formContext.ui.formSelector.getCurrentItem().getLabel().toLowerCase();
	var ctrl = formContext.getControl("avtex_readyforcocorreview");
	var ctrl1 = formContext.getControl("avtex_readyforcocorreview1");
	if (formName.includes("admin")){
		ctrl.setDisabled(false);
		ctrl1.setDisabled(false);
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
					ctrl.setDisabled(false);
					ctrl1.setDisabled(false);
				}else{
					if (!isConsultationDocuments){
						ctrl.setDisabled(true);
						ctrl1.setDisabled(true);
					}
					else{
						ctrl.setDisabled(false);
						ctrl1.setDisabled(false);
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
}
//4217