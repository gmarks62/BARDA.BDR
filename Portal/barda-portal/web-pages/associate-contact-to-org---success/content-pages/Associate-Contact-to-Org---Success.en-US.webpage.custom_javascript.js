/*var getUrlParameter = function getUrlParameter(sParam) {
    var sPageURL = window.top.location.search.substring(1),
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
   
var submissionId = getUrlParameter('id');
var orgId = window.parent.document.getElementById("EntityFormControl_EntityFormView_EntityID").value;
if (submissionId != null){
window.top.location.href = "/../submission/?id="+submissionId+"&org="+orgId;
}
else {
    window.top.location.href = "/../new-submission/";
}*/


