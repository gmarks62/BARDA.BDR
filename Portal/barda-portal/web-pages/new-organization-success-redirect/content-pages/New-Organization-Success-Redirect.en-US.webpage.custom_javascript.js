 $(document).ready(function () {  

 var recid = getUrlParameter('id'); 
 var organizationId = getUrlParameter('org');
var subcontractor = getUrlParameter('subcontractor');
var worklocation = getUrlParameter('worklocation');
    var m1 = Math.random();
    var m2 = Math.random();
    var m3 = Math.random();
    var m4 = Math.random();
    var ids = btoa(m1) + btoa(m2) + btoa(m3) + btoa(m4);

    
        if (organizationId != "" && subcontractor != undefined) {
            localStorage.setItem("subcontractorOrg", organizationId);
        }
        if (organizationId != "" && worklocation != undefined) {
            localStorage.setItem("worklocation", organizationId);
        }
        
    
    var query = '?id=' + btoa(ids) + "&rec=" + recid;
            window.location.replace("https://" + window.location.hostname + "/full-proposal?" + query);//rec="+'{{request.params.rec}}');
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