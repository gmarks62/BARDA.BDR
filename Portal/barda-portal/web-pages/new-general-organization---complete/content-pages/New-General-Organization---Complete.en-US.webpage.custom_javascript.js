var getUrlParameter = function getUrlParameter(sParam) {
    var sPageURL = window.location.search.substring(1),
        sURLVariables = sPageURL.split('&'),
        sParameterName,
        i;

    for (i = 0; i < sURLVariables.length; i++) {
        sParameterName = sURLVariables[i].split('=');

        if (sParameterName[0] === sParam) {
            return sParameterName[1] === undefined ? true : decodeURIComponent(sParameterName[1]);
        }
    }
};
var accountId = getUrlParameter('id');
var orgName = getUrlParameter('orgName');
$(document).ready(function() {
    $("div").find(".footer_logos").parents('section').hide();

    if(getUrlParameter('windowtype') == "window")
    {
        $(".windowclose").hide();
        $(".windowredirect").show();
        $(".windowredirect").attr('onclick', $(".windowredirect").attr('onclick').replace("{orgid}", getUrlParameter("id")).replace("{orgname}", getUrlParameter("orgName")));
    }


    if(getUrlParameter('type') == "behalfof")
    {
        opener.setBehalfOfOrganization(accountId, orgName, false);
        opener.setOrganization(accountId,orgName, true);
    } 
    else
    {
        if(typeof opener.setBehalfOfOrganization === 'function')
        {
            opener.setBehalfOfOrganization(accountId, orgName, true);
        }
        
        opener.setOrganization(accountId,orgName, false);
    }
        

    //opener.location.reload();

    
  });
