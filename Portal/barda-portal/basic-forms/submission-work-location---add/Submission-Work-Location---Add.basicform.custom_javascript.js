 $(document).ready(function () {
       $("#avtex_name").parents('td').hide();
       markRequiredField("avtex_organization");
         $("#avtex_organization_select").after("<div id='link_findorg' ><a href='#' onclick='findOrg();' >Find Organization</a></div>");
      $("#avtex_organization_select").change(onOrganizationChange);
        var worklocation = localStorage.getItem('worklocation'); 
if (worklocation != null && worklocation.length > 10 ) {
  $("#avtex_organization_select option[value='"+worklocation+"']").attr("selected", true);
  $("#avtex_organization_select").change();
  onOrganizationChange();
   localStorage.removeItem('worklocation');
    }
 });

  function findOrg(){
    
         //var id = top.window.location.sear"ch.replace('?id=','');
         var id = getUrlParameter('REC');
         var url = window.top.location.protocol + "//" + window.top.location.host + "/get-started-new?id="+id+"&worklocation=1&source=" + window.top.location.pathname;
        window.top.location.href  = url;
 }

 function getUrlParameter(sParam) {
        var sPageURL = window.top.location.search.substring(1), sURLVariables = sPageURL.split('&'), sParameterName, i;

        for (i = 0; i < sURLVariables.length; i++) {
            sParameterName = sURLVariables[i].split('=');

            if (sParameterName[0] === sParam) {
                return sParameterName[1] === undefined ? true : decodeURIComponent(sParameterName[1]);
            }
        }
    }

function onOrganizationChange(){
 var orgId = $("#avtex_organization_select").val();
 if (orgId != "") {
    $("#avtex_name").val($("#avtex_organization_select option:selected" ).text());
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