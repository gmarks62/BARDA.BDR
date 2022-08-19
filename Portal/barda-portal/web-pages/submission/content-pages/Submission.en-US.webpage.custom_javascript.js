var idleTime = 0;
var userid = $('#portal-user-id').text();

var currentStep = $('#av_currentstep').val();
function getTodayDate(format){
var today = new Date();
var dd = today.getDate();
var mm = today.getMonth()+1; 
var yyyy = today.getFullYear();
if (format == "mdy"){
   return today.toLocaleDateString();
}
else {
   return today.toString("yyyy-MM-dd")+'T04:00:00.0000000Z';
}
}

function timerIncrement() {
    idleTime = idleTime + 1;
    var timeoutExist = alertTimeoutExist();
    if (idleTime == 15 && (currentStep == 1 || currentStep == 5) && timeoutExist == false) { // 15 minutes
   $('#av_currentstep').val(currentStep);
   idleTime = 0;
        saveForm();
    }
}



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
var submissionId = getUrlParameter('id');
 if (submissionId ==  "undefined" ){
      window.location.replace("../new-submission");
  }

var organizationId = getUrlParameter('org');

function onOrganizationChange(){
if( $("#avtex_organizationid").val() == '') {
  $("div[data-name='Step1']").show();
  $('#UpdateButton').hide();
  $('#WebResource_NewSubmissionOptions').show();
  //$('#avtex_organizationid').parents('td').hide();
} else {
  
  $("div[data-name='Step1']").show();
  $('#UpdateButton').show();
  $('#WebResource_NewSubmissionOptions').hide();
  $('#avtex_organizationid').parents('td').show();
  
}
}

function autoSave(){
     //Increment the idle time counter every minute.
    var idleInterval = setInterval(timerIncrement, 66000); // 1.1 minute
    console.log("idleinterval "+idleInterval)
    //Zero the idle timer on mouse movement.
    $(this).mousemove(function (e) {
        idleTime = 0;
    });
    $(this).keypress(function (e) {
        idleTime = 0;
    });
}

$(document).ready(function () {
 debugger;

   if (currentStep == 1){ 
       onOrganizationChange();
   }
   else if (currentStep == 7 && $('#av_doyouwanttosubmitforfinalreview').val() == 1){
       window.location.replace("../submission-complete");
   } 
   $("#avtex_organizationid").change(onOrganizationChange);
   autoSave();
 if ($("#avtex_proposedpopstartdate").val() == ""){
      $("#avtex_proposedpopstartdate_datepicker_description")[0].value = getTodayDate("mdy");
                   $("#avtex_proposedpopstartdate")[0].value = getTodayDate()
    }
   if ($("#avtex_proposedpopenddate").val() == ""){
     $("#avtex_proposedpopenddate_datepicker_description")[0].value = getTodayDate("mdy");
                   $("#avtex_proposedpopenddate")[0].value = getTodayDate();
    }
    

    if (/org/.test(window.location.href)){
      $('.save-button').show();
      $('#UpdateButton').show();
      $('#WebResource_NewSubmissionOptions').hide();
   //   $('#avtex_organizationid').parents('td').hide();
      if (organizationId != null){
    //  $("#avtex_organizationid_name").attr("value","Auto Added");
     $('#avtex_organizationid').parents('td').show();
  $("#avtex_organizationid").attr("value", organizationId);
  $("#avtex_organizationid_entityname").attr("value","account");
      }
  $('#av_currentstep').val(2);
    }
    });
var submissionId = $('#submission-id').text();
$("#WebResource_NewSubmissionOptions").load(function(){
       var webresource = document.getElementById("WebResource_NewSubmissionOptions").contentDocument;
var findOrgButton = webresource.getElementsByClassName('find-organization')[0];
var createOrgButton = webresource.getElementsByClassName('create-organization')[0];
findOrgButton.onclick = function(e) {e.preventDefault(); 
 window.location.href = '../get-started-new/?id=' + submissionId;
 return false; }; 
createOrgButton.onclick = function(e) {e.preventDefault(); 
 window.location.href = '../new-organization-submission/?id=' + submissionId;
 return false; }; 
    });

// Save and Close
$('#UpdateButton').before("<button class='save-button btn-default btn' type='button'>Save & Close</button>");
$(".save-button").on("click", function() {
  localStorage.setItem('saveclose', '1');
  //$('#av_saveclose').val('1');
    saveForm();
});

var saveClose = localStorage.getItem('saveclose'); //$('#av_saveclose option:selected').val();
if (saveClose == "1") {
    localStorage.removeItem('saveclose');
    window.location.replace("https://"+window.location.hostname);
}

