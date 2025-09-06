var currentStep = $('#avtex_currentstep').val();
$(document).ready(function () {
  var pagetitle = 'EZ-BAA Abstract : ' + $("#avtex_name").val();
  $("li.active").text(pagetitle);
  if ($("#avtex_submissionstatus").val() == "4") { //Rejected, show clone button
    $('table[data-name="header"]')[0].tBodies[0].rows[0].cells[0].innerHTML = "<button id='btnClone' class='btn-default btn' title='Clone this submission' onclick='cloneDialog(); return false;'>Clone</button>";
  }
  if ($("#avtex_submissionstatus").val() == "857220003") { //Full Proposal Invited, show create to full proposal
    $('table[data-name="header"]')[0].tBodies[0].rows[0].cells[0].innerHTML = "<button id='btnProposal' class='btn-default btn' onclick='proposaleDialog();  return false;'>Convert to Full Proposal</button>";
  }

  if (currentStep == "1") {
    step1Load();
  }

  $('table[data-name="document_templates"]').parents('div').first().addClass('doc-table')
  var docTitle = "<div id='uploadtitle' class='doc-title'><h3>Documents</h3>Attachments, such as relevant publication and graphs, are for supplementary information only and may not be reviewed.";
  docTitle += ("</div></br>");
  $('table[data-name="document_templates"]').before(docTitle);
  //  $('fieldset:visible legend').hide();
  $("#avtex_keypersonnel").closest('div').find('div.text-muted').hide();
  $("#avtex_potentialcoi").closest('div').find('div.text-muted').hide();

  if ($("#avtex_priorgovernmentawards3years input[type='radio']:checked").val() == 1) {
    //true
    $("#avtex_contractorgrantname").parents('td').show();
    $("#avtex_governmententities").parents('td').show();
  } else {
    $("#avtex_contractorgrantname").parents('td').hide();
    $("#avtex_governmententities").parents('td').hide();
    $("#avtex_governmententitiessubtype").parents('td').hide();
    $("#avtex_othergovernmententities").parents('td').hide();
  }

  $("#avtex_fundingsource").hide();
    //$("#avtex_fundingsource_label").attr("class", "custom-section");
    $("#avtex_fundingsource_label").attr("style", "margin-left:-30px");
    $('table[data-name="fundingsource"]').attr("style", "margin-left:30px");
});
// Control of all chevrons
/*
$("div[data-name='Step1']").hide();
$("div[data-name='Step2']").hide();
$("div[data-name='Step3']").hide();
$("div[data-name='Step4']").hide();
$("div[data-name='Step5']").hide();
$("div[data-name='Step6']").hide();
$("div[data-name='Step7']").hide();*/


function ajaxCall(dataRequest, url, action) {
  if (action == "clone") {
    $(".spinner_text")[0].innerText = "Cloning in progress...";
  }
  else {
    $(".spinner_text")[0].innerText = "Creating a full proposal. Please wait...";
  }
  $("#overlay").fadeIn(function () {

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
        $('#overlay').fadeOut();
        successDialog(data.message, data.recordid, action);
      },
      error: function (data, textStatus, xhr) {
        $('#overlay').fadeOut();
        successDialog(data.message, "", "");
      }
    }).done(function () {
    });
  });
}

function createFullProposal(userid) {
  var id = '{{request.params.rec}}';
  var callerid = '{{ user.id}}';
  var url = getCreateFullProposalURL();

  var dataRequest = {
    portalsubmissionid: id,
    portaluserid: userid,
    calleruserid: callerid

  };
  ajaxCall(dataRequest, url, "proposal");
}

function successDialog(message, id, action) {

  $('<div></div>').appendTo('body')
    .html('<div><h4>' + message + '</div>')
    .dialog({
      modal: true,
      title: 'Notification',
      zIndex: 10000,
      autoOpen: true,
      width: 'auto',
      resizable: false,
      buttons: [{
        text: 'Close',
        click: function () {
          $(this).dialog("close");
          if (id != "") {
            $(".spinner_text")[0].innerText = "Redirecting...";
            $("#overlay").fadeIn(300);
            if (action == "clone") {
              window.location.replace("../../ez-baa/abstract?REC=" + id);
            }
            else if
              (action == "proposal") {
              window.location.replace("../../ez-baa/full-proposal?REC=" + id);
            }
          }
        }
      }],
      close: function (event, ui) {
        $(this).remove();
      }
    });

};

