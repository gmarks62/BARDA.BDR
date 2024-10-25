//Enable and Disable final field.
$(document).ready(function () {
  //If Complete, to submissions page
  if($("#avtex_reviewstatus").val() == "857220001")
    window.location = "/submissions"


  $("#avtex_overallrating").attr("disabled", "disabled")
  toggleRating();

  $("#avtex_alignmentwithrelevantaoistrategy, #avtex_technicalapproach, #avtex_abilitytotransitiontechnologyandexpanduse, #avtex_costpricerealism,#avtex_analysisjustificationoveralltechnicalrati").change(toggleRating)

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
        
  })
})

function toggleRating() {
  if ($("#avtex_alignmentwithrelevantaoistrategy").val() != "" &&
    $("#avtex_technicalapproach").val() != "" &&
    $("#avtex_abilitytotransitiontechnologyandexpanduse").val() != "" &&
    $("#avtex_costpricerealism").val() != "" &&
    $("#avtex_analysisjustificationoveralltechnicalrati").val() != "") {
    $("#avtex_overallrating").removeAttr("disabled")
  }

}