// Check if Primary Contact is editing the submission
var pcid = $('#av_submissionprimarycontact').attr("value");
var submissionId = $('#submission-id').text();
if (pcid != userid) {
    $('#av_doyouwanttosubmitforfinalreview').parents('td').hide();
    $("fieldset[aria-label='Review & Submit']").hide();
    $('.contact-update').hide();
} else {
    $('#av_doyouwanttosubmitforfinalreview').parents('td').show();
    $("fieldset[aria-label='Review & Submit']").show();
    $('.contact-update').show();
}
/* Need to review submission rules with Keven/Rob*/
var contactFieldsStatus = $('#av_contactrequiredfieldsstatus').val();
var orgFieldsStatus = $('#av_orgrequiredfieldsstatus').val();

$("#WebResource_ContactOrgCards").load(function(){
if (contactFieldsStatus == "1" || orgFieldsStatus == "1"){
       $("#av_doyouwanttosubmitforfinalreview").parents('td').hide();
        $("fieldset[aria-label='Review & Submit']").hide();
        $('#WebResource_ContactOrgCards').show();
            var ws = document.getElementById("WebResource_ContactOrgCards").contentDocument;

  var contactUpdate = ws.getElementsByClassName('contact-update')[0];
   var orgUpdate = ws.getElementsByClassName('org-update')[0];
        if (contactFieldsStatus == "1") {
    contactUpdate.style.display = '';
contactUpdate.onclick = function(e) {e.preventDefault(); 
 window.location.href = '../update-contact-details/?id=' + userid+'&submissionid='+submissionId;
 return false; }; 

} else {
     contactUpdate.style.display = 'none';
}
if (orgFieldsStatus == "1") {
    var orgid = $('#avtex_organizationid').attr("value");
   orgUpdate.style.display = '';
    orgUpdate.onclick = function(e) {e.preventDefault(); 
 window.location.href = '../update-organization-details/?id=' + orgid;
 return false; }; 
} else {
    orgUpdate.style.display = 'none';
}
}
else {
    $('#WebResource_ContactOrgCards').hide();
    $("#av_doyouwanttosubmitforfinalreview").parents('td').show();
    $("fieldset[aria-label='Review & Submit']").show();
}
});
/*
$('.org-update .btn').attr('href', '/update-organization-details/?id=' + orgid);
$('.contact-update .btn').attr('href', '/update-contact-details/?id='+userid);
*/


// Hide and show contract section
var contract = $('#avtex_hascurrentbardacontract option:selected').val();

if (contract == "0") {
    $("table[data-name='underContractSection']").hide();

} else {
    $("table[data-name='underContractSection']").show();
}
$("#avtex_hascurrentbardacontract").change(function() {

    var contract = $('#avtex_hascurrentbardacontract option:selected').val();

    if (contract == "0") {
        $("table[data-name='underContractSection']").hide();

    } else {
        $("table[data-name='underContractSection']").show();
    }

});


// Control of all chevrons

$("div[data-name='Step1']").hide();
$("div[data-name='Step2']").hide();
$("div[data-name='Step3']").hide();
$("div[data-name='Step4']").hide();
$("div[data-name='Step5']").hide();
$("div[data-name='Step6']").hide();
$("div[data-name='Step7']").hide();
$('.team-member-button, .budget-category-button').hide();

var currentStage = $('#av_currentstep option:selected').val();

if (currentStage == "1") {
    $("div[data-name='Step1']").show();
    $("div[data-name='Step2']").hide();
    $("div[data-name='Step3']").hide();
    $("div[data-name='Step4']").hide();
    $("div[data-name='Step5']").hide();
    $("div[data-name='Step6']").hide();
    $("div[data-name='Step7']").hide();
    $('.step-one').addClass('current');
    $('.step-two').removeClass('current');
    $('.step-three').removeClass('current');
    $('.step-four').removeClass('current');
    $('.step-five').removeClass('current');
    $('.step-six').removeClass('current');
    $('.step-seven').removeClass('current');
    $('#WebResource_ContactOrgCards').hide();
    $("#UpdateButton").on("mouseover", function() {
        $('#av_currentstep').val('2');
    });

}

if (currentStage == "2") {
    $("div[data-name='Step1']").hide();
    $("div[data-name='Step2']").show();
    $("div[data-name='Step3']").hide();
    $("div[data-name='Step4']").hide();
    $("div[data-name='Step5']").hide();
    $("div[data-name='Step6']").hide();
    $("div[data-name='Step7']").hide();
    $('.step-one').removeClass('current');
    $('.step-two').addClass('current');
    $('.step-three').removeClass('current');
    $('.step-four').removeClass('current');
    $('.step-five').removeClass('current');
    $('.step-six').removeClass('current');
    $('.step-seven').removeClass('current');
    $("#UpdateButton").on("mouseover", function() {
        $('#av_currentstep').val('3');
    });
}

