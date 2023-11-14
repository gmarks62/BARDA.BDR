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

    //if(getUrlParameter('type') == "about")
    //    opener.setOrganization(accountId,orgName);
    //else
    //    opener.setBehalfOfOrganization(accountId, orgName);

    opener.location.reload();
  });
