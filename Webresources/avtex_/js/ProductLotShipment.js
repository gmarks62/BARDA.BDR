//ProductLotShipment
function DeviationDosesAlert(executionContext) {
    let formContext = executionContext.getFormContext();
    //get avtex_manufacturerreleasedate and avtex_reviewrecommendationdate
    //https://docs.microsoft.com/en-us/powerapps/developer/model-driven-apps/clientapi/reference/attributes/getvalue
    //avtex_totaldosesreceived + avtex_deviationquantitydoses  <  avtex_dosesshipped

    let totaldosesreceived = formContext.getAttribute("avtex_totaldosesreceived").getValue();
    let deviationquantitydoses = formContext.getAttribute("avtex_deviationquantitydoses").getValue();
    let dosesshipped = formContext.getAttribute("avtex_dosesshipped").getValue();

    if (totaldosesreceived + deviationquantitydoses >  dosesshipped) {
       
        var alertStrings = { confirmButtonLabel: "OK", text: "Total Doses Accepted (Total Doses Received + Accepted Deviation Quantity Doses) exceeds Total Doses shipped, please correct Deviation Quantity (doses).", title: "Deviation Quantity" };
        var alertOptions = { height: 120, width: 260 };
        Xrm.Navigation.openAlertDialog(alertStrings, alertOptions).then(
            function success(result) {
                formContext.getAttribute("avtex_deviationquantitydoses").setValue(null);
            },
            function (error) {
                console.log(error.message);
            }
        );
    }
}