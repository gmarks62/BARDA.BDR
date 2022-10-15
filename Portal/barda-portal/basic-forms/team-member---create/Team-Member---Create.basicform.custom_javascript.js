$( document ).ready(function() {
   $("#avtex_portalsubmission").parents('td').hide();
  var id =  window.parent.$("#submission-id").text();
    var name =  window.parent.$("#avtex_name").val();
  if (id != ""){
         $("#avtex_portalsubmission_name").attr("value",name);
  $("#avtex_portalsubmission").attr("value",id);
  $("#avtex_portalsubmission_entityname").attr("value","contact");
  }
});
