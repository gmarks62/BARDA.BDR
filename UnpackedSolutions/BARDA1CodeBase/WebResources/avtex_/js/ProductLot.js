function PreDeliveryApprovalAlert(executionContext) {
    let formContext = executionContext.getFormContext();
    //get avtex_manufacturerreleasedate and avtex_reviewrecommendationdate
    //https://docs.microsoft.com/en-us/powerapps/developer/model-driven-apps/clientapi/reference/attributes/getvalue
    let manufacturerreleasedate = formContext.getAttribute("avtex_manufacturerreleasedate").getValue();
    let reviewrecommendationdate = formContext.getAttribute("avtex_reviewrecommendationdate").getValue();
    if (manufacturerreleasedate == null || reviewrecommendationdate == null) {
        formContext.getAttribute("avtex_predeliveryapprovedbycocor").setValue(false);
        var alertStrings = { confirmButtonLabel: "OK", text: "Manufacture Release Date is required prior to approval, please try again once manufacture release date is provided by manufacturer and populated in the system.", title: "CO/COR Pre Delivery Approval" };
        var alertOptions = { height: 120, width: 260 };
        Xrm.Navigation.openAlertDialog(alertStrings, alertOptions).then(
            function success(result) {
                console.log(formContext.getAttribute("avtex_predeliveryapprovedbycocor").getValue());
            },
            function (error) {
                console.log(error.message);
            }
        );
    }
}

function lockField(executionContext, fieldName) {
    var formContext = executionContext.getFormContext();
    formContext.getControl(fieldName).setDisabled(true);
}

function unlockField(executionContext, fieldName) {
    var formContext = executionContext.getFormContext();
    formContext.getControl(fieldName).setDisabled(false);
}

function lockUnlockReviewPerformedVerified(executionContext) {
    var formContext = executionContext.getFormContext();
    var globalContext = Xrm.Utility.getGlobalContext();

    var isReviewPerformed = formContext.getAttribute("avtex_rqapredeliveryreviewperformed").getValue();
    var reviewPerformedBy = formContext.getAttribute("avtex_rqapredeliveryreviewperformedby").getValue();
    var reviewVerifiedBy = formContext.getAttribute("avtex_reviewrecommendedby").getValue();
    var currentUserId = globalContext.getUserId();


    if (reviewPerformedBy != null) {
        var reviewPerformedByUserId = reviewPerformedBy[0].id;
        if (reviewPerformedByUserId == currentUserId) {
            lockField(executionContext, "avtex_reviewrecommendation");
        }
        else {
            unlockField(executionContext, "avtex_reviewrecommendation");
        }
    }

    /*
    if (reviewVerifiedBy != null){
        var reviewVerifiedByUserId = reviewVerifiedBy[0].id;
        if (reviewVerifiedByUserId == currentUserId){
            lockField(executionContext,"avtex_rqapredeliveryreviewperformed");
        }
        else{
            unlockField(executionContext,"avtex_rqapredeliveryreviewperformed");
        }
    }
    */
    else {
        var certReviewed = formContext.getAttribute("avtex_certificateofanalysisreviewed").getValue();
        var letterReviewed = formContext.getAttribute("avtex_qualitydispositionletterreviewed").getValue();
        
        var productSafetyDataSheetSupplied = formContext.getAttribute("avtex_productsafetydatasheetsupplied2").getValue();
        var sampleLabelsSupplied = formContext.getAttribute("avtex_samplelabelssupplied").getValue();
        var lotDataSupplied = formContext.getAttribute("avtex_lotdatasupplied").getValue();
        var manufactureDateSupplied = formContext.getAttribute("avtex_manufacturedatesupplied").getValue();
        var expirationDateSupplied = formContext.getAttribute("avtex_expirationdatesupplied").getValue();
        
        //var labelSupplied = formContext.getAttribute("avtex_samplelabelanddateofmfgsupplied").getValue();
        //var dataSheetSupplied = formContext.getAttribute("avtex_productsafetydatasheetsupplied").getValue();
        
        
        if (certReviewed == true && 
            letterReviewed == true && 
            (productSafetyDataSheetSupplied == 721380000 || productSafetyDataSheetSupplied == 721380002) &&
            (sampleLabelsSupplied == 721380000 || sampleLabelsSupplied == 721380002) &&
            (lotDataSupplied == 721380000 || lotDataSupplied == 721380002) &&
            (manufactureDateSupplied == 721380000 || manufactureDateSupplied == 721380002) &&
            (expirationDateSupplied == 721380000 || expirationDateSupplied == 721380002)) {
            unlockField(executionContext, "avtex_rqapredeliveryreviewperformed");
            //unlockField(executionContext, "avtex_rqapredeliveryreviewperformedby");
            if (reviewPerformedBy != null) {
                var reviewPerformedByUserId = reviewPerformedBy[0].id;
                if (reviewPerformedByUserId == currentUserId) {
                    lockField(executionContext, "avtex_reviewrecommendation");
                }
                else {
                    lockField(executionContext, "avtex_rqapredeliveryreviewperformed");
                    unlockField(executionContext, "avtex_reviewrecommendation");
                }
            }
            else {
                lockField(executionContext, "avtex_reviewrecommendation");
            }
        }
        else {
            if (formContext.getAttribute("avtex_rqapredeliveryreviewperformedby").getValue() == null) {
                formContext.getAttribute("avtex_rqapredeliveryreviewperformed").setValue(null);
            }
            lockField(executionContext, "avtex_rqapredeliveryreviewperformed");
            //lockField(executionContext, "avtex_rqapredeliveryreviewperformedby");
            lockField(executionContext, "avtex_reviewrecommendation");
            lockField(executionContext, "avtex_predeliveryapprovedbycocor");
        }
    }
}