//Conditional Required Fields
var onUSGFundingRequiredFields = [
    "avtex_ifyescontractorgrantname",
    "avtex_federalfundingtype"
];
var onPendingProposalRequiredFields = [
    "avtex_ifyespendingproposalsgrantscontracts"
];

$(document).ready(function () {
    funding_SetFieldsOnChange();
});
function funding_SetFieldsOnChange() {
    //Disclaimer
    $('[data-name="tab_Step4_section_DISCLAIMER"]').parent().hide();
    $('[data-name="tab_Step4_section_DISCLAIMER"]').parent().find("legend").css({"fontWeight": "bold", "backgroundColor": "#f8d7da", "color": "#721c24"})
    $('[data-name="tab_Step4_section_DISCLAIMER"]').parent().find("legend").css("border", "3px solid #f5c6cb")

    $("#avtex_pendingthisproduct_choice").change(onPendingFundingThisProductChange);
    onPendingFundingThisProductChange();
    //Current USG Funding of this product : avtex_currentusgfundingofthisproduct
    $("#avtex_ifyescontractorgrantname").parents('td').hide();
    $("#avtex_federalfundingtype_entityname").parents('td').hide();
    $("#avtex_currentthisproduct_choice").change(onUSGFundingChange);
    onUSGFundingChange();
    //Pending Proposals Grants and Contracts with BARDA : avtex_pendinggrantscontractsanyproduct
    $("#avtex_ifyespendingproposalsgrantscontracts").parents('td').hide();
    $("#avtex_pendinganyproduct_choice").change(onPendingProposalChange);
    onPendingProposalChange();
}
function onPendingFundingThisProductChange() {
    var isYesChecked = $("#avtex_pendingthisproduct_choice option:selected").val();
    if (isYesChecked == "1") {
        //$("#NextButton").prop("disabled", true);    
        $('[data-name="tab_Step4_section_DISCLAIMER"]').parent().show();
        $("input[value='Next']").attr("disabled", "disabled")
    }
    else {
        //$("#NextButton").prop("disabled", false);   
        $('[data-name="tab_Step4_section_DISCLAIMER"]').parent().hide();
        $("input[value='Next']").removeAttr("disabled")

    }
}
