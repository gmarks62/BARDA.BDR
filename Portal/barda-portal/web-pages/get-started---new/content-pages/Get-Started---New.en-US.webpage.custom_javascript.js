$(document).ready(function(){
  $('.btn-entitylist-filter-submit').attr('disabled','disabled');
});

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

var source = getUrlParameter('source');
var submissionId = getUrlParameter('id');
var subcontractor = getUrlParameter('subcontractor');
var worklocation = getUrlParameter('worklocation');
var myorg = getUrlParameter('myorg');
if (myorg != undefined){
    $("#myorg").text('1');
}
//$('.new-organization-button').attr('href', '/new-organization/?id=' + submissionId+"&cage="+$("input[name='1']").val()+"&duns="+$("input[name='0']").val());

function search(){
 
    if (submissionId != undefined) {
     if (subcontractor!= undefined){
          $('.new-organization-button').attr('href', '/new-organization-submission/?id=' + submissionId+"&subcontractor=1&cage="+$("input[name='1']").val()+"&duns="+$("input[name='0']").val() + "&source=" + source);
     }
     else if (worklocation!= undefined){
          $('.new-organization-button').attr('href', '/new-organization-submission/?id=' + submissionId+"&worklocation=1&cage="+$("input[name='1']").val()+"&duns="+$("input[name='0']").val() + "&source=" + source);
     }
     else {
          $('.new-organization-button').attr('href', '/new-organization-submission/?id=' + submissionId+"&cage="+$("input[name='1']").val()+"&duns="+$("input[name='0']").val() + "&source=" + source);    
     }
    }
    else{ 
        $('.new-organization-button').attr('href', '/new-organization/?cage='+$("input[name='1']").val()+"&duns="+$("input[name='0']").val() + "&source=" + source);
    }
    var url = getOrgSearchURL();
    var duns = $("input[name='0']").val();
    var cage = $("input[name='1']").val();
    var samuei = $("input[name='2']").val();
    var filter = "";
//debugger;
    if(samuei){
      filter = "avtex_samueiuniqueentityidentifier eq '" + samuei + "' ";
    }
    if(filter && duns){
     filter = filter + " or avtex_duns eq '" + duns + "' ";
    }
    else{
     if(duns){
      filter = "avtex_duns eq '" + duns + "' ";
     }
    }
    if (filter && cage){
     filter = filter + " or avtex_cage eq '" + cage + "' ";
    }
    else{
     if(cage){
      filter = "avtex_cage eq '" + cage + "' ";
     }
    }
    

    var dataRequest = {
        DUNS: $("input[name='0']").val(),
        CAGE: $("input[name='1']").val(),        
        QUERY: filter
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
                   // $("#link").hide();
               }
            else {
                $('.view-empty').show();
                $('.view-grid').hide();
               // $("#link").show();
            }
        },
        error: function (data, textStatus, xhr) {
alert(textStatus);
        }
    }).done(function() {
       });
}

function getOrgSearchURL(){
   return '{{ settings["FLOW/PortalSearchOrganizationByDUNSandCAGE"]}}';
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
    for(var i=0;i<dataVal.length;i++){
    var accountid = dataVal[i].accountid;
    var name = dataVal[i].name == null? "":dataVal[i].name;
    var city = dataVal[i].address1_city == null? "":dataVal[i].address1_city;
    var phone = dataVal[i].telephone1 == null? "":dataVal[i].telephone1;
    var contactObj = dataVal[i].primarycontactid;
    var contactName = "";
    var email = "";
    if (contactObj != null){
         contactName = contactObj.fullname;
         email = contactObj.emailaddress1 === null? "":contactObj.emailaddress1;
    }
    var row = "<tr><td><a href=\"..\#&id="+ submissionId+"\" onclick=\"viewOrgDetails('"+accountid+"');\" class='details-link launch-modal' data-toggle='tooltip' title='View details' data-entityformid='ab76e3dc-19b0-ea11-a812-001dd8018866'>" + name + "</a></td><td>"+phone+"</td><td>"+city+"</td><td>"+contactName+"</td><td>"+email+"</td></tr>";
            $("#tbResult tbody").append(row);
            document.getElementsByClassName("details-link launch-modal")[i].addEventListener("click", function(event){
  event.preventDefault()
});
    }

    
}
/*
$("input[name='0']").on("keypress keyup blur",function (event) {    
   $(this).val($(this).val().replace(/[^\d].+/, ""));
    if ((event.which < 48 || event.which > 57)) {
        event.preventDefault();
    }
});

$("input[name='1']").on('input', function() {
  var c = this.selectionStart,
      r = /[^a-z0-9]/gi,
      v = $(this).val();
  if(r.test(v)) {
    $(this).val(v.replace(r, ''));
    c--;
  }
  this.setSelectionRange(c, c);
});*/

/*$("input").change(function(){
$('input').each(function() {
        if(!$(this).val()){
          $('.btn-entitylist-filter-submit').attr('disabled','disabled');
       
    }else{
       $('.btn-entitylist-filter-submit').removeAttr('disabled');
    }
});
});*/

//$("input[id*='textfilter_']").change(function(){
$("input[id*='textfilter_']").keyup(function(){
$("input[id*='textfilter_']").each(function() {

        if($(this).val() != ""){
          $('.btn-entitylist-filter-submit').removeAttr('disabled');
       
    }else if ($("input[id*='textfilter_0']").val() == "" && $("input[id*='textfilter_1']").val() == "" && $("input[id*='textfilter_2']").val() == ""){
       $('.btn-entitylist-filter-submit').attr('disabled','disabled');
    
    }
});
});



  