function proposaleDialog() {

  if ($("#avtex_primarycontact").val() == '{{ user.id}}') {
    createFullProposal('{{ user.id}}');
  }
  else {

    $('<div></div>').appendTo('body')
      .html('<div><h4>Would you like to make yourself a primary contact of the full proposal?</h4></div>')
      .dialog({
        modal: true,
        title: 'Verify primary contact',
        zIndex: 10000,
        autoOpen: true,
        width: 'auto',
        resizable: false,
        buttons: [{
          text: 'Yes, I want to be a primary contact',
          click: function () {
            createFullProposal('{{ user.id}}');
            $("#overlay").fadeIn(300);
            $(this).dialog("close");
          }
        },
        {
          text: 'No, keep primary contact the same',
          click: function () {
            createFullProposal($("#avtex_primarycontact").val());
            $("#overlay").fadeIn(300);
            $(this).dialog("close");
          }
        }],
        close: function (event, ui) {
          $(this).remove();
        }
      });
  }
};


function cloneDialog() {
  if ($("#avtex_primarycontact").val() == '{{ user.id}}') {
    clone($("#avtex_primarycontact").val());
  }
  else {
    $('<div></div>').appendTo('body')
      .html('<div><h4>Would you like to make yourself a primary contact of the clone abstract?</h4></div>')
      .dialog({
        modal: true,
        title: 'Verify primary contact',
        zIndex: 10000,
        autoOpen: true,
        width: 'auto',
        resizable: false,
        buttons: [{
          text: 'Yes, I want to be a primary contact',
          click: function () {
            clone('{{ user.id}}');
            $(this).dialog("close");
          }
        },
        {
          text: 'No, keep primary contact the same',
          click: function () {
            clone($("#avtex_primarycontact").val());
            $(this).dialog("close");
          }
        }],
        close: function (event, ui) {
          $(this).remove();
        }
      });
  }
};

function clone(userid) {
  var callerid = '{{ user.id}}';
  var id = '{{request.params.rec}}';
  var url = getCloneAbstractURL();
  var dataRequest = {
    portalsubmissionid: id,
    primaryuserid: userid,
    cloneuserid: callerid
  };
  ajaxCall(dataRequest, url, "clone");

}


// Step Loading Functions 
function step1Load() {
  $("div[data-name='Step1']").show();
  $("div[data-name='Step2']").hide();
  $("div[data-name='Step3']").hide();
  $("div[data-name='Step4']").hide();
  $("div[data-name='Step5']").hide();
  $("div[data-name='Step6']").hide();
  $("div[data-name='Step7']").hide();
  $("div[data-name='Step8']").hide();
  $('.step-one').addClass('current');
  $('.step-two').removeClass('current');
  $('.step-three').removeClass('current');
  $('.step-four').removeClass('current');
  $('.step-five').removeClass('current');
  $('.step-six').removeClass('current');
  $('.step-seven').removeClass('current');
  $('.step-eight').removeClass('current');
  contactTypeOnChange();
  onDriveAcceleratorOnChange();
  onScientificConferenceOnChange();
  onScientificPublicationOnChange();
}

function step2Load() {
  $("div[data-name='Step1']").hide();
  $("div[data-name='Step2']").show();
  $("div[data-name='Step3']").hide();
  $("div[data-name='Step4']").hide();
  $("div[data-name='Step5']").hide();
  $("div[data-name='Step6']").hide();
  $("div[data-name='Step7']").hide();
  $("div[data-name='Step8']").hide();
  $('.step-one').removeClass('current');
  $('.step-two').addClass('current');
  $('.step-three').removeClass('current');
  $('.step-four').removeClass('current');
  $('.step-five').removeClass('current');
  $('.step-six').removeClass('current');
  $('.step-seven').removeClass('current');
  $('.step-eight').removeClass('current');
  contactTypeOnChange();
  onDriveAcceleratorOnChange();
  onScientificConferenceOnChange();
  onScientificPublicationOnChange();
}

function step3Load() {
  $("div[data-name='Step1']").hide();
  $("div[data-name='Step2']").hide();
  $("div[data-name='Step3']").show();
  $("div[data-name='Step4']").hide();
  $("div[data-name='Step5']").hide();
  $("div[data-name='Step6']").hide();
  $("div[data-name='Step7']").hide();
  $('.step-one').removeClass('current');
  $('.step-two').removeClass('current');
  $('.step-three').addClass('current');
  $('.step-four').removeClass('current');
  $('.step-five').removeClass('current');
  $('.step-six').removeClass('current');
  $('.step-seven').removeClass('current');
  $('.step-eight').removeClass('current');
  onOrganizationTypeChange();
  onOrganizationLegalTypeChange();
}

