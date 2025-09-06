//Enable and Disable final field.
$(document).ready(function () {
  //If Complete, to submissions page
  if($("#avtex_reviewstatus").val() == "857220001")
    window.location = "/submissions"


  $("#avtex_overallrating").attr("disabled", "disabled")
  toggleRating();

  $("#avtex_alignmentwithrelevantaoistrategy, #avtex_technicalapproach, #avtex_abilitytotransitiontechnologyandexpanduse, #avtex_costpricerealism,#avtex_analysisjustificationoveralltechnicalrati, #avtex_selectagentsinvolved").change(toggleRating)

  $("#avtex_overallrating").change(function(){
      if($(this).val() == "")
      {
        $("#avtex_reviewstatus").val("857220000");
        $("#UpdateButton").val("Save");
      }
      else
      {
        $("#avtex_reviewstatus").val("857220001");
        $("#UpdateButton").val("Submit");
      }
        
  });
  $("#avtex_overallrating").change();

  $("#avtex_selectagentsinvolved, #avtex_nongmowildtypestrainused").change(toggleResearchFields);
  toggleResearchFields();

  setRequiredFieldsAndToggleEnabled();
  $("#avtex_selectagentsinvolved").change(setRequiredFieldsAndToggleEnabled)


})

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

function toggleRating() {
  if ($("#avtex_alignmentwithrelevantaoistrategy").val() != "" &&
    $("#avtex_technicalapproach").val() != "" &&
    $("#avtex_abilitytotransitiontechnologyandexpanduse").val() != "" &&
    $("#avtex_costpricerealism").val() != "" &&
    $("#avtex_analysisjustificationoveralltechnicalrati").val() != "" &&
    $("#avtex_selectagentsinvolved").val() != "") {
    $("#avtex_overallrating").removeAttr("disabled")
  }else{
    $("#avtex_overallrating").attr("disabled", "disabled");
  }

}

function setRequiredFieldsAndToggleEnabled() {
  if($("#avtex_selectagentsinvolved").val() == "1")
  {
    makeRequired("avtex_nongmowildtypestrainused");
  }
  if($("#avtex_nongmowildtypestrainused").val() == "2")
  {
    makeRequired("avtex_nongmowildtypestrainjustification");
  }
}