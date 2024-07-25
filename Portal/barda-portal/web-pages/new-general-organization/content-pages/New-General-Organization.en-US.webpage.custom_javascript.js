$(document).ready(function() {
   $("div").find(".footer_logos").parents('section').hide();
   $("table[data-name='org_metadata']").closest("fieldset").hide() 

    let stype = getUrlParameter("stype");
    if(stype != "")
    {
        $('#avtex_contact2orgsubmissiontypeid option').filter(function() {
            return $(this).text() === stype ;
        }).prop('selected', true)
    }

    let rtype = getUrlParameter("rtype");
    if(stype != "")
    {
        $('#avtex_relationshiptypeid option').filter(function() {
            return $(this).text() === rtype ;
        }).prop('selected', true)
    }
    
});

function getUrlParameter(sParam) {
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
}