$(document).ready(function () {
    setTimeout(function () {
        setAddOrgLink();
        //$("#avtex_organization_select").change(onOrganizationChange);
    }, 400)

    var orgId = getUrlParameter('organizationid');
    var orgName = getUrlParameter('organizationname');

    if(orgId != undefined && orgName != undefined)
    {
        setOrganization(orgId, orgName);
    }

});

function setAddOrgLink() {
    $("#link_findorg").remove();

    var sType = "EZ-BAA";
    if(window.opener.$("#avtex_proposaltype").val() == "857220005" || window.opener.$("#avtex_proposaltype").val() == "857220004")
    {
        sType = "BAA";
    }

    $("#parentcustomerid_select").after("<div id='link_findorg' ><a href=\"#\" onclick=\"window.open('/new-org?stype=" + sType +"&rtype=Submitter&windowtype=window','popup','width=1600,height=1480'); return false;\">Add Organization</a></div>");

}

function setOrganization(id, name) {
    if (name != null) {
        $("#parentcustomerid_name").attr("value", name);
    }
    if (id != null) {
        $('#parentcustomerid_select').append($('<option>', {
            value: id,
            text: name
        }));
        $("#parentcustomerid_select").val(id);
        $("#parentcustomerid").attr("value", id);
        setTimeout(function(){
            $("#parentcustomerid").attr("value", id);
        }, 500);
        

    }
    $("#parentcustomerid_entityname").attr("value", "account");
}
