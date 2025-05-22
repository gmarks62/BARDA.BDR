$(document).ready(function () {
  toggleResearchFields();

})

function toggleResearchFields(){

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
  }
  
}