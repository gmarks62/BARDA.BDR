//Enable and Disable final field.
$(document).ready(function () {
  //If Complete, to submissions page
  if ($("#avtex_reviewstatus").val() != "1")
    window.location = "/submissions"


  //Remove all options except "Acceptable" and "Unacceptable"
  $("#avtex_prescorerecommendation option").each(function () {
    if ($(this).val() != '857220002' && $(this).val() != '857220003') {
      $(this).remove();
    }
  });

  //Disable final fields by default
  $("#avtex_initialrecommendationdate_datepicker_description").attr("readonly", "readonly").css("background", "#eee");
  $(".icon-calendar").parent().hide();
  $("#avtex_prescorerecommendation, #avtex_prescorelock input").attr("disabled", "disabled");

  setRequiredFieldsAndToggleEnabled();
  $("#avtex_relevancescore, #avtex_technicalmeritscore, #avtex_offerorcapabilitiesscore").change(setRequiredFieldsAndToggleEnabled)


  $("#avtex_finalrecommendation, #avtex_prescorelock input").change(EnableDisableFinalFields);
  $("#avtex_initialrecommendationdate_datepicker_description").closest(".control").on( "dp.change", EnableDisableFinalFields);
})

function EnableDisableFinalFields(){
  if ($("#avtex_prescorerecommendation").val() != "" && $("#avtex_prescorelock input:checked").val() == "1")
  {
    $("#avtex_reviewstatus").val("2");
    $("#avtex_initialrecommendationdate_datepicker_description").val(new Date().toLocaleDateString()); 
    $("#UpdateButton").val("Submit");
  }
  else
  {
    $("#avtex_reviewstatus").val("1");
    $("#avtex_initialrecommendationdate_datepicker_description").val("");
    $("#UpdateButton").val("Save"); 
  }
      
}

function setRequiredFieldsAndToggleEnabled() {
  if ($("#avtex_relevancescore").val() == "1")
    makeRequired("avtex_prerelevancedeficiencies");
  else
    makeNotRequired("avtex_prerelevancedeficiencies");

  if ($("#avtex_technicalmeritscore").val() == "1")
    makeRequired("avtex_pretechnicalmeritdeficiencies");
  else
    makeNotRequired("avtex_pretechnicalmeritdeficiencies");

  if ($("#avtex_offerorcapabilitiesscore").val() == "1")
    makeRequired("avtex_preofferordeficiencies");
  else
    makeNotRequired("avtex_preofferordeficiencies");

  if ($("#avtex_relevancescore").val() != "" && $("#avtex_technicalmeritscore").val() != "" && $("#avtex_offerorcapabilitiesscore").val() != "") {
    $("#avtex_prescorerecommendation, #avtex_prescorelock input").removeAttr("disabled", "disabled");
  }
  else{
    $("#avtex_prescorerecommendation, #avtex_prescorelock input").attr("disabled", "disabled");
  }
}