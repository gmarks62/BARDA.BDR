 $(document).ready(function () {
       $("#avtex_name").parents('td').hide();
       markRequiredField("avtex_organization");
         $("#avtex_organization").after("<div id='link_findorg' ><a href='#' onclick='findOrg();' >Find Organization</a></div>");
      $("#avtex_organization").change(onOrganizationChange);
        var worklocation = localStorage.getItem('worklocation'); 
if (worklocation != null && worklocation.length > 10 ) {
  $("#avtex_organization option[value='"+worklocation+"']").attr("selected", true);
  onOrganizationChange();
   localStorage.removeItem('worklocation');
    }
 });

  function findOrg(){
    
         //var id = top.window.location.sear"ch.replace('?id=','');
         var id = top.window.location.search.split('&')[1].replace('REC=','');
         var url = top.window.location.protocol + "//" + top.window.location.host + "/get-started-new?id="+id+"&worklocation=1";
        top.window.location.href  = url;
 }

function onOrganizationChange(){
 var orgId = $("#avtex_organization").val();
 if (orgId != "") {
    $("#avtex_name").val($("#avtex_organization option:selected" ).text());
     var url = window.location.protocol+"//"+window.location.hostname +"/getOrgById?id="+orgId;
    console.log(url);
    $.get(url,   function(data) {
         console.log(data);
   var org = JSON.parse(data.trim());
   if (org.length > 0){
   $("#avtex_sitestreet1").val(org[0].street1);
   $("#avtex_sitestreet2").val(org[0].street2);
   $("#avtex_sitecity").val(org[0].city);
   $("#avtex_sitestateprovince").val(org[0].state);
   $("#avtex_sitezippostalcode").val(org[0].zip);
   $("#avtex_sitephonenumber").val(org[0].phonenumber);
   $("#avtex_sitecountry").val(org[0].country);
   }
   
     })
     .done(function() {
      // alert( "second success" );
     })
     .fail(function() {
       alert( "error" );
     })
 }
 else{
     $("#avtex_name").val('');
     $("#avtex_sitestreet1").val('');
   $("#avtex_sitestreet2").val('');
   $("#avtex_sitecity").val('');
   $("#avtex_sitestateprovince").val('');
   $("#avtex_sitezippostalcode").val('');
   $("#avtex_sitephonenumber").val('');
   $("#avtex_sitecountry").val('');
 }
}

function markRequiredField(fieldName){
         $("#" + fieldName)
          .closest(".control")
          .prev()
          .addClass("required");
}