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
  $("#avtex_postrelevancescore, #avtex_postmeritscore, #avtex_postcapabilityscore, #avtex_postselectagentsinvolved, #avtex_postnongmowildtypestrainused").change(setRequiredFieldsAndToggleEnabled)


  $("#avtex_finalrecommendation, #avtex_postscorelock input").change(EnableDisableFinalFields);
  $("#avtex_finalrecommendationdate_datepicker_description").closest(".control").on( "dp.change", EnableDisableFinalFields);

  $("#avtex_postselectagentsinvolved, #avtex_postnongmowildtypestrainused").change(toggleResearchFieldsPost);
  toggleResearchFieldsPost();
  toggleResearchFieldsPre();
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

  makeNotRequired("avtex_postnongmowildtypestrainused");
  makeNotRequired("avtex_postnongmowildtypestrainjustification");
  
  if($("#avtex_postselectagentsinvolved").val() == "1")
  {
    makeRequired("avtex_postnongmowildtypestrainused");
  }
  if($("#avtex_postnongmowildtypestrainused").val() == "2")
  {
    makeRequired("avtex_postnongmowildtypestrainjustification");
  }

  if ($("#avtex_postrelevancescore").val() != "" && $("#avtex_postmeritscore").val() != "" && $("#avtex_postcapabilityscore").val() != "" && $("#avtex_postselectagentsinvolved").val() != "") {
    $("#avtex_finalrecommendation, #avtex_postscorelock input").removeAttr("disabled", "disabled");
  }
  else{
    $("#avtex_finalrecommendation, #avtex_postscorelock input").attr("disabled", "disabled");
  }
}

function toggleResearchFieldsPost(){

  let geneticallyModifiedTR = $("#avtex_postnongmowildtypestrainused").closest("tr");
  let justificiationTR = $("#avtex_postnongmowildtypestrainjustification").closest("tr");

  geneticallyModifiedTR.hide();
  justificiationTR.hide();
  
  if($("#avtex_postselectagentsinvolved").val() == "1")
  {
         geneticallyModifiedTR.show();
         if($("#avtex_postnongmowildtypestrainused").val() == "2")
        {
          justificiationTR.show();
          makeRequired("avtex_postnongmowildtypestrainjustification");
        }
  }
  
  
}

function toggleResearchFieldsPre(){

  let geneticallyModifiedTR = $("#avtex_nongmowildtypestrainused").closest("tr");
  let justificiationTR = $("#avtex_nongmowildtypestrainjustification").closest("tr");

  geneticallyModifiedTR.hide();
  justificiationTR.hide();
  
  if($("#avtex_selectagentsinvolved").val() == "1")
  {
         geneticallyModifiedTR.show();
  }
  if($("#avtex_nongmowildtypestrainused").val() == "2")
  {
    justificiationTR.show();
    makeRequired("avtex_nongmowildtypestrainjustification");
  }
  
}