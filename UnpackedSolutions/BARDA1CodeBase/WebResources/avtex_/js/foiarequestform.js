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
}

