///////////////////////////////////////////////////////////////////////////////////////////////////
function onFormLoad(executionContext)
{
	updateFormFromFoiaTask(executionContext.getFormContext());
	onChangeExemption(executionContext,3);
	onChangeExemption(executionContext,5);
	onChangeExemption(executionContext,6);
}

///////////////////////////////////////////////////////////////////////////////////////////////////
function onFormSave(executionContext)
{
	var formContext = executionContext.getFormContext();

	var taskType = formContext.getAttribute('avtex_foiatasktype').getValue();
	if (taskType != null)
	{	
		if (taskType === 1 || tasskType === 6) //CO Research and Review or COR Research and Review
		{
			var recordsLocated = formContext.getAttribute("avtex_icompletedasearchandrecordswerelocated");
			var recordsNotLocated = formContext.getAttribute("avtex_asearchwasperformedandnorecordswerelocated");
			var timeSpentSearching = formContext.getAttribute("avtex_totaltimespentsearchingfordocuments");
			var statusCode = formContext.getAttribute("statuscode");

			if (recordsLocated === null && recordsNotLocated === null && statusCode === 2)
			{
				saveEvent.preventDefault();
				Xrm.Navigation.openAlertDialog("A selection of 'Records Located' or 'Records Not Located' must be made");
			}
		}
	}
}

///////////////////////////////////////////////////////////////////////////////////////////////////
function onChangeFOIATask(executionContext)
{
	updateFormFromFoiaTask(executionContext.getFormContext());
}

///////////////////////////////////////////////////////////////////////////////////////////////////
function updateFormFromFoiaTask(formContext)
{
	if (formContext.getAttribute('avtex_foiatasktype') != null)
	{
		var taskType = formContext.getAttribute('avtex_foiatasktype').getValue();
		if (taskType != null)
		{
			if (taskType === 5 || taskType === 6) //CO Research and Review or COR Research and Review
			{
				formContext.ui.tabs.get("tab_general").setVisible(false);
				formContext.ui.tabs.get("tab_co_cor_research").setVisible(true);
				formContext.ui.tabs.get("tab_co_cor_review").setVisible(true);
				setupResearchAndReviewTab(formContext);
			}
			else if (taskType === 7 || taskType === 8) //CO Review or COR Review
			{
				formContext.ui.tabs.get("tab_general").setVisible(false);
				formContext.ui.tabs.get("tab_co_cor_research").setVisible(false);
				formContext.ui.tabs.get("tab_co_cor_review").setVisible(true);	
				setupReviewOrOtherTab(formContext, taskType);
			}
			//else if (taskType === 5 || taskType === 6) //CO Research and Review or COR Research and Review
			//{
			//	formContext.ui.tabs.get("tab_general").setVisible(false);
			//	formContext.ui.tabs.get("tab_co_cor_research").setVisible(true);
			//	formContext.ui.tabs.get("tab_co_cor_review").setVisible(true);	
			//	setupReviewOrOtherTab(formContext, taskType);				
			//}
			else //Other = general
			{
				formContext.ui.tabs.get("tab_general").setVisible(true);
				formContext.ui.tabs.get("tab_co_cor_research").setVisible(false);
				formContext.ui.tabs.get("tab_co_cor_review").setVisible(false);						
				setupReviewOrOtherTab(formContext, taskType);
			}
		}
	}
}

///////////////////////////////////////////////////////////////////////////////////////////////////
function resetResearchTabFields(executionContext)
{
	var formContext = executionContext.getFormContext();
	setupResearchAndReviewTab(formContext);
}

