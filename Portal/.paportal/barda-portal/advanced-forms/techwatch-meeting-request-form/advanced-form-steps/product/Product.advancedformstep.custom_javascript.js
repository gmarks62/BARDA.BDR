var indicationRequiredFields = [
  //"avtex_indication_discussnewindication",
  "avtex_iuetitle",
  "avtex_iuetypeid",
  "avtex_iuedescription"  
];


$(document).ready(function () {

//MCM links
$('#TechWatch_Product_ThreatAreas').parents('.control').after("<a href='https://www.medicalcountermeasures.gov/Request-BARDA-TechWatch-Meeting#twevaluation' id='trl_link' target='popup'>Active BARDA TechWatch Evaluation Areas</a>");
$('#avtex_technologyreadinesslevel_entityname').parents('.control').after("<a href='https://www.medicalcountermeasures.gov/App/Restricted/TRLGrid.html' id='trl_link' target='popup'>Technical Readiness Level (TRL) Descriptions</a>");

  addFilters("avtex_mainproducttypeid", "TechWatch_ProductSubTypes", "avtex_producttypeid");
addFilters("avtex_threatareagroupid", "TechWatch_Product_ThreatAreas", "avtex_threatareagroupid");

    product_setProductTypeOnChange();
    product_setOtherCheckboxOnChange();
    product_setExistingIndicationOnChange();
    product_addSubGridValidation("#TechWatch_ProductSubTypes","#TechWatch_Product_ThreatAreas");

});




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


  function addOverlay(){
    $("#TechWatch_ProductSubTypes").closest(".control").css("position", "relative");
    $("#TechWatch_ProductSubTypes").closest(".control").prepend("<div class='overlay' style='background-color: rgba(255, 255, 255, 0.85);position: absolute;left: 0;right: 0;top: 0;bottom: 0;z-index: 1;text-align: center;padding: 5px;font-style: italic;'>Please wait while existing subtypes are removed...</div>")
  }

  function removeOverlay(){
    $("#TechWatch_ProductSubTypes").closest(".control").css("position", "");
    $("#TechWatch_ProductSubTypes").closest(".control").find(".overlay").remove();
  }