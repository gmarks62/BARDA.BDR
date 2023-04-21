//Conditional Required Fields
var onBehalfOfRequiredFields = [
  "avtex_onbehalfoforganization",
  "avtex_onbehalfof_firstname",
  "avtex_onbehalfof_lastname",
  "avtex_onbehalfof_email",
  "avtex_onbehalfof_is_uscitizen"  
];
var onUSGFundingRequiredFields = [
  "avtex_ifyescontractorgrantname",
  "avtex_federalfundingtype"
];
var onPendingProposalRequiredFields = [
  "avtex_ifyespendingproposalsgrantscontracts"  
];
var indicationRequiredFields = [
  //"avtex_indication_discussnewindication",
  "avtex_iuetitle",
  "avtex_iuetypeid",
  "avtex_iuedescription"  
];

$(document).ready(function () { 




//MCM links
$('#Summary_ThreatAreas').parents('.control').after("<a href='https://www.medicalcountermeasures.gov/Request-BARDA-TechWatch-Meeting#twevaluation' id='trl_link' target='popup'>Active BARDA TechWatch Evaluation Areas</a>");
$('#avtex_technologyreadinesslevel_entityname').parents('.control').after("<a href='https://www.medicalcountermeasures.gov/App/Restricted/TRLGrid.html' id='trl_link' target='popup'>Technical Readiness Level (TRL) Descriptions</a>");

  summary_about_SetFieldsOnChange();
  summary_funding_SetFieldsOnChange();
  summary_product_setProductTypeOnChange();
  product_setOtherCheckboxOnChange();
  product_setExistingIndicationOnChange();
  product_addSubGridValidation("#Summary_ProductSubTypes","#Summary_Threat_Areas");
  techwatch_setFieldsOnChange();
  summary_SetFieldsOnChange();
  //Add Organization Link
   $('#avtex_organization').parents('.input-group').after("<a href='#' id='new_org_link' target='popup' onclick=\"window.open('../techwatch-new-org?type=about','popup','width=1600,height=1480'); return false;\">Add Organization</a>");
   $('#avtex_onbehalfoforganization').parents('.input-group').after("<a href='#' id='new_org_link2' target='popup' onclick=\"window.open('../techwatch-new-org?type=behalfof','popup','width=1600,height=1480'); return false;\">Add Organization</a>");
   
  //Summary_Funding_ThisProduct
   $('[data-name="Summary_Funding_ThisProduct"]').parent().hide();
    addFilters("avtex_mainproducttypeid", "Summary_ProductSubTypes", "avtex_producttypeid");
addFilters("avtex_threatareagroupid", "Summary_Threat_Areas", "avtex_threatareagroupid");

});
function summary_SetFieldsOnChange() {
$("#avtex_issubmissionconfirmed").change(summary_onConfirmedChanged);
 summary_onConfirmedChanged();

$("#avtex_isproprietaryorconfidental").change(summary_onProprietaryChanged);
 summary_onProprietaryChanged();
}
function summary_onConfirmedChanged() {  
    var isConfirmed = $("#avtex_issubmissionconfirmed").is(":checked");
    if (isConfirmed == true) {	 
     $("input[value='Submit']").removeAttr("disabled");     
    }
   else {     
      $("input[value='Submit']").attr("disabled", "disabled")
   }
}

function summary_onProprietaryChanged(){
  var isYesChecked = $("#avtex_isproprietaryorconfidental_1").is(":checked");
  if(isYesChecked == true){
    $('[data-name="summary_section_Proprietary"]').parent().show();
  }
  else{
    $('[data-name="summary_section_Proprietary"]').parent().hide();
  }
}
function summary_about_SetFieldsOnChange(){ 
 $("#avtex_submittingonbehalfofanothercompany").change(summary_onBehalfOfChange);
 summary_onBehalfOfChange();
}
function summary_onBehalfOfChange(){
  $('[data-name="summary_section_OnBehalfOfContact"]').parent().hide();
  var isYesChecked = $("#avtex_submittingonbehalfofanothercompany_1").is(":checked");
  if (isYesChecked == true){
    onBehalfOfRequiredFields.map(addRequiredValidator);
    $('[data-name="summary_section_OnBehalfOfContact"]').parent().show();    
  }
  else {
    onBehalfOfRequiredFields.map(removeRequiredValidator);
    $('[data-name="summary_section_OnBehalfOfContact"]').parent().hide();
  }
}
function summary_funding_SetFieldsOnChange() {
  $("#avtex_ifyescontractorgrantname").parents('td').hide();
  $("#avtex_federalfundingtype_entityname").parents('td').hide(); 
  $("#avtex_currentthisproduct_choice").change(onUSGFundingChange);
  onUSGFundingChange();

  $("#avtex_ifyespendingproposalsgrantscontracts").parents('td').hide(); 
  $("#avtex_pendinganyproduct_choice").change(onPendingProposalChange);
  onPendingProposalChange();
}
function summary_product_setProductTypeOnChange() {
    $("#avtex_mainproducttypeid").change(summary_onProductTypeChange);
    summary_onProductTypeChange();
}

