function lockUnlockPreDeliveryApproval(executionContext)
{
   let formContext = executionContext.getFormContext();
   let globalContext = Xrm.Utility.getGlobalContext();
   let preDeliveryApproval = formContext.getAttribute("avtex_predeliveryapprovedbycocor").getValue();
    if (preDeliveryApproval != null){
        
        if (preDeliveryApproval == 1)
        {
           
            lockField(executionContext,"avtex_certificateofanalysisreviewed");
            lockField(executionContext,"avtex_certificateofanalysiscomment");
            lockField(executionContext,"avtex_qualitydispositionletterreviewed");
            lockField(executionContext,"avtex_qualitydispositionlettercomment");
            lockField(executionContext,"avtex_productsafetydatasheetsupplied2");
            lockField(executionContext,"avtex_productsafetydatasheetcomment");
            //lockField(executionContext,"avtex_samplelabelanddateofmfgsupplied");
            //lockField(executionContext,"avtex_samplelabelslotdatamfgexpdatecomment");
        // lockField(executionContext,"avtex_additionalinformationrequestmemo");
            lockField(executionContext,"avtex_additionalinformationreceived");
            lockField(executionContext,"avtex_predeliveryapprovedbycocor");
            lockField(executionContext,"avtex_reviewrecommendation");
            lockField(executionContext,"avtex_predeliveryapprovedby");
            lockField(executionContext,"avtex_predeliveryapprovaldate");
            lockField(executionContext,"avtex_rqapredeliveryreviewperformed");
            //avtex_predeliveryapprovedbycocor
        }
        else{
            
            unlockField(executionContext,"avtex_certificateofanalysisreviewed");
            unlockField(executionContext,"avtex_certificateofanalysiscomment");
            unlockField(executionContext,"avtex_qualitydispositionletterreviewed");
            unlockField(executionContext,"avtex_qualitydispositionlettercomment");
            unlockField(executionContext,"avtex_productsafetydatasheetsupplied2");
            unlockField(executionContext,"avtex_productsafetydatasheetcomment");
            //unlockField(executionContext,"avtex_samplelabelanddateofmfgsupplied");
            //unlockField(executionContext,"avtex_samplelabelslotdatamfgexpdatecomment");
            unlockField(executionContext,"avtex_additionalinformationrequestmemo");
            unlockField(executionContext,"avtex_additionalinformationreceived");
           
            //clear approval field                       
            //avtex_predeliveryapprovedby
            unlockField(executionContext,"avtex_predeliveryapprovedby");
            formContext.getAttribute("avtex_predeliveryapprovedby").setValue(null);
            //avtex_predeliveryapprovaldate
            unlockField(executionContext,"avtex_predeliveryapprovaldate");
            formContext.getAttribute("avtex_predeliveryapprovaldate").setValue(null);
        }
    }
}
function lockField(executionContext,fieldName){
	 var formContext = executionContext.getFormContext();
     formContext.getControl(fieldName).setDisabled(true);
}

function unlockField(executionContext,fieldName){
	 var formContext = executionContext.getFormContext();
     formContext.getControl(fieldName).setDisabled(false);
}