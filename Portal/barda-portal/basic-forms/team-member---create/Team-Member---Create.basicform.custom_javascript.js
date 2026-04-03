$( document ).ready(function() {
    $("#avtex_portalsubmission").parents('td').hide();
   var id =  window.parent.$("#submission-id").text();
     var name =  window.parent.$("#avtex_name").val();
   if (id != ""){
          $("#avtex_portalsubmission_name").attr("value",name);
   $("#avtex_portalsubmission").attr("value",id);
   $("#avtex_portalsubmission_entityname").attr("value","contact");
   }

   setTimeout(function(){
        setAddOrgLink();
    }, 400)

 
   makeNotRequired("av_firstname");
     makeRequired("av_firstname");
     markRequiredField("av_firstname");
 
     makeNotRequired("av_lastname");
     makeRequired("av_lastname");
     markRequiredField("av_lastname");
 
     makeNotRequired("avtex_name");
     makeRequired("avtex_name");
     markRequiredField("avtex_name");

     makeNotRequired("avtex_organizationid");
     makeRequired("avtex_organizationid");
     markRequiredField("avtex_organizationid");
 });

 function setAddOrgLink(){
    $("#link_findorg").remove();

    let relationshipType = "Submission Subcontractor";
    if($( "#avtex_primesub option:selected" ).text() == "Prime")
        relationshipType = "Submission Prime";

    var sType = "EZ-BAA";
    if(window.parent.$("#avtex_proposaltype").val() == "857220005" || window.parent.$("#avtex_proposaltype").val() == "857220004")
    {
        sType = "BAA";
    }

    $("#avtex_organizationid_select").after("<div id='link_findorg' ><a href=\"#\" onclick=\"window.open('/new-org?stype=" + sType + "&rtype=Submitter','popup','width=1600,height=1480'); return false;\">Add Organization</a></div>");

}

function setOrganization(id, name) {
    if (name != null){
        $("#avtex_organizationid_name").attr("value", name);
    }
    if (id != null){
        $('#avtex_organizationid_select').append($('<option>', {
                value: id,
                text: name
            }));
        $("#avtex_organizationid_select").val(id);
        $("#avtex_organizationid").val(id);
       
    }
    $("#avtex_organizationid_entityname").attr("value", "account");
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
 
 {% include "BasicForms-RequiredField-Functions" %}
 