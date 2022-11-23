// https://docs.microsoft.com/en-us/powerapps/developer/model-driven-apps/clientapi/reference/xrm-navigation/openconfirmdialog
//Confirm with user that they want to save their disposition response:
//If user presses "OK", exit(set response date)
//If user presses "Cancel", clear the disposition response(erase the acceptable / unacceptable field)

this.formOnSave = function (executionContext) {
    var formContext = executionContext.getFormContext();   
    var confirmStrings = { text: "Select OK to confirm this Disposition Response.", title: "Dispositon Response Confirmation" };
    var confirmOptions = { height: 200, width: 450 };
    Xrm.Navigation.openConfirmDialog(confirmStrings, confirmOptions).then(
        function (success) {
            if (success.confirmed)
            {
            //formContext.getAttribute("telephone1").setValue("425-555-0100");
            //set the response date
            }            
            else {
                formContext.getAttribute("av_iscompleted").setValue(null);               
            }  
        }    
    );
}