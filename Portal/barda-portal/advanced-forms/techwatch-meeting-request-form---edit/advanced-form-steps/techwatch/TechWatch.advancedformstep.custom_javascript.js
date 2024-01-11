$(document).ready (function(){
techwatch_setFieldsOnChange();
techwatch_SetProprietaryOnChange();
});
function techwatch_setFieldsOnChange() {    
  $("#avtex_doesrelatetoactiveezbaa_aoi").change(onRelatedEzBaaAOIChange);
  onRelatedEzBaaAOIChange();
  $("#avtex_doesrelatetoactivebaaa_aoi").change(onRelatedBaaAOIChange);
  onRelatedBaaAOIChange();
  $("#avtex_doesrelatetoactivecampaign").change(onRelatedCampaignChange);
  onRelatedCampaignChange();

}
function techwatch_SetProprietaryOnChange() {
$("#avtex_isproprietaryorconfidental").change(onProprietaryChanged);
 onProprietaryChanged();
}
function onProprietaryChanged(){
  var isYesChecked = $("#avtex_isproprietaryorconfidental_1").is(":checked");
  if(isYesChecked == true){
    $('[data-name="tab_Step6_section_Proprietary"]').parent().show();
  }
  else{
    $('[data-name="tab_Step6_section_Proprietary"]').parent().hide();
  }
}


