//Web Form - Create Techwatch
$(document).ready (function(){
  techwatch_SetProprietaryOnChange();
  });
  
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
  
  