///////////////////////////////////////////////////////////////////////////////////////////////////
function setupResearchAndReviewTab(formContext)
{
	debugger;
	resetAllFields(formContext);
	
	formContext.getAttribute("avtex_roledescription").setRequiredLevel("required");
	formContext.getAttribute("avtex_keywordsused").setRequiredLevel("required");
	
	//N/A = 721380000
	//No  = 721380001
	//Yes = 721380002
	
	formContext.getAttribute("avtex_searchlocationonedrivefiles").setRequiredLevel("required");
	if (formContext.getAttribute("avtex_searchlocationonedrivefiles") !== null && formContext.getAttribute("avtex_searchlocationonedrivefiles").getValue() === 721380002)
		formContext.getAttribute("avtex_searchlocationonedrivefilesdetails").setRequiredLevel("required");
	else
		formContext.getAttribute("avtex_searchlocationonedrivefilesdetails").setRequiredLevel("none");
	
	formContext.getAttribute("avtex_searchlocationsharepoint").setRequiredLevel("required");
	if (formContext.getAttribute("avtex_searchlocationsharepoint") !== null && formContext.getAttribute("avtex_searchlocationsharepoint").getValue() === 721380002)
		formContext.getAttribute("avtex_searchlocationsharepointdetails").setRequiredLevel("required");
	else
		formContext.getAttribute("avtex_searchlocationsharepointdetails").setRequiredLevel("none");
		
	formContext.getAttribute("avtex_searchlocationprism").setRequiredLevel("required");
	if(formContext.getAttribute("avtex_searchlocationprism") !== null && formContext.getAttribute("avtex_searchlocationprism").getValue() === 721380002)
		formContext.getAttribute("avtex_searchlocationprismdetails").setRequiredLevel("required");
	else
		formContext.getAttribute("avtex_searchlocationprismdetails").setRequiredLevel("none");
	
	formContext.getAttribute("avtex_searchlocationtextmessages").setRequiredLevel("required");
	if(formContext.getAttribute("avtex_searchlocationtextmessages") !== null && formContext.getAttribute("avtex_searchlocationtextmessages").getValue() === 721380002)
		formContext.getAttribute("avtex_searchlocationtextmessagesdetails").setRequiredLevel("required");
	else
		formContext.getAttribute("avtex_searchlocationtextmessagesdetails").setRequiredLevel("none");
	
	formContext.getAttribute("avtex_searchlocationoutlookemails").setRequiredLevel("required");
	if(formContext.getAttribute("avtex_searchlocationoutlookemails") !== null && formContext.getAttribute("avtex_searchlocationoutlookemails").getValue() === 721380002)
		formContext.getAttribute("avtex_searchlocationoutlookemailsdetails").setRequiredLevel("required");
	else
		formContext.getAttribute("avtex_searchlocationoutlookemailsdetails").setRequiredLevel("none");
	
	formContext.getAttribute("avtex_searchlocationhandwrittennotes").setRequiredLevel("required");
	if(formContext.getAttribute("avtex_searchlocationhandwrittennotes") !== null && formContext.getAttribute("avtex_searchlocationhandwrittennotes").getValue() === 721380002)
		formContext.getAttribute("avtex_searchlocationhandwrittennotesdetails").setRequiredLevel("required");
	else
		formContext.getAttribute("avtex_searchlocationhandwrittennotesdetails").setRequiredLevel("none");
	
	if(formContext.getAttribute("avtex_searchlocationother") !== null && formContext.getAttribute("avtex_searchlocationother").getValue() === 721380002)
	{
		formContext.getAttribute("avtex_searchlocationotherpleaseexplain").setRequiredLevel("required");
		formContext.getAttribute("avtex_searchlocationotherdetails").setRequiredLevel("required");
	}
	else
	{
		formContext.getAttribute("avtex_searchlocationotherpleaseexplain").setRequiredLevel("none");
		formContext.getAttribute("avtex_searchlocationotherdetails").setRequiredLevel("none");		
	}
	
	formContext.getAttribute("avtex_recordsearch").setRequiredLevel("required");
	formContext.getAttribute("avtex_totaltimespentsearchingfordocuments").setRequiredLevel("required");

	formContext.getAttribute("avtex_foiaexemption3").setRequiredLevel("none");
	formContext.getAttribute("avtex_foiaexemption3rationale").setRequiredLevel("none");
	formContext.getAttribute("avtex_foiaexemption5").setRequiredLevel("none");
	formContext.getAttribute("avtex_foiaexemption5rationale").setRequiredLevel("none");
	formContext.getAttribute("avtex_foiaexemption6").setRequiredLevel("none");
	formContext.getAttribute("avtex_foiaexemption6rationale").setRequiredLevel("none");
	
	
	///////////////////////////////////////////////
	// added review pieces to this tab for Research AND REVIEW
	var noFoiaExemption = false;
	
	formContext.getAttribute("avtex_roledescription").setRequiredLevel("required");
	formContext.getAttribute("avtex_totaltimespentreviewingdocuments").setRequiredLevel("required");

	if(formContext.getAttribute("avtex_noexemptionsapplied") !== null)
	{
		var value = formContext.getAttribute("avtex_noexemptionsapplied").getValue();
	
		if (value !== null && value === true)
		{
			noFoiaExemption =  true;
		}
	}
	
	if (noFoiaExemption === false)
	{
		formContext.getAttribute("avtex_foiaexemption3").setRequiredLevel("required");
		formContext.getAttribute("avtex_foiaexemption5").setRequiredLevel("required");
		formContext.getAttribute("avtex_foiaexemption6").setRequiredLevel("required");
	}	
}

