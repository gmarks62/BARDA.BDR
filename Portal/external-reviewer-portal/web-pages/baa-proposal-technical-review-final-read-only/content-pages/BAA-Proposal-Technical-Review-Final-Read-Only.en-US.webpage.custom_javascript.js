$(document).ready(function () {
  toggleResearchFieldsPre();
  toggleResearchFieldsPost();

})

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
  }
  if($("#avtex_postnongmowildtypestrainused").val() == "2")
  {
    justificiationTR.show();
  }
  
}