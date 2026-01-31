var formContext;
function CopyConsolidatedReviewsToFinal(executionContext) {
    formContext = executionContext.getFormContext();    
    //https://docs.microsoft.com/en-us/powerapps/developer/model-driven-apps/clientapi/reference/attributes/getvalue
    let copyreviewstofinal = formContext.getAttribute("avtex_copyreviewstofinal").getValue();    
    if (copyreviewstofinal == 1) {        
        var confirmStrings = { text: "You are about to copy the consolidated reviews to the final Review. Select OK to continue.", title: "Copy Consolidated Reviews to Final" };
        var confirmOptions = { height: 120, width: 260 };
        Xrm.Navigation.openConfirmDialog(confirmStrings, confirmOptions).then(
            function success(result) {
                if (result.confirmed){                 
                CopyField("avtex_relevancestrengths", "avtex_fr_relevancestrength");
                CopyField("avtex_postrelevancescore","avtex_fr_relevancescore");
                CopyField("avtex_relevanceweaknesses","avtex_fr_relevanceweakness");
                CopyField("avtex_relevancedeficiencies","avtex_fr_relevancedeficiency");
                CopyField("avtex_relevancediscussion","avtex_fr_relevancediscussion");

                CopyField("avtex_postmeritscore","avtex_fr_postmeritscore");
                CopyField("avtex_technicalmeritstrengths","avtex_fr_technicalstrength");
                CopyField("avtex_technicalmeritweaknesses","avtex_fr_technicalweakness");
                CopyField("avtex_technicalmeritdeficiencies","avtex_fr_technicaldeficiency");
                CopyField("avtex_technicalmeritdiscussion","avtex_fr_technicaldiscussion");

                CopyField("avtex_postcapabilityscore","avtex_fr_capabilityscore");
                CopyField("avtex_offerorstrengths","avtex_fr_offerorstrength");
                CopyField("avtex_offerorweaknesses","avtex_fr_offerorweakness");
                CopyField("avtex_offerordeficiencies","avtex_fr_offerordeficiency");
                CopyField("avtex_offerordiscussion","avtex_fr_offerordiscussion"); 
                formContext.getAttribute("avtex_copyreviewstofinal").setValue(false);               
                }
                else
                {
                formContext.getAttribute("avtex_copyreviewstofinal").setValue(false);
                }
                formContext.data.save();
            },
            function (error) {
                console.log(error.message);
            }
        );
    }
}
function CopyField(fromField, toField){
	if(formContext.getAttribute(fromField) !== null)
	{
		let rel = formContext.getAttribute(fromField).getValue();
		if (formContext.getAttribute(toField) !== null)
			formContext.getAttribute(toField).setValue(rel);  
	}
}

