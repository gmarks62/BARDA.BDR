var organizationId = getUrlParameter('org');
/*var id = getUrlParameter('id');
if (id == "matchingorg"){
    window.location.href = '../manage-my-orgs';
}*/
$(document).ready(function () {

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

    var sType = "";
    if(window.location.pathname.toLowerCase().replaceAll("/", "") == "rfinew-request-for-information")
    {
        sType = "RFI";
        $('#avtex_opportunitytype option').filter(function() {
          return $(this).text() === "RFI";
        }).prop('selected', true);
    }
    else if(window.location.pathname.toLowerCase().replaceAll("/", "") == "rfpnew-request-for-proposal")
    {
        sType = "RFP";
        $('#avtex_opportunitytype option').filter(function() {
          return $(this).text() === "RFP";
        }).prop('selected', true)
    }
    
    else if(window.location.pathname.toLowerCase().replaceAll("/", "") == "rtornew-request-for-task-order-response")
    {
        sType = "RTOR";
        $('#avtex_opportunitytype option').filter(function() {
          return $(this).text() === "RTOR";
        }).prop('selected', true)
    }

    const htmlContent = `
<div class="row submission-options" style="margin-right: 0px; font-family: inherit;">
  <div class="col-lg-6 col-md-6 col-sm-6 col-xs-12">
    <div class="box-part text-center">
      <div class="title">
        <h4 style="font-weight:bold">Add an Organization</h4>
      </div>
      <div class="text">
        <span>If you are not associated to any organizations yet, you can click the Add an Organization button to add your Organization</span>
      </div>
      <a class="btn btn-info find-organization" onclick=\"window.open('../../new-org?type=about&rtype=Submitter&stype=` + sType + `','popup','width=1600,height=1480'); return false;\" href="#">Add Organization</a>
      <br><br>
    </div>
  </div>
  <div class="col-lg-6 col-md-6 col-sm-6 col-xs-12">
    <div class="box-part text-center">
      <div class="title">
        <h4 style="font-weight:bold">Help</h4>
      </div>
      <div class="text">
        <span>Not sure how to find or create your organization? Here are instructions on all the details you need to get started</span>
      </div>
      <a class="btn btn-info get-help" href="/resources/">Get Help</a>
    </div>
  </div>
</div>`;

    let element = $("table[data-name='Step1_section_3']").parent();
    element.empty();
    element.html(htmlContent);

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


function resizeIframe(obj) {
    obj.style.height = obj.contentWindow.document.documentElement.scrollHeight + 50 + 'px';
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

function onOrganizationChange() {
    var orgId = $("#avtex_organization").val();
    if (orgId != "") {
        var url = window.location.protocol + "//" + window.location.hostname + "/getOrgById?id=" + orgId;
        console.log(orgId);
        console.log(url);
        $.get(url, function (data) {

            var orgs = JSON.parse(data.trim());
            if (orgs.length > 0) {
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
}

function setOrganization(id, name) {
    if (name != null){
        $("#avtex_organization_name").attr("value", name);
    }
    if (id != null){
        $('#avtex_organization_select').append($('<option>', {
                value: id,
                text: name
            }));
        $("#avtex_organization_select").val(id);
        $("#avtex_organization").val(id);
       
    }
    $("#avtex_organization_entityname").attr("value", "account");
}