///////////////////////////////////////////////////////////////////////////////////////////////////
function setupReviewOrOtherTab(formContext, taskType)
{
	resetAllFields(formContext);
	var noFoiaExemption = false;
	
	if (taskType === 7 || taskType === 8) //CO Review or COR Review
	{
		formContext.getAttribute("avtex_roledescription").setRequiredLevel("required");
		formContext.getAttribute("avtex_totaltimespentreviewingdocuments").setRequiredLevel("required");
		
		if(formContext.getAttribute("avtex_noexemptionsapplied") !== null)
		{
			var value = formContext.getAttribute("avtex_noexemptionsapplied").getValue();
		
			if (value !== null && value === true)
			{
				noFoiaExemption =  true;
			}
		}
		
		if (noFoiaExemption === false)
		{
			formContext.getAttribute("avtex_foiaexemption3").setRequiredLevel("required");
			formContext.getAttribute("avtex_foiaexemption5").setRequiredLevel("required");
			formContext.getAttribute("avtex_foiaexemption6").setRequiredLevel("required");
		}
	}	
	else //Other
	{
	}
}

///////////////////////////////////////////////////////////////////////////////////////////////////
function resetAllFields(formContext)
{
	//formContext.getAttribute("avtex_roledescription").setRequiredLevel("none");
	formContext.getAttribute("avtex_keywordsused").setRequiredLevel("none");
	formContext.getAttribute("avtex_searchlocationonedrivefiles").setRequiredLevel("none");
	formContext.getAttribute("avtex_searchlocationonedrivefilesdetails").setRequiredLevel("none");
	formContext.getAttribute("avtex_searchlocationsharepoint").setRequiredLevel("none");
	formContext.getAttribute("avtex_searchlocationsharepointdetails").setRequiredLevel("none");
	formContext.getAttribute("avtex_searchlocationprism").setRequiredLevel("none");
	formContext.getAttribute("avtex_searchlocationprismdetails").setRequiredLevel("none");
	formContext.getAttribute("avtex_searchlocationtextmessages").setRequiredLevel("none");
	formContext.getAttribute("avtex_searchlocationtextmessagesdetails").setRequiredLevel("none");
	formContext.getAttribute("avtex_searchlocationoutlookemails").setRequiredLevel("none");
	formContext.getAttribute("avtex_searchlocationoutlookemailsdetails").setRequiredLevel("none");
	formContext.getAttribute("avtex_searchlocationhandwrittennotes").setRequiredLevel("none");
	formContext.getAttribute("avtex_searchlocationhandwrittennotesdetails").setRequiredLevel("none");
	formContext.getAttribute("avtex_totaltimespentsearchingfordocuments").setRequiredLevel("none");
	formContext.getAttribute("avtex_totaltimespentreviewingdocuments").setRequiredLevel("none");
	formContext.getAttribute("avtex_recordsearch").setRequiredLevel("none");
	formContext.getAttribute("avtex_searchlocationotherpleaseexplain").setRequiredLevel("none");
	formContext.getAttribute("avtex_searchlocationotherdetails").setRequiredLevel("none");

	formContext.getAttribute("avtex_foiaexemption3").setRequiredLevel("none");
	formContext.getAttribute("avtex_foiaexemption3rationale").setRequiredLevel("none");
	formContext.getAttribute("avtex_foiaexemption5").setRequiredLevel("none");
	formContext.getAttribute("avtex_foiaexemption5rationale").setRequiredLevel("none");
	formContext.getAttribute("avtex_foiaexemption6").setRequiredLevel("none");
	formContext.getAttribute("avtex_foiaexemption6rationale").setRequiredLevel("none");
}

