//Enable and Disable final field.
$(document).ready(function () {
  //If Complete, to submissions page
  if ($("#avtex_reviewstatus").val() != "1")
    window.location = "/submissions"


  //Remove all options except "Acceptable" and "Unacceptable"
  $("#avtex_prescorerecommendation option").each(function () {
    if ($(this).val() != '857220002' && $(this).val() != '857220003' && $(this).val() != '') {
      $(this).remove();
    }
  });

  //Disable final fields by default
  $("#avtex_initialrecommendationdate_datepicker_description").attr("style", "pointer-events: none;  background-color: #f0f0f0;");;
  $(".icon-calendar").parent().hide();
  $("#avtex_prescorerecommendation, #avtex_prescorelock input").attr("disabled", "disabled");

  setRequiredFieldsAndToggleEnabled();
  $("#avtex_relevancescore, #avtex_technicalmeritscore, #avtex_offerorcapabilitiesscore, #avtex_selectagentsinvolved").change(setRequiredFieldsAndToggleEnabled)


  $("#avtex_finalrecommendation, #avtex_prescorelock input").change(EnableDisableFinalFields);

  $("#avtex_initialrecommendationdate_datepicker_description").closest(".control").on( "dp.change", EnableDisableFinalFields);

  $("#avtex_selectagentsinvolved, #avtex_nongmowildtypestrainused").change(toggleResearchFields);
  toggleResearchFields();
})

function EnableDisableFinalFields(){
  if ($("#avtex_prescorerecommendation").val() != "" && $("#avtex_prescorelock input:checked").val() == "1")
  {
    $("#avtex_reviewstatus").val("2");
    $("#avtex_initialrecommendationdate_datepicker_description").val(new Date().toLocaleDateString()); 
    $("#avtex_initialrecommendationdate").val(getTodayDate()); 
    $("#UpdateButton").val("Submit");
  }
  else
  {
    $("#avtex_reviewstatus").val("1");
    $("#avtex_initialrecommendationdate_datepicker_description").val("");
    $("#avtex_initialrecommendationdate").val(""); 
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

  makeNotRequired("avtex_nongmowildtypestrainused");
  makeNotRequired("avtex_nongmowildtypestrainjustification");
  
  if($("#avtex_selectagentsinvolved").val() == "1")
  {
    makeRequired("avtex_nongmowildtypestrainused");
  }
  if($("#avtex_nongmowildtypestrainused").val() == "2")
  {
    makeRequired("avtex_nongmowildtypestrainjustification");
  }

  if ($("#avtex_relevancescore").val() != "" && $("#avtex_technicalmeritscore").val() != "" && $("#avtex_offerorcapabilitiesscore").val() != "" && $("#avtex_selectagentsinvolved").val() != "") {
    $("#avtex_prescorerecommendation, #avtex_prescorelock input").removeAttr("disabled", "disabled");
  }
  else{
    $("#avtex_prescorerecommendation, #avtex_prescorelock input").attr("disabled", "disabled");
  }
}

function toggleResearchFields(){

  let geneticallyModifiedTR = $("#avtex_nongmowildtypestrainused").closest("tr");
  let justificiationTR = $("#avtex_nongmowildtypestrainjustification").closest("tr");

  geneticallyModifiedTR.hide();
  justificiationTR.hide();
  
  if($("#avtex_selectagentsinvolved").val() == "1")
  {
         geneticallyModifiedTR.show();
         if($("#avtex_nongmowildtypestrainused").val() == "2")
        {
          justificiationTR.show();
          makeRequired("avtex_nongmowildtypestrainjustification");
        }
  }
  
  
}