if (currentStage == "3") {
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
    $('.team-member-button').show();
    $("#UpdateButton").on("mouseover", function() {
        $('#av_currentstep').val('4');
    });
}

if (currentStage == "4") {
    $("div[data-name='Step1']").hide();
    $("div[data-name='Step2']").hide();
    $("div[data-name='Step3']").hide();
    $("div[data-name='Step4']").show();
    $("div[data-name='Step5']").hide();
    $("div[data-name='Step6']").hide();
    $("div[data-name='Step7']").hide();
    $('.step-one').removeClass('current');
    $('.step-two').removeClass('current');
    $('.step-three').removeClass('current');
    $('.step-four').addClass('current');
    $('.step-five').removeClass('current');
    $('.step-six').removeClass('current');
    $('.step-seven').removeClass('current');

    $("#UpdateButton").on("mouseover", function() {
        $('#av_currentstep').val('5');
    });
}

if (currentStage == "5") {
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
    $('.budget-category-button').show();
    $("#UpdateButton").on("mouseover", function() {
        $('#av_currentstep').val('6');
    });
}

if (currentStage == "6") {
    $("div[data-name='Step1']").hide();
    $("div[data-name='Step2']").hide();
    $("div[data-name='Step3']").hide();
    $("div[data-name='Step4']").hide();
    $("div[data-name='Step5']").hide();
    $("div[data-name='Step6']").show();
    $("div[data-name='Step7']").hide();
    $('.step-one').removeClass('current');
    $('.step-two').removeClass('current');
    $('.step-three').removeClass('current');
    $('.step-four').removeClass('current');
    $('.step-five').removeClass('current');
    $('.step-six').addClass('current');
    $('.step-seven').removeClass('current');
    $("#UpdateButton").on("mouseover", function() {
        $('#av_currentstep').val('7');
    });
}

if (currentStage == "7") {
    $("div[data-name='Step1']").show();
    $("div[data-name='Step2']").hide();
    $("div[data-name='Step3']").show();
    $("div[data-name='Step4']").show();
    $("div[data-name='Step5']").show();
    $("div[data-name='Step6']").show();
    $("div[data-name='Step7']").show();
    $('.step-one').removeClass('current');
    $('.step-two').removeClass('current');
    $('.step-three').removeClass('current');
    $('.step-four').removeClass('current');
    $('.step-five').removeClass('current');
    $('.step-six').removeClass('current');
    $('.step-seven').addClass('current');
    $('#UpdateButton').attr('value', 'Submit for Review');
    $('#UpdateButton').hide();
    onOrganizationChange();

    $("#av_doyouwanttosubmitforfinalreview").change(function() {

        var target = $('#av_doyouwanttosubmitforfinalreview option:selected').val();

        if (target == "0") {
            $('#UpdateButton').hide();

        } else {
            $('#UpdateButton').show();
              $("#avtex_contactid").val(userid);
               $("#avtex_contactid_name").val("user");
              $("#avtex_contactid_entityname").val("contact");
        }

    });
}

function saveForm() {
    $('#InsertButton').click();
    $('#UpdateButton').click();
}
// Step Loading Functions 
function step1Load() {
    $('#av_currentstep').val('1');
    saveForm();
}

function step2Load() {
    $('#av_currentstep').val('2');
    saveForm();
}

function step3Load() {
    $('#av_currentstep').val('3');
    saveForm();
}

function step4Load() {
    $('#av_currentstep').val('4');
    saveForm();
}

function step5Load() {
    $('#av_currentstep').val('5');
    saveForm();
}

function step6Load() {
    $('#av_currentstep').val('6');
    saveForm();
}

function step7Load() {
    $('#av_currentstep').val('7');
    saveForm();
}



window.setInterval(function() {
    var companyCostSum = 0;
    $("td[data-attribute='avtex_companycost']").each(function() {
        var rowDollarAmount = $(this).text().replace(/[^\w\s.]/gi, '').replace('US','');
        companyCostSum += parseFloat(rowDollarAmount);
    });
    var formattedSum = companyCostSum.toFixed(2).replace(/\d(?=(\d{3})+\.)/g, '$&,');
    if ($('#WebResource_budgetTotals').length > 0){
        if ( $('#WebResource_budgetTotals')[0].contentDocument.getElementsByClassName('company-cost').length > 0){
     $('#WebResource_budgetTotals')[0].contentDocument.getElementsByClassName('company-cost')[0].innerText = '$' + formattedSum;
        }
    }

    var driveCostSum = 0;
    $("td[data-attribute='avtex_drivecost']").each(function() {
        var rowDriveDollarAmount = $(this).text().replace(/[^\w\s.]/gi, '').replace('US','');
        driveCostSum += parseFloat(rowDriveDollarAmount);
    });
    var formattedDriveSum = driveCostSum.toFixed(2).replace(/\d(?=(\d{3})+\.)/g, '$&,');
     if ($('#WebResource_budgetTotals').length > 0){
          if ( $('#WebResource_budgetTotals')[0].contentDocument.getElementsByClassName('drive-cost').length > 0){
    $('#WebResource_budgetTotals')[0].contentDocument.getElementsByClassName('drive-cost')[0].innerText = '$' + formattedDriveSum;
          }
}
}, 100);