///////////////////////////////////////////////////////////////////////////////////////////////////
function onChangeExemption(executionContext, exemptionNumber)
{
	var formContext = executionContext.getFormContext();
	
	if(formContext.getAttribute("avtex_foiaexemption" + exemptionNumber) !== null)
	{	
		var value = formContext.getAttribute("avtex_foiaexemption" + exemptionNumber).getValue();
		if (value !== null)
		{
			if (value === 1)
			{
				formContext.getAttribute("avtex_foiaexemption"+exemptionNumber + "rationale").setRequiredLevel("required");
			}
			else
			{
				formContext.getAttribute("avtex_foiaexemption"+exemptionNumber + "rationale").setRequiredLevel("none");
			}
		}
		else
		{
			formContext.getAttribute("avtex_foiaexemption"+exemptionNumber + "rationale").setRequiredLevel("none");
		}		
	}
	else
	{
		formContext.getAttribute("avtex_foiaexemption"+exemptionNumber + "rationale").setRequiredLevel("none");
	}	
}

///////////////////////////////////////////////////////////////////////////////////////////////////
function onChangeNoExemptionsApplied(executionContext)
{
	var formContext = executionContext.getFormContext();

	if(formContext.getAttribute("avtex_noexemptionsapplied") !== null)
	{
		var value = formContext.getAttribute("avtex_noexemptionsapplied").getValue();
		
		if (value !== null && value === true)
		{
			formContext.getAttribute("avtex_foiaexemption3").setRequiredLevel("none");
			formContext.getAttribute("avtex_foiaexemption3rationale").setRequiredLevel("none");
			formContext.getAttribute("avtex_foiaexemption5").setRequiredLevel("none");
			formContext.getAttribute("avtex_foiaexemption5rationale").setRequiredLevel("none");
			formContext.getAttribute("avtex_foiaexemption6").setRequiredLevel("none");
			formContext.getAttribute("avtex_foiaexemption6rationale").setRequiredLevel("none");
			
			formContext.getAttribute("avtex_foiaexemption3").setValue(2);
			formContext.getAttribute("avtex_foiaexemption5").setValue(2);
			formContext.getAttribute("avtex_foiaexemption6").setValue(2);	
			
			formContext.getAttribute("avtex_foiaexemption3rationale").setValue(null);
			formContext.getAttribute("avtex_foiaexemption5rationale").setValue(null);
			formContext.getAttribute("avtex_foiaexemption6rationale").setValue(null);
		}
		else if (value !== null && value === false)
		{
			formContext.getAttribute("avtex_foiaexemption3").setValue(null);
			formContext.getAttribute("avtex_foiaexemption5").setValue(null);
			formContext.getAttribute("avtex_foiaexemption6").setValue(null);			
		}
	}
	
	updateFormFromFoiaTask(formContext);
	
	onChangeExemption(executionContext,3);
	onChangeExemption(executionContext,5);
	onChangeExemption(executionContext,6);
}