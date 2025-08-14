//Enable and Disable final field.
$(document).ready(function () {
  //If Complete, to submissions page
  if($("#avtex_reviewstatus").val() == "857220001")
    window.location = "/submissions"


  $("#avtex_intereststatus").attr("disabled", "disabled")
  toggleInterestField();

  $("#avtex_alignswiththerelevantaoiprogramstrategy, #avtex_likelyenhancetheoverallaoiportfolio, #avtex_technicalapproachisclear, #avtex_includestechnicalriskversusreward,#avtex_includesstrongsupportingdata, #avtex_costisrealisticandappropriate").change(toggleInterestField)

  $("#avtex_intereststatus").change(function(){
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
})

function toggleInterestField() {
  if ($("#avtex_alignswiththerelevantaoiprogramstrategy").val() != "" &&
    $("#avtex_likelyenhancetheoverallaoiportfolio").val() != "" &&
    $("#avtex_technicalapproachisclear").val() != "" &&
    $("#avtex_includestechnicalriskversusreward").val() != "" &&
    $("#avtex_includesstrongsupportingdata").val() != "" &&
    $("#avtex_costisrealisticandappropriate").val() != "") {
    $("#avtex_intereststatus").removeAttr("disabled")
  }

}