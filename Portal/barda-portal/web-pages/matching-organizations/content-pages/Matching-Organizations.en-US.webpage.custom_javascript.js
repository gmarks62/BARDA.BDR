$(document).ready(function(){
 search();
    });

function getEmailDomainSearchURL(){
    if (window.location.host.indexOf("dev") > -1){
      return "https://prod-17.usgovtexas.logic.azure.us:443/workflows/adecd35b7c7b4a7b9ad223a55eca43af/triggers/manual/paths/invoke?api-version=2016-06-01&sp=%2Ftriggers%2Fmanual%2Frun&sv=1.0&sig=jHzcqF3eoX6HziipfvOaYiyBsC14GiOi3s48di6HYl0";
}
else if (window.location.host.indexOf("test") > -1){
  return "https://prod-29.usgovtexas.logic.azure.us:443/workflows/ddc7bb029215406d9dc3cbfe2121fd94/triggers/manual/paths/invoke?api-version=2016-06-01&sp=%2Ftriggers%2Fmanual%2Frun&sv=1.0&sig=UZ0gV0r8cOQ3he8G3GJvmAhDvqkcfAH74T04L6VEjPQ";
}
else if (window.location.host.indexOf("training") > -1){
 return "https://prod-23.usgovtexas.logic.azure.us:443/workflows/b2767fe850b34d6c8476c6490afebdad/triggers/manual/paths/invoke?api-version=2016-06-01&sp=%2Ftriggers%2Fmanual%2Frun&sv=1.0&sig=ApQgclkHNHwZ3s8HNrOErJF2ZhaB5cREnm9sRP_kl9s";
 }
}


function search(){
   
    var email = '{{user.emailaddress1}}';
    var userEmailDomain = email.substr(email.indexOf('@'),email.length-1);
    var url = getEmailDomainSearchURL();
    var dataRequest = {
        emailDomain: userEmailDomain
    };

     $.ajax({
        type: "POST",
        contentType: "application/json; charset=utf-8",
        datatype: "json",
        url: url,
        data: JSON.stringify(dataRequest),
        beforeSend: function (XMLHttpRequest) {
            XMLHttpRequest.setRequestHeader("Accept", "application/json");
        },
        async: false,
        success: function (data, textStatus, xhr) {
       
               if (data.length > 0){
                $("#tbResult tbody tr").remove(); 
                    addRow(data);
                   $('.view-empty').hide();
                    $('.view-grid').show();
               }
            else {
                $('.view-empty').show();
                $('.view-grid').hide();
            }
        },
        error: function (data, textStatus, xhr) {
        alert(textStatus);
        }
    }).done(function() {
       });
}

function viewOrgDetails(orgId) {
	//Code adapted from entityGrid.prototype.addDetailsActionLinkClickEventHandlers in \js\entity-grid.js.

	//Setup the record and entity form you want to display
	var portalId = "00000000-0000-0000-0000-000000000000";
	var recordId = orgId;//"b0bfb649-12b0-ea11-8b71-0003ff0032c3";
	var entityFormId = "ab76e3dc-19b0-ea11-a812-001dd8018866";

	//Form the URL to the service
	var url = "/_portal/modal-form-template-path/" + portalId + "?id=" + recordId + "&entityformid=" + entityFormId;

	//This ID needs to match the ID of the modal section element.
	var $modal = $("#orgModalDialog");

	//Retrieve the iframe of the modal and set it load the service
	var $iFrame = $modal.find("iframe");

	$iFrame.attr("src", url);

	//Hook in handler to hide loader image when done loading
	$iFrame.on("load", function () {
		$modal.find(".form-loading").hide();
		$modal.find("iframe").contents().find("#EntityFormControl").show();
	});

	//Show the loader image at start
	$modal.find(".form-loading").show();
	$modal.find("iframe").contents().find("#EntityFormControl").hide();

	$modal.on('show.bs.modal', function () {
		$modal.attr("aria-hidden", "false");
	});

	$modal.off("hidden.bs.modal.entitygrid").on("hidden.bs.modal.entitygrid", function () {
		$modal.attr("aria-hidden", "true");
	});

	$modal.modal();
}

function addRow(dataVal){
    var submissionId = null;
    var accountid = '0';  
      var contactId = '{{user.contactid}}';
    for(var i=0;i<dataVal.length;i++){
    if (dataVal[i]._avtex_organization_value != accountid){
      accountid = dataVal[i]._avtex_organization_value;
         var name = dataVal[i].avtex_Organization.name == null? "":dataVal[i].avtex_Organization.name;
    var city = dataVal[i].avtex_Organization.address1_city == null? "":dataVal[i].avtex_Organization.address1_city;
     var state = dataVal[i].avtex_Organization.address1_stateorprovince == null? "":dataVal[i].avtex_Organization.address1_stateorprovince;
    var phone = dataVal[i].avtex_Organization.telephone1 == null? "":dataVal[i].avtex_Organization.telephone1;

    var row = "<tr><td><a href=\"..\#&id="+ submissionId+"\" onclick=\"viewOrgDetails('"+accountid+"');\" class='details-link launch-modal' data-toggle='tooltip' title='View details' data-entityformid='ab76e3dc-19b0-ea11-a812-001dd8018866'>" + name + "</a></td><td>"+phone+"</td><td>"+city+"</td><td>"+state+"</td></tr>";
            $("#tbResult tbody").append(row);
            document.getElementsByClassName("details-link launch-modal")[i].addEventListener("click", function(event){
  event.preventDefault()
});
       
    }
    }
}