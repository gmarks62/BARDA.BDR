//Conditional Required Fields
var onBehalfOfRequiredFields = [
  "avtex_onbehalfof_organizationname",
  "avtex_onbehalfof_firstname",
  "avtex_onbehalfof_lastname",
  "avtex_onbehalfof_email",
  "avtex_onbehalfof_is_uscitizen"  
];

$(document).ready(function () {
  about_SetFieldsOnChange();
  //Add Organization Link
   $('#avtex_organization').parents('.input-group').after("<a href='#' id='new_org_link' target='popup' onclick=\"window.open('../new-techwatch-org','popup','width=1600,height=1480'); return false;\">Add Organization</a>");
    
  if($("#avtex_organization").val() != '')
  {
        setCookie('tw_organization_id', $("#avtex_organization").val(), 10);
  }

  $("#avtex_organization").change(
    function(){ 
      setCookie('tw_organization_id', $(this).val(), 10);
      }
  )

});