function step4Load() {
  $("div[data-name='Step1']").hide();
  $("div[data-name='Step2']").hide();
  $("div[data-name='Step3']").hide();
  $("div[data-name='Step4']").show();
  $("div[data-name='Step5']").hide();
  $("div[data-name='Step6']").hide();
  $("div[data-name='Step7']").hide();
  $("div[data-name='Step8']").hide();
  $('.step-one').removeClass('current');
  $('.step-two').removeClass('current');
  $('.step-three').removeClass('current');
  $('.step-four').addClass('current');
  $('.step-five').removeClass('current');
  $('.step-six').removeClass('current');
  $('.step-seven').removeClass('current');
  $('.step-eight').removeClass('current');
  onOtherHHSOnChange();
  onOtherDODOnChange();
  onOtherDepartmentOnChange();
  hasCurrentBARDAContractOnChange();
  governmentEntitiesOnChange();
  governmentEntitiesSubTypeOnChange();

}

function step5Load() {
  $("div[data-name='Step1']").hide();
  $("div[data-name='Step2']").hide();
  $("div[data-name='Step3']").hide();
  $("div[data-name='Step4']").hide();
  $("div[data-name='Step5']").show();
  $("div[data-name='Step6']").hide();
  $("div[data-name='Step7']").hide();
  $("div[data-name='Step8']").hide();
  $('.step-one').removeClass('current');
  $('.step-two').removeClass('current');
  $('.step-three').removeClass('current');
  $('.step-four').removeClass('current');
  $('.step-five').addClass('current');
  $('.step-six').removeClass('current');
  $('.step-seven').removeClass('current');
  $('.step-eight').removeClass('current');
}

function step6Load() {
  $("div[data-name='Step1']").hide();
  $("div[data-name='Step2']").hide();
  $("div[data-name='Step3']").hide();
  $("div[data-name='Step4']").hide();
  $("div[data-name='Step5']").hide();
  $("div[data-name='Step6']").show();
  $("div[data-name='Step7']").hide();
  $("div[data-name='Step8']").hide();
  $('.step-one').removeClass('current');
  $('.step-two').removeClass('current');
  $('.step-three').removeClass('current');
  $('.step-four').removeClass('current');
  $('.step-five').removeClass('current');
  $('.step-six').addClass('current');
  $('.step-seven').removeClass('current');
  $('.step-eight').removeClass('current');
  onProductTypeOnChange();
}

function step7Load() {
  $("div[data-name='Step1']").hide();
  $("div[data-name='Step2']").hide();
  $("div[data-name='Step3']").hide();
  $("div[data-name='Step4']").hide();
  $("div[data-name='Step5']").hide();
  $("div[data-name='Step6']").hide();
  $("div[data-name='Step7']").show();
  $("div[data-name='Step8']").hide();
  $('.step-one').removeClass('current');
  $('.step-two').removeClass('current');
  $('.step-three').removeClass('current');
  $('.step-four').removeClass('current');
  $('.step-five').removeClass('current');
  $('.step-six').removeClass('current');
  $('.step-seven').addClass('current');
  $('.step-eight').removeClass('current');


}

function step8Load() {
  $("div[data-name='Step1']").show();
  $("div[data-name='Step2']").show();
  $("div[data-name='Step3']").show();
  $("div[data-name='Step4']").show();
  $("div[data-name='Step5']").show();
  $("div[data-name='Step6']").show();
  $("div[data-name='Step7']").show();
  $("div[data-name='Step8']").show();
  $('.step-one').removeClass('current');
  $('.step-two').removeClass('current');
  $('.step-three').removeClass('current');
  $('.step-four').removeClass('current');
  $('.step-five').removeClass('current');
  $('.step-six').removeClass('current');
  $('.step-seven').removeClass('current');
  $('.step-eight').addClass('current');
  onProductTypeOnChange();
}

function contactTypeOnChange() {
  if ($('#avtex_contacttype').val() == "a67800be-dc5b-e911-a96e-001dd80081ad") {
    $("#avtex_contacttypenote").parents('td').show();
  }
  else {
    $("#avtex_contacttypenote").parents('td').hide();
  }
}

function onDriveAcceleratorOnChange() {
  if ($('#avtex_referralsource_driveaccelerator_selected').is(":checked")) {
    $("#avtex_accelerators").parents('td').show();
  }
  else {
    $("#avtex_accelerators").parents('td').hide();
  }
}

function onScientificConferenceOnChange() {
  if ($('#avtex_referralsource_scientificconference').is(":checked")) {
    $("#avtex_referralsource_scientificconferencetext").parents('td').show();
  }
  else {
    $("#avtex_referralsource_scientificconferencetext").parents('td').hide();
  }
}

function onScientificPublicationOnChange() {
  if ($('#avtex_referralsource_scientificpublication').is(":checked")) {
    $("#avtex_referralsource_scientificpublicationtext").parents('td').show();
  }
  else {
    $("#avtex_referralsource_scientificpublicationtext").parents('td').hide();
  }
}

