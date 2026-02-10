//Conditional Required Fields
var onBehalfOfRequiredFields = [
  "avtex_onbehalfoforganization",
  "avtex_onbehalfof_firstname",
  "avtex_onbehalfof_lastname",
  "avtex_onbehalfof_email",
  "avtex_onbehalfof_is_uscitizen"  
];

$(document).ready(function () {
  about_SetFieldsOnChange();
  //Add Organization Link
   $('#avtex_organization').parents('.control').after("<a href='#' id='new_org_link' target='popup' onclick=\"window.open('../../new-org?type=about&stype=TechWatch&rtype=Submitter','popup','width=1600,height=1480'); return false;\">Add Organization</a>");
   $('#avtex_onbehalfoforganization').parents('.control').after("<a href='#' id='new_org_link2' target='popup' onclick=\"window.open('../../new-org?type=behalfof&stype=TechWatch&rtype=Technical PoC','popup','width=1600,height=1480'); return false;\">Add Organization</a>");
    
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