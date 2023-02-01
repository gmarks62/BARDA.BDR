$(document).ready (function(){
techwatch_setFieldsOnChange();
techwatch_SetProprietaryOnChange();
});
function techwatch_setFieldsOnChange() {    
  $("#avtex_doesrelatetoactiveezbaa_aoi").change(onRelatedEzBaaAOIChange);
  onRelatedEzBaaAOIChange();
  $("#avtex_doesrelatetoactivebaaa_aoi").change(onRelatedBaaAOIChange);
  onRelatedBaaAOIChange();

}
function techwatch_SetProprietaryOnChange() {
$("#avtex_isproprietaryorconfidental").change(onProprietaryChanged);
 onProprietaryChanged();
}
function onProprietaryChanged(){
  var isYesChecked = $("#avtex_isproprietaryorconfidental_1").is(":checked");
  if(isYesChecked == true){
    $('[data-name="summary_Step6_section_Proprietary"]').parent().show();
  }
  else{
    $('[data-name="summary_Step6_section_Proprietary"]').parent().hide();
  }
}
function onRelatedEzBaaAOIChange() {
 
  var isYesChecked = $("#avtex_doesrelatetoactiveezbaa_aoi_1").is(":checked");
  if (isYesChecked == true){
    addRequiredValidator("avtex_areaofinterestezbaa");
    $("#avtex_areaofinterestezbaa_label").parents('td').show();   
  }
  else {
    removeRequiredValidator("avtex_areaofinterestezbaa");
   //lookup - #avtex_areaofinterestezbaa_name
   //rendered as dropdown - #avtex_areaofinterestezbaa_label
    $("#avtex_areaofinterestezbaa_label").parents('td').hide(); 
  }
}
function onRelatedBaaAOIChange() {
 
  var isYesChecked = $("#avtex_doesrelatetoactivebaaa_aoi_1").is(":checked");
  if (isYesChecked == true){
    addRequiredValidator("avtex_areaofinterestbaa");
    $("#avtex_areaofinterestbaa_label").parents('td').show();
  }
  else {
    removeRequiredValidator("avtex_areaofinterestbaa");
    $("#avtex_areaofinterestbaa_label").parents('td').hide();
  }
}