$('#av_internalexternalteammember').parents('td').hide();


// // Timeout of form after X mins, prompt save
// function setIdle(cb, seconds) {
//     var timer; 
//     var interval = seconds * 1000;
//     function refresh() {
//             clearInterval(timer);
//             timer = setTimeout(cb, interval);
//     };
//     $(document).on('keypress click', refresh);
//     refresh();
// }

// setIdle(function() {
//     alert('Inactive')
// }, 15);



// Word Count for TextAreas

$(function() {
    $('#avtex_majorprojectdeliverable').before("<span id='word_count1' class='badge alert-success'>0</span> words</p>");
    $('#avtex_majorprojectdeliverable').keyup(function() {
        var text = $(this).val();

        var nbrWord = 0;
        var textString = text.replace(/\s/g, ' ').split(' ');
        for (i = 0; i < textString.length; i++) {
            if (textString[i].length > 0) nbrWord++;
        }
        $('span#word_count1').html(nbrWord);
        if (nbrWord > 100) $('span#word_count1').attr('class', 'badge alert-danger');
        else $('span#word_count1').attr('class', 'badge alert-success');

    });
});

$(function() {
    $('#avtex_nonproprietarydescription').before("<span id='word_count2' class='badge alert-success'>0</span> words</p>");
    $('#avtex_nonproprietarydescription').keyup(function() {
        var textTwo = $(this).val();

        var nbrWordTwo = 0;
        var textStringTwo = textTwo.replace(/\s/g, ' ').split(' ');
        for (i = 0; i < textStringTwo.length; i++) {
            if (textStringTwo[i].length > 0) nbrWordTwo++;
        }
        $('span#word_count2').html(nbrWordTwo);
        if (nbrWordTwo > 100) $('span#word_count2').attr('class', 'badge alert-danger');
        else $('span#word_count2').attr('class', 'badge alert-success');

    });
});
$(function() {
    $('#avtex_fundingimpact').before("<span id='word_count3' class='badge alert-success'>0</span> words</p>");
    $('#avtex_fundingimpact').keyup(function() {
        var textThree = $(this).val();

        var nbrWordThree = 0;
        var textStringThree = textThree.replace(/\s/g, ' ').split(' ');
        for (i = 0; i < textStringThree.length; i++) {
            if (textStringThree[i].length > 0) nbrWordThree++;
        }
        $('span#word_count3').html(nbrWordThree);
        if (nbrWordThree > 100) $('span#word_count3').attr('class', 'badge alert-danger');
        else $('span#word_count3').attr('class', 'badge alert-success');

    });
});


// Control required fields client side
$(document).ready(function() {
    $('.required-field').parents('td').find('.info label').after("<span class='required-indicator'>*</span>");
});


window.setInterval(function() {

//step 1 required fields
var stepOneRequiredFields = $("div[data-name='Step5'] .required-field").length;

    var stepOneRequiredFieldsValue = $("div[data-name='Step1'] .required-field").filter(function() {
        return this.value != '';
    });

    if (stepOneRequiredFieldsValue.length>=0 && (stepOneRequiredFieldsValue.length !== stepOneRequiredFields)) {
        $('.step-one .fa-warning').show();
        $('.step-one .fa-check').hide();
    } else {
        $('.step-one .fa-warning').hide();
        $('.step-one .fa-check').show();
    }
	
	
//step 5 required fields
var stepFiveRequiredFields = $("div[data-name='Step5'] .required-field").length;

    var stepFiveRequiredFieldsValue = $("div[data-name='Step5'] .required-field").filter(function() {
        return this.value != '';
    });

    if (stepFiveRequiredFieldsValue.length>=0 && (stepFiveRequiredFieldsValue.length !== stepFiveRequiredFields)) {
        $('.step-five .fa-warning').show();
        $('.step-five .fa-check').hide();
    } else {
        $('.step-five .fa-warning').hide();
        $('.step-five .fa-check').show();
    }
    
      var startDate = $("#avtex_proposedpopstartdate").val();
			var endDate = $("#avtex_proposedpopenddate").val();


            if (startDate > endDate) {
               $('#avtex_proposedpopenddate_label').html("<span class='alert-danger alert'>Proposed Period of Performance End Date is before Start Date</span>");
            } 
            
            if (startDate < endDate) {
               $('#avtex_proposedpopenddate_label').text('Proposed Period of Performance End Date');
            } 

	
}, 200);
