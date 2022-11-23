function showHideSubmission(executionContext)
{
    var formContext = executionContext.getFormContext();
	var submission = formContext.getAttribute("avtex_submission");
	if (submission != null){
	var submissionId = formContext.getAttribute("avtex_submission").getValue();
		if (submissionId != null){
		formContext.getControl("avtex_submission").setVisible(false);
		}
		else{
		formContext.getControl("avtex_submission").setVisible(true);
		}
	}
}

function onTypeChange(executionContext)
{
    var formContext = executionContext.getFormContext();
	var type = formContext.getAttribute("avtex_type").getValue();
		if (type == 1){ //organization
		formContext.getControl("avtex_keypersonnel").setVisible(false);
                formContext.getAttribute("avtex_keypersonnel").setValue(null);
		}
		else{
		formContext.getControl("avtex_keypersonnel").setVisible(true);
		}
}