var organizationId = getUrlParameter('org');
/*var id = getUrlParameter('id');
if (id == "matchingorg"){
    window.location.href = '../manage-my-orgs';
}*/
$(document).ready(function () {

<<<<<<< HEAD
  if ($("#avtex_organization option").length ==2 ){ //the first one is blank
  $("#avtex_organization option")[1].selected = true;
  }
  else {
      if (organizationId != null){
            $("#avtex_organization option[value='"+organizationId+"']").attr("selected", true);
      }
  }
 $("#avtex_organization").change(onOrganizationChange);
  onOrganizationChange();
});

 $("#WebResource_NewSubmissionOptions").load(function(){
      var webresource = document.getElementById("WebResource_NewSubmissionOptions").contentDocument;
      resizeIframe(this);
var findOrgButton = webresource.getElementsByClassName('find-organization')[0];
var createOrgButton = webresource.getElementsByClassName('create-organization')[0];
findOrgButton.onclick = function(e) {e.preventDefault(); 
window.location.href = '../get-started-new';
return false; }; 
/*createOrgButton.onclick = function(e) {e.preventDefault(); 
window.location.href = '../new-organization';
return false; }; */
   });
=======
    if ($("#avtex_organization option").length == 2) { //the first one is blank
        $("#avtex_organization option")[1].selected = true;
    }
    else {
        if (organizationId != null) {
            $("#avtex_organization option[value='" + organizationId + "']").attr("selected", true);
        }
    }
    $("#avtex_organization").change(onOrganizationChange);
    onOrganizationChange();

    $("#WebResource_NewSubmissionOptions").load(function () {
        var webresource = document.getElementById("WebResource_NewSubmissionOptions").contentDocument;
        resizeIframe(this);
		var getHelpButton = webresource.getElementsByClassName('get-help')[0];
        var findOrgButton = webresource.getElementsByClassName('find-organization')[0];
        var createOrgButton = webresource.getElementsByClassName('create-organization')[0];
        findOrgButton.onclick = function (e) {
            e.preventDefault();
            window.location.href = '../get-started-new/?source=' + document.location.pathname;
            return false;
        };
		getHelpButton.onclick = function (e) {
            e.preventDefault();
			$('<a href="/resources" target="blank"></a>')[0].click(); 
            return false;
        };
    });
	
	makeRequired("avtex_firstname");
	makeRequired("avtex_lastname");
	makeRequired("avtex_emailaddress");
    makeRequired("avtex_telephone1");
	makeRequired("avtex_uscitizenship");
	makeRequired("avtex_organization");
	
	markRequiredField("avtex_firstname");
	markRequiredField("avtex_lastname");
	markRequiredField("avtex_emailaddress");
    markRequiredField("avtex_telephone1");
	markRequiredField("avtex_uscitizenship");
	markRequiredField("avtex_organization");
	
	contact_setFieldsOnChange();
	
	
});

function contact_setFieldsOnChange() {
    $("#avtex_referralsource_driveaccelerator_label").hide();
    $("#avtex_referralsource_scientificconferencetext_label").hide();
    $("#avtex_referralsource_scientificpublicationtext_label").hide();
    $("#avtex_referralsource_driveaccelerator_selected").change(onDriveAcceleratorOnChange);
    onDriveAcceleratorOnChange();
    $("#avtex_referralsource_scientificconference").change(onScientificConferenceOnChange);
    onScientificConferenceOnChange();
    $("#avtex_referralsource_scientificpublication").change(onScientificPublicationOnChange);
    onScientificPublicationOnChange();
    $("#avtex_contacttype").change(contactTypeOnChange);
    contactTypeOnChange();

    $("#avtex_referralsource_label").attr("class", "custom-section");
    $('table[data-name="referral"]').attr("style", "margin-left:30px");
    $("#avtex_referralsource").hide();
    $("input[id*='avtex_referralsource_']").change(setReferralSouce);
}

function setReferralSouce() {

    if ($("input[id*='avtex_referralsource_']").is(":checked")) {
        $("#avtex_referralsource").val('OK');

    }
    else {
        $("#avtex_referralsource").val('');
    }
}

function onDriveAcceleratorOnChange() {
    if ($('#avtex_referralsource_driveaccelerator_selected').is(":checked")) {
        $("#avtex_accelerators").parents('td').show();
        markRequiredField("avtex_accelerators");
    }
    else {
        $("#avtex_accelerators").parents('td').hide();
        markNotRequiredField("avtex_accelerators");
    }
}

function onScientificConferenceOnChange() {
    if ($('#avtex_referralsource_scientificconference').is(":checked")) {
        $("#avtex_referralsource_scientificconferencetext").parents('td').show();
        markRequiredField("avtex_referralsource_scientificconferencetext");
    }
    else {
        $("#avtex_referralsource_scientificconferencetext").parents('td').hide();
        markNotRequiredField("avtex_referralsource_scientificconferencetext");
    }
}