function onOrganizationLegalTypeChange() {
  if ($("#avtex_organizationlegaltype_name").val() != null) {
    if ($("#avtex_organizationlegaltype_name").val().toLowerCase().indexOf("other") > -1) {
      $("#avtex_organizationlegaltypenote").parents('td').show();
    }
    else {
      $("#avtex_organizationlegaltypenote").parents('td').hide();
    }
  }
  else {
    $("#avtex_organizationlegaltypenote").parents('td').hide();
  }
}

function onOrganizationTypeChange() {
  if ($("#avtex_organizationtype_name").val() != null) {
    if ($("#avtex_organizationtype_name").val().toLowerCase().indexOf("other") > -1) {
      $("#avtex_otherorganizationtype").parents('td').show();
    }
    else {
      $("#avtex_otherorganizationtype").parents('td').hide();
    }
  }
  else {
    $("#avtex_otherorganizationtype").parents('td').hide();
  }
}


function governmentEntitiesOnChange() {
  var govEnt = $("#avtex_governmententities").val();
  if (govEnt == "4a6a28bc-475a-e911-a971-001dd800d5b0") //DoD
  {
    $("#avtex_governmententitiessubtype").parents('td').show();
    $("#avtex_othergovernmententities").parents('td').hide();
  }
  else if (govEnt == "566a28bc-475a-e911-a971-001dd800d5b0" || govEnt == "626a28bc-475a-e911-a971-001dd800d5b0") {
    $("#avtex_othergovernmententities").parents('td').show();
    $("#avtex_governmententitiessubtype").parents('td').hide();
  }
  else {
    $("#avtex_governmententitiessubtype").parents('td').hide();
    $("#avtex_othergovernmententities").parents('td').hide();
  }
}
function governmentEntitiesSubTypeOnChange() {
  var govSubType = $("#avtex_governmententitiessubtype").val();
  var govEnt = $("#avtex_governmententities").val();
  if (govSubType == "c20934f0-6195-ea11-a811-001dd801892c" || govEnt == "566a28bc-475a-e911-a971-001dd800d5b0" || govEnt == "626a28bc-475a-e911-a971-001dd800d5b0") //Other DoD
  {
    $("#avtex_othergovernmententities").parents('td').show();
  }
  else {
    $("#avtex_othergovernmententities").parents('td').hide();
  }
}


function hasCurrentBARDAContractOnChange() {
  if ($("#avtex_hascurrentbardacontract input[type='radio']:checked").val() == 1) {//true
    $("#avtex_hascurrentbardacontractdate").parents('td').show();
    // $("#avtex_hascurrentbardacontractpopenddate").parents('td').show();
    // $("#avtex_hascurrentbardacontracttotalvalue").parents('td').show();
  }
  else {
    $("#avtex_hascurrentbardacontractdate").parents('td').hide();
    //  $("#avtex_hascurrentbardacontractpopenddate").parents('td').hide();
    //  $("#avtex_hascurrentbardacontracttotalvalue").parents('td').hide();
  }
}

function onOtherHHSOnChange() {
  if ($('#avtex_fundingsource_otherhhs').is(":checked")) {
    $("#avtex_fundingsource_otherhhstext").parents('td').show();
  }
  else {
    $("#avtex_fundingsource_otherhhstext").parents('td').hide();
  }
}

function onOtherDODOnChange() {
  if ($('#avtex_fundingsource_dod_otherdod').is(":checked")) {
    $("#avtex_fundingsource_dod_otherdodtext").parents('td').show();
  }
  else {
    $("#avtex_fundingsource_dod_otherdodtext").parents('td').hide();
  }
}

function onOtherDepartmentOnChange() {
  if ($('#avtex_fundingsource_otherdepartment').is(":checked")) {
    $("#avtex_fundingsource_otherdepartmenttext").parents('td').show();
  }
  else {
    $("#avtex_fundingsource_otherdepartmenttext").parents('td').hide();
  }
}

function onProductTypeOnChange() {
  var productTypeId = $("#avtex_producttypeid").val();
  if ($("#avtex_producttypeid option:selected").text().toLowerCase() == "other") {
    $("#avtex_otherproducttype").parents('td').show();
  }
  else {
    $("#avtex_otherproducttype").parents('td').hide();
  }
}

function getCreateFullProposalURL() {
  return '{{ settings["FLOW/PortalCreateFullProposal"]}}';
}

function getCloneAbstractURL() {
  return '{{ settings["FLOW/PortalSubmissionCloneAbstract"]}}';
}