function summary_onProductTypeChange() {

    //hide Indication
    $('[data-name="summary_section_Indication"]').parent().hide();
    removeRequiredValidator("avtex_indication_otherspecify");

    //hide Route
    $('[data-name="summary_section_Route"]').parent().hide();
    removeRequiredValidator("avtex_route_otherspecify");

    //hide Product Category 
    $('[data-name="summary_section_ProductCategory"]').parent().hide();
    removeRequiredValidator("avtex_productcategory_otherspecify");

    //hide Source Sample
    $('[data-name="summary_section_SourceSample"]').parent().hide();
    removeRequiredValidator("avtex_sourcesample_otherspecify");

    //hide Temperature
    $('[data-name="summary_section_Temperature"]').parent().hide();
    //hide Stability
    $('[data-name="summary_section_Stability"]').parent().hide();
    //hide Efficacy
    $('[data-name="summary_section_Efficacy"]').parent().hide();
    //debugger;
    var sel = document.getElementById("avtex_mainproducttypeid");
    //<option value="857220003">Other</option>
    switch (sel.options[sel.selectedIndex].value) {
        case "20c0b69f-7874-ec11-8f8e-001dd801e3d4": //<option value="20c0b69f-7874-ec11-8f8e-001dd801e3d4">Vaccine</option>
            //show Proposed Indication for Use
            $('[data-name="summary_section_Indication"]').parent().show();
            //show Route of Administration
            $('[data-name="summary_section_Route"]').parent().show();
            //show Efficacy
            $('[data-name="summary_section_Efficacy"]').parent().show();
            //show Product Stability
            $('[data-name="summary_section_Stability"]').parent().show();
            //show Temperature
            $('[data-name="summary_section_Temperature"]').parent().show();
            break;
        case "b2a0a699-7874-ec11-8f8e-001dd801e3d4": //<option value="b2a0a699-7874-ec11-8f8e-001dd801e3d4">Device</option>
            //show Source Sample
            $('[data-name="summary_section_SourceSample"]').parent().show();
            break;
        case "c1a0a699-7874-ec11-8f8e-001dd801e3d4": //<option value="c1a0a699-7874-ec11-8f8e-001dd801e3d4">Therapeutic</option>
            //show Proposed Indication for Use
            $('[data-name="summary_section_Indication"]').parent().show();
            //show Route of Administration
            $('[data-name="summary_section_Route"]').parent().show();
            //show Efficacy
            $('[data-name="summary_section_Efficacy"]').parent().show();
            //show Product Stability
            $('[data-name="summary_section_Stability"]').parent().show();
            //show Temperature
            $('[data-name="summary_section_Temperature"]').parent().show();
            break;
        case "32c0b69f-7874-ec11-8f8e-001dd801e3d4": //<option value="32c0b69f-7874-ec11-8f8e-001dd801e3d4">Other</option>
            $('[data-name="summary_section_ProductCategory"]').parent().show();
            break;
    }
}
function product_setExistingIndicationOnChange() {
$("#avtex_indication_doesproducthaveexisting").change(product_onExistingIndicationChanged);
 product_onExistingIndicationChanged();
}
function product_onExistingIndicationChanged() {
var isYesChecked = $("#avtex_indication_doesproducthaveexisting_1").is(":checked");
  if(isYesChecked == true){
    $("#avtex_indication_discussnewindication").parents('td').show();
    indicationRequiredFields.map(addRequiredValidator);
    indicationRequiredFields.map(showField);
  }
  else{
    $("#avtex_indication_discussnewindication").parents('td').hide();
    indicationRequiredFields.map(removeRequiredValidator);
    indicationRequiredFields.map(hideField);
  }
}

function showField(fieldName) {
  $("#" + fieldName).parents('td').show();

} 
function hideField(fieldName) {
  $("#" + fieldName).parents('td').hide();
}