function onScientificPublicationOnChange() {
    if ($('#avtex_referralsource_scientificpublication').is(":checked")) {
        $("#avtex_referralsource_scientificpublicationtext").parents('td').show();
        markRequiredField("avtex_referralsource_scientificpublicationtext");
    }
    else {
        $("#avtex_referralsource_scientificpublicationtext").parents('td').hide();
        markNotRequiredField("avtex_referralsource_scientificpublicationtext");
    }
}

function contactTypeOnChange() {
    if ($('#avtex_contacttype').val() == "a67800be-dc5b-e911-a96e-001dd80081ad") {
        $("#avtex_contacttypenote").parents('td').show();
        markRequiredField("avtex_contacttypenote");
    }
    else {
        $("#avtex_contacttypenote").parents('td').hide();
        markNotRequiredField("avtex_contacttypenote");
    }
}


>>>>>>> 198546576b577c510e5687e7f0ec11d07d5d4b43
function resizeIframe(obj) {
   obj.style.height = obj.contentWindow.document.documentElement.scrollHeight+50 + 'px';
 }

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

function onOrganizationChange(){
var orgId = $("#avtex_organization").val();
if (orgId != "") {
var url = window.location.protocol+"//"+window.location.hostname +"/getOrgById?id="+orgId;
console.log(orgId);
console.log(url);
  $.get(url,   function(data) { 
   
  var orgs = JSON.parse(data.trim());
if (orgs.length > 0){
   $("#avtex_organizationwebsite").val(orgs[0].websiteurl);
}
    });
 }
}

// Step Loading Functions 
function step1Load() {
   $('#avtex_currentstep').val('1');
   saveForm();
}

function step2Load() {
   $('#avtex_currentstep').val('2');
   saveForm();
}

function step3Load() {
   $('#avtex_currentstep').val('3');
   saveForm();
}

function step4Load() {
   $('#avtex_currentstep').val('4');
   saveForm();
}

function step5Load() {
   $('#avtex_currentstep').val('5');
   saveForm();
}

function step6Load() {
   $('#avtex_currentstep').val('6');
   saveForm();
}

function step7Load() {
   $('#avtex_currentstep').val('7');
   saveForm();
}

function step8Load() {
   $('#avtex_currentstep').val('8');
   saveForm();
}

function step9Load() {
   $('#avtex_currentstep').val('9');
   saveForm();
}

function saveForm() {
<<<<<<< HEAD
   $('#InsertButton').click();
=======
    $('#InsertButton').click();
}

function makeRequired(fieldName) {
    try {
        if ($("#" + fieldName) != undefined && $("#" + fieldName).length > 0) {
            $("#" + fieldName).prop("required", true);
            /*  $("#" + fieldName)
                .closest(".control")
                .prev()
                .addClass("required");*/
            var label = $("#" + fieldName + "_label").html();
            label = label.replace("*", "");
            // Create new validator
            var Requiredvalidator = document.createElement("span");
            Requiredvalidator.style.display = "none";
            Requiredvalidator.id = "RequiredFieldValidator" + fieldName;// + "Validator";
            Requiredvalidator.controltovalidate = fieldName;
            Requiredvalidator.errormessage =
                "<a href='#" +
                fieldName +
                "_label'>" + label +
                " is a required field.</a>";
            Requiredvalidator.initialvalue = "";
            Requiredvalidator.evaluationfunction = function () {
                var value = $("#" + fieldName).val();
                if (fieldName == "avtex_registeredsam") {
                    if ($("#avtex_registeredsam input[type='radio']:checked").val() == "1") {
                        $("#" + fieldName + "_label").removeClass("required-error");
                        return true;
                    }
                    else {
                        $("#" + fieldName + "_label").addClass("required-error");
                        return false;
                    }
                }
                else {
                    if (value == null || value == "") {
                        $("#" + fieldName + "_label").addClass("required-error");
                        return false;
                    } else {
                        $("#" + fieldName + "_label").removeClass("required-error");
                        return true;
                    }
                }
            };

            //Add the new validator to the page validators array:
            Page_Validators.push(Requiredvalidator);
        }
    } catch (error) {
        errorHandler(error);
    }
}

function markRequiredField(fieldName) {
    $("#" + fieldName)
        .closest(".control")
        .prev()
        .addClass("required");
}

function markNotRequiredField(fieldName) {
    $("#" + fieldName)
        .closest(".control")
        .prevAll("info")
        .removeClass("required");
>>>>>>> 198546576b577c510e5687e7f0ec11d07d5d4b43
}