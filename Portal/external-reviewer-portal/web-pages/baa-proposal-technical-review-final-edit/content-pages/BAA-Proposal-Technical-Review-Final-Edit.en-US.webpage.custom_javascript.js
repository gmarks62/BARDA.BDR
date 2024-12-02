//Enable and Disable final field.
$(document).ready(function () {
  //If Complete, to submissions page
  if ($("#avtex_reviewstatus").val() != "2")
    window.location = "/submissions"


  //Remove all options except "Acceptable" and "Unacceptable"
  $("#avtex_finalrecommendation option").each(function () {
    if ($(this).val() != '857220002' && $(this).val() != '857220003' && $(this).val() != '') {
      $(this).remove();
    }
  });

  //Disable final fields by default
  $("#avtex_finalrecommendationdate_datepicker_description").attr("style", "pointer-events: none;  background-color: #f0f0f0;");
  $(".icon-calendar").parent().hide();
  $("#avtex_finalrecommendation, #avtex_postscorelock input").attr("disabled", "disabled");

  setRequiredFieldsAndToggleEnabled();
  $("#avtex_postrelevancescore, #avtex_postmeritscore, #avtex_postcapabilityscore").change(setRequiredFieldsAndToggleEnabled)


  $("#avtex_finalrecommendation, #avtex_postscorelock input").change(EnableDisableFinalFields);
  $("#avtex_finalrecommendationdate_datepicker_description").closest(".control").on( "dp.change", EnableDisableFinalFields);
})

function EnableDisableFinalFields(){
  if ($("#avtex_finalrecommendation").val() != "" && $("#avtex_postscorelock input:checked").val() == "1")
  {
    $("#avtex_finalrecommendationdate_datepicker_description").val(new Date().toLocaleDateString()); 
    $("#avtex_finalrecommendationdate").val(getTodayDate());
    $("#avtex_reviewstatus").val("3");
    $("#UpdateButton").val("Submit");
  }  
  else
  {
    $("#avtex_finalrecommendationdate_datepicker_description").val(""); 
    $("#avtex_finalrecommendationdate").val("");
    $("#avtex_reviewstatus").val("2");
    $("#UpdateButton").val("Save");
  }
      
}

function setRequiredFieldsAndToggleEnabled() {
  if ($("#avtex_postrelevancescore").val() == "1")
    makeRequired("avtex_relevancedeficiencies");
  else
    makeNotRequired("avtex_relevancedeficiencies");

  if ($("#avtex_postmeritscore").val() == "1")
    makeRequired("avtex_technicalmeritdeficiencies");
  else
    makeNotRequired("avtex_technicalmeritdeficiencies");

  if ($("#avtex_postcapabilityscore").val() == "1")
    makeRequired("avtex_offerordeficiencies");
  else
    makeNotRequired("avtex_offerordeficiencies");

  if ($("#avtex_postrelevancescore").val() != "" && $("#avtex_postmeritscore").val() != "" && $("#avtex_postcapabilityscore").val() != "") {
    $("#avtex_finalrecommendation, #avtex_postscorelock input").removeAttr("disabled", "disabled");
  }
  else{
    $("#avtex_finalrecommendation, #avtex_postscorelock input").attr("disabled", "disabled");
  }
}