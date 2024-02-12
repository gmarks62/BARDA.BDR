 $(document).ready(function () {
       $("#avtex_name").parents('td').hide();
       markRequiredField("avtex_organization");
          $("#avtex_organization_select").change(onOrganizationChange);
       
 });

  function markRequiredField(fieldName){
         $("#" + fieldName)
          .closest(".control")
          .prev()
          .addClass("required");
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