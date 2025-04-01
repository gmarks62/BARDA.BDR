var currentStep = getUrlParameter('currentstep');
if (currentStep == undefined) {
    currentStep = $('#avtex_currentstep').val();
}
else {
    $('#avtex_currentstep').val(currentStep);
}
var headerTxt = "";
var userid = '{{ user.id}}'
var organizationId = getUrlParameter('org');

$(document).ready(function () {
    var pageTitle = 'EZ-BAA Full Proposal : ' + $("#avtex_name").val();
    $("li.active").text(pageTitle);
    $('#UpdateButton').before("<button class='save-button btn-default btn' type='button'>Save & Close</button>");
    $('#UpdateButton').before("<button class='submit-button btn-default btn' type='button'>Submit</button>");
    $(".submit-button").hide();
     $("#avtex_documents").hide();
    $("#avtex_keypersonnel").hide();
     $("#avtex_keyorganizations").hide();
    $("#avtex_potentialcoi").hide();
    $("#avtex_submittedbycontactid").hide();
    $("#avtex_totalprojectcost").prop("readonly", true);

    $("#KeyPersonnel").find('div.entity-grid.subgrid').on("loaded", openNewKeyPersonnel);
    $("#KeyOrganizations").find('div.entity-grid.subgrid').on("loaded", openNewKeyOrganization);
  //  $("#COIpersonnel").find('div.entity-grid.subgrid').on("loaded", openNewCOI);

      var subcontractorOrg = localStorage.getItem('subcontractorOrg');
    if (subcontractorOrg != null && $("#Subcontractors a.btn:first-child") != null) {
        $("#Subcontractors a.btn:first-child").click();
    }

    var worklocation = localStorage.getItem('worklocation');
    if (worklocation != null && $("#WorkLocation a.btn:first-child") != null) {
        $("#WorkLocation a.btn:first-child").click();
    }
    $(".save-button").on("click", function () {
        localStorage.setItem('saveclose', '1');
        saveForm(false);
    });
    $(".submit-button").on("click", function () {
        validateSubmission();
        saveForm(true);
    });
    var saveClose = localStorage.getItem('saveclose');
    if (saveClose == "1") {
        localStorage.removeItem('saveclose');
        window.location.replace("https://" + window.location.hostname + "/ez-baa/");
    }
    //showiFrameDoc();

    //autoSave();

     if ($("#avtex_submissionstatus").val() != "857220005") {
            //var query = '?id=' + btoa(ids) + "&rec=" + recParamVar;
            window.location.replace("https://" + window.location.hostname + "/ez-baa");//rec="+'{{request.params.rec}}');
        }

});
/*
function autoSave() {
    //Increment the idle time counter every minute.
    var idleInterval = setInterval(timerIncrement, 66000); // 1.1 minute
    console.log("idleinterval " + idleInterval)
    //Zero the idle timer on mouse movement.
    $(this).mousemove(function (e) {
        idleTime = 0;
    });
    $(this).keypress(function (e) {
        idleTime = 0;
    });
}*/
function openNewCOI(){
 if(localStorage.getItem("newCOI") != null){
        localStorage.removeItem("newCOI");
         setTimeout(function(){
				$("#COIpersonnel a.btn:first-child").click();
		}, 700)
         
    }
}


function openNewKeyOrganization(){
 if(localStorage.getItem("newKO") != null){
        localStorage.removeItem("newKO");
         
         setTimeout(function(){
				$("#KeyOrganizations a.btn:first-child").click();
		}, 700)
    }
}

function openNewKeyPersonnel(){
        if(localStorage.getItem("newKP") != null){
        localStorage.removeItem("newKP");
         
         setTimeout(function(){
				$("#KeyPersonnel a.btn:first-child").click();
		}, 700)
    }
}

window.setInterval(function () {
    var companyCostSum = 0;
    $("#sum-company").val(companyCostSum);
    $("table[data-name='budgetcategories'] td[data-attribute='avtex_companycost']").each(function () {
        var rowDollarAmount = $(this).text().split('$')[1].replace(/,/g, '');
        companyCostSum += parseFloat(rowDollarAmount);
        $("#sum-company").val(companyCostSum.toFixed(2));
    });
    var formattedSum = companyCostSum.toFixed(2).replace(/\d(?=(\d{3})+\.)/g, '$&,');
    if ($('#WebResource_budgetTotals').length > 0) {
        if ($('#WebResource_budgetTotals')[0].contentDocument.getElementsByClassName('company-cost').length > 0) {
            $('#WebResource_budgetTotals')[0].contentDocument.getElementsByClassName('company-cost')[0].innerText = '$' + formattedSum;
        }
    }

    var driveCostSum = 0;
    $("#sum-drive").val(driveCostSum);
    $("table[data-name='budgetcategories'] td[data-attribute='avtex_drivecost']").each(function () {
        if (this.parentNode.getAttribute("data-entity") == "avtex_budgetcategory") {
            var rowDriveDollarAmount = $(this).text().split('$')[1].replace(/,/g, '');
            driveCostSum += parseFloat(rowDriveDollarAmount);
            $("#sum-drive").val(driveCostSum.toFixed(2));
        }
    });
    var formattedDriveSum = driveCostSum.toFixed(2).replace(/\d(?=(\d{3})+\.)/g, '$&,');
    if ($('#WebResource_budgetTotals').length > 0) {
        if ($('#WebResource_budgetTotals')[0].contentDocument.getElementsByClassName('drive-cost').length > 0) {
            $('#WebResource_budgetTotals')[0].contentDocument.getElementsByClassName('drive-cost')[0].innerText = '$' + formattedDriveSum;
        }
    }

    var subcontractorsCompanyCostSum = 0;

    $("td[data-attribute='avtex_companycostshare']").each(function () {
        var rowSubDollarAmount = $(this).text().split('$')[1].replace(/,/g, '');
        subcontractorsCompanyCostSum += parseFloat(rowSubDollarAmount);
        $("#sum-subcontractors-company").val(subcontractorsCompanyCostSum);
    });
    var formattedSubSum = subcontractorsCompanyCostSum.toFixed(2).replace(/\d(?=(\d{3})+\.)/g, '$&,');
    if ($('#WebResource_subcontractorsBudgetTotals').length > 0) {
        if ($('#WebResource_subcontractorsBudgetTotals')[0].contentDocument.getElementsByClassName('company-cost').length > 0) {
            $('#WebResource_subcontractorsBudgetTotals')[0].contentDocument.getElementsByClassName('company-cost')[0].innerText = '$' + formattedSubSum;
        }
    }

    var subcontractorsDriveCostSum = 0;
    $("td[data-attribute='avtex_drivecost']").each(function () {
        if (this.parentNode.getAttribute("data-entity") == "avtex_submissionsubcontractor") {
            var rowSubDriveDollarAmount = $(this).text().split('$')[1].replace(/,/g, '');
            subcontractorsDriveCostSum += parseFloat(rowSubDriveDollarAmount);
            $("#sum-subcontractors-drive").val(subcontractorsDriveCostSum);
        }
    });
    var formattedSubDriveSum = subcontractorsDriveCostSum.toFixed(2).replace(/\d(?=(\d{3})+\.)/g, '$&,');
    if ($('#WebResource_subcontractorsBudgetTotals').length > 0) {
        if ($('#WebResource_subcontractorsBudgetTotals')[0].contentDocument.getElementsByClassName('drive-cost').length > 0) {
            $('#WebResource_subcontractorsBudgetTotals')[0].contentDocument.getElementsByClassName('drive-cost')[0].innerText = '$' + formattedSubDriveSum;
        }
    }


}, 100);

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
function callParent(id, name) {
    if (name != null){
    $("#avtex_technicalpoc_name").attr("value", name);
    }
    if (id != null){
    $("#avtex_technicalpoc").attr("value", id);
    }
    $("#avtex_technicalpoc_entityname").attr("value", "contact");
}

function saveForm(isSubmit) {
    //$('#InsertButton').click();
    if(!isSubmit)
    {
        $("#avtex_submitforreview").prop("checked", false);
        $("#avtex_submitforreview").change();
    }

    $('#UpdateButton').click();
}


function makeNotRequired(fieldName) {
    try {
        if ($("#" + fieldName) != undefined) {
            /*   $("#" + fieldName)
                 .closest(".control")
                 .prev()
                 .removeClass("required");*/
            $("#" + fieldName + "_label").removeClass("required-error");
            $("#" + fieldName).prop("required", false);

            for (i = 0; i < Page_Validators.length; i++) {
                if (Page_Validators[i].id == "RequiredFieldValidator" + fieldName) {
                    Page_Validators.splice(i);
                }
            }
        }
    } catch (error) {
        errorHandler(error);
    }
}

function makeRequired(fieldName) {
    try {
        if ($("#" + fieldName) != undefined) {
            $("#" + fieldName).prop("required", true);
            
            var label = $("#" + fieldName + "_label").html();
            label = label.replace("*", "");
            // Create new validator
            var Requiredvalidator = document.createElement("span");
            Requiredvalidator.style.display = "none";
            Requiredvalidator.id = "RequiredFieldValidator" + fieldName;// + "Validator";
            Requiredvalidator.controltovalidate = fieldName;
            Requiredvalidator.errormessage = (fieldName == "avtex_registeredsam" ?
              "&lt;a href='#" + fieldName + "_label'&gt; Is your organization registered in SAM? A “Yes” response is a required field for full proposal submissions. &lt;/a&gt;" 
              : "&lt;a href='#" + fieldName + "_label'&gt;" + label + " is a required field.&lt;/a&gt;");
            Requiredvalidator.initialvalue = "";
            Requiredvalidator.evaluationfunction = function () {
                var value = $("#" + fieldName).val();
                if (fieldName == "avtex_registeredsam") {
                    if ($("#avtex_registeredsam input[type='radio']:checked").val() == "1") {
                        $("#" + fieldName + "_label").removeClass("required-error");
                        $("#" + fieldName + "_label").text("Is your organization registered in SAM? A “Yes” response is a required field for full proposal submissions.")
                        return true;
                    }
                    else {
                        $("#" + fieldName + "_label").addClass("required-error");
                        return false;
                    }
                }
                //validation for radio buttons
				else if($("input[id^='" + fieldName + "']").attr("type") == "radio")
				{
					if($("input[id^='" + fieldName + "']:checked").length == 0){
                        $("#" + fieldName + "_label").addClass("required-error");
                        return false;
                    } else {
                        $("#" + fieldName + "_label").removeClass("required-error");
                        return true;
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

// Step Loading Functions 
function step1Load() {
    $('#avtex_currentstep').val('1');
    saveForm(false);
}

function step2Load() {
    $('#avtex_currentstep').val('2');
    saveForm(false);
}

function step3Load() {
    $('#avtex_currentstep').val('3');
    saveForm(false);
}

function step4Load() {
    $('#avtex_currentstep').val('4');
    saveForm(false);
}

function step5Load() {
    $('#avtex_currentstep').val('5');
    saveForm(false);
}

function step6Load() {
    $('#avtex_currentstep').val('6');
    saveForm(false);
}

function step7Load() {
    $('#avtex_currentstep').val('7');
    saveForm(false);
}

function step8Load() {
    $('#avtex_currentstep').val('8');
    saveForm(false);
}

function step9Load() {
    $('#avtex_currentstep').val('9');
    saveForm(false);
}

function step10Load() {
    $('#avtex_currentstep').val('10');
    saveForm(false);
}

// Control of all chevrons
$("div[data-name='Step1']").hide();
$("div[data-name='Step2']").hide();
$("div[data-name='Step3']").hide();
$("div[data-name='Step4']").hide();
$("div[data-name='Step5']").hide();
$("div[data-name='Step6']").hide();
$("div[data-name='Step7']").hide();
$("div[data-name='Step8']").hide();
$("div[data-name='Step9']").hide();
$('.budget-category-button').hide();

var currentStage = $('#avtex_currentstep option:selected').val();

if (currentStage == "1") {
    $("div[data-name='Step1']").show();
    $("div[data-name='Step2']").hide();
    $("div[data-name='Step3']").hide();
    $("div[data-name='Step4']").hide();
    $("div[data-name='Step5']").hide();
    $("div[data-name='Step6']").hide();
    $("div[data-name='Step7']").hide();
    $("div[data-name='Step8']").hide();
    $("div[data-name='Step9']").hide();
    $('.step-one').addClass('current');
    $('.step-two').removeClass('current');
    $('.step-three').removeClass('current');
    $('.step-four').removeClass('current');
    $('.step-five').removeClass('current');
    $('.step-six').removeClass('current');
    $('.step-seven').removeClass('current');
    $('.step-eight').removeClass('current');
    $('.step-nine').removeClass('current');
    // $('#WebResource_ContactOrgCards').hide();
    $("#UpdateButton").on("mouseover", function () {
        $('#avtex_currentstep').val('2');
    });
    contact_setFieldsOnChanage();
    $("table[data-name='Step1_PageHeader']").text(headerTxt);
    $("table[data-name='Step1_PageHeader']").addClass("pageHeader");
}

if (currentStage == "2") {
    $("div[data-name='Step1']").hide();
    $("div[data-name='Step2']").show();
    $("div[data-name='Step3']").hide();
    $("div[data-name='Step4']").hide();
    $("div[data-name='Step5']").hide();
    $("div[data-name='Step6']").hide();
    $("div[data-name='Step7']").hide();
    $("div[data-name='Step8']").hide();
    $("div[data-name='Step9']").hide();
    $('.step-one').removeClass('current');
    $('.step-two').addClass('current');
    $('.step-three').removeClass('current');
    $('.step-four').removeClass('current');
    $('.step-five').removeClass('current');
    $('.step-six').removeClass('current');
    $('.step-seven').removeClass('current');
    $('.step-eight').removeClass('current');
    $('.step-nine').removeClass('current');
    $("#UpdateButton").on("mouseover", function () {
        $('#avtex_currentstep').val('3');
    });
    organization_setFieldsOnChanage();
    $("table[data-name='Step2_PageHeader']").text(headerTxt);
    $("table[data-name='Step2_PageHeader']").addClass("pageHeader");
    setRequiredFieldsTab2();
}

if (currentStage == "3") {
    $("div[data-name='Step1']").hide();
    $("div[data-name='Step2']").hide();
    $("div[data-name='Step3']").show();
    $("div[data-name='Step4']").hide();
    $("div[data-name='Step5']").hide();
    $("div[data-name='Step6']").hide();
    $("div[data-name='Step7']").hide();
    $("div[data-name='Step8']").hide();
    $("div[data-name='Step9']").hide();
    $('.step-one').removeClass('current');
    $('.step-two').removeClass('current');
    $('.step-three').addClass('current');
    $('.step-four').removeClass('current');
    $('.step-five').removeClass('current');
    $('.step-six').removeClass('current');
    $('.step-seven').removeClass('current');
    $('.step-eight').removeClass('current');
    $('.step-nine').removeClass('current');
    //  $('.team-member-button').show();
    $("#UpdateButton").on("mouseover", function () {
        $('#avtex_currentstep').val('4');
    });
    var abstractHeaderTxt = "";
    $("table[data-name='Step3_PageHeader']").html(abstractHeaderTxt);
    $("table[data-name='Step3_PageHeader']").addClass("pageHeader");
    $('#avtex_technicalpoc').parents('.input-group').after("<a href='#' id='new_poc_link' target='popup' onclick=\"window.open('../new-technical-poc','popup','width=1200,height=800'); return false;\">Add Technical POC</a>");
    
    setCurrencyField("avtex_amountrequestedfromdrive");
    setCurrencyField("avtex_costshareamount");
    addMaskNumber('avtex_amountrequestedfromdrive');
    addMaskNumber('avtex_costshareamount');
    countWordDescriptionFields();
      $("#avtex_name").change(titleOnChange);
    $("#avtex_costshareamount").change(amountOnChage);
    $("#avtex_amountrequestedfromdrive").change(amountOnChage);
    setRequiredFieldsTab3();
    onProductTypeOnChange();

    var solicitationText= "<div id='solicitationText'> ";
 solicitationText+= "</br>";
solicitationText+= "<h5>BAA-22-100-SOL-00003</h5>";
solicitationText+= "<ul>";
solicitationText+= "<li><strong>Primary solicitation - this option should be selected for all initial submissions.</strong>";
solicitationText+= "<li>Awards may not exceed $750,000 USG funding.";
solicitationText+= "</ul>";
solicitationText+= "<h5>BAA-22-100-SOL-00003 Plus</h5>";
solicitationText+= "<ul>";
solicitationText+= "<li><strong>Open ONLY to Respondents who have received an initial award under the EZ-BAA (i.e. under $750,000).</strong>";
solicitationText+= "<li>Submissions must be for the development of the same technology supported by the EZ-BAA award and must be received by BARDA DRIVe before two years after the completion date of the initial EZ-BAA award.";
solicitationText+= "<li>All other submissions will be deemed ineligible and will be directed to submit an Abstract Submission under BAA-22-100-SOL-00003 for consideration of an initial award under this EZ-BAA.";
solicitationText+= "<li>Awards may not exceed $20 million USG funding. Note: The majority of + Phase awards under this EZ-BAA are anticipated to be in the $2 to $12 million range.";
solicitationText+= "</ul>";
solicitationText+= "</br>"; 
solicitationText+= "</div>";  
 $("#avtex_solicitation_label").after(solicitationText);
}

if (currentStage == "4") {
    $("div[data-name='Step1']").hide();
    $("div[data-name='Step2']").hide();
    $("div[data-name='Step3']").hide();
    $("div[data-name='Step4']").show();
    $("div[data-name='Step5']").hide();
    $("div[data-name='Step6']").hide();
    $("div[data-name='Step7']").hide();
    $("div[data-name='Step8']").hide();
    $("div[data-name='Step9']").hide();
    $('.step-one').removeClass('current');
    $('.step-two').removeClass('current');
    $('.step-three').removeClass('current');
    $('.step-four').addClass('current');
    $('.step-five').removeClass('current');
    $('.step-six').removeClass('current');
    $('.step-seven').removeClass('current');
    $('.step-eight').removeClass('current');
    $('.step-nine').removeClass('current');
    $("#UpdateButton").on("mouseover", function () {
        $('#avtex_currentstep').val('5');
    });
    funding_setFieldsOnChanage();
    setRequiredFieldsTab4();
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
    $("div[data-name='Step9']").hide();
    $('.step-one').removeClass('current');
    $('.step-two').removeClass('current');
    $('.step-three').removeClass('current');
    $('.step-four').removeClass('current');
    $('.step-five').addClass('current');
    $('.step-six').removeClass('current');
    $('.step-seven').removeClass('current');
    $('.step-eight').removeClass('current');
    $('.step-nine').removeClass('current');
    $("#UpdateButton").on("mouseover", function () {
        $('#avtex_currentstep').val('6');
    });

}

if (currentStage == "6") {
    var submissionId = $("#avtex_submission").val();
    $("div[data-name='Step1']").hide();
    $("div[data-name='Step2']").hide();
    $("div[data-name='Step3']").hide();
    $("div[data-name='Step4']").hide();
    $("div[data-name='Step5']").hide();
    $("div[data-name='Step6']").show();
    $("div[data-name='Step7']").hide();
    $("div[data-name='Step8']").hide();
    $("div[data-name='Step9']").hide();
    $('.step-one').removeClass('current');
    $('.step-two').removeClass('current');
    $('.step-three').removeClass('current');
    $('.step-four').removeClass('current');
    $('.step-five').removeClass('current');
    $('.step-six').addClass('current');
    $('.step-seven').removeClass('current');
    $('.step-eight').removeClass('current');
    $('.step-nine').removeClass('current');
    $("#UpdateButton").on("mouseover", function () {
        $('#avtex_currentstep').val('7');
    });
}

if (currentStage == "7") {
    $("div[data-name='Step1']").hide();
    $("div[data-name='Step2']").hide();
    $("div[data-name='Step3']").hide();
    $("div[data-name='Step4']").hide();
    $("div[data-name='Step5']").hide();
    $("div[data-name='Step6']").hide();
    $("div[data-name='Step7']").show();
    $("div[data-name='Step8']").hide();
    $("div[data-name='Step9']").hide();
    $('.step-one').removeClass('current');
    $('.step-two').removeClass('current');
    $('.step-three').removeClass('current');
    $('.step-four').removeClass('current');
    $('.step-five').removeClass('current');
    $('.step-six').removeClass('current');
    $('.step-seven').addClass('current');
    $('.step-eight').removeClass('current');
    $('.step-nine').removeClass('current');

    $("#UpdateButton").on("mouseover", function () {
        $('#avtex_currentstep').val('8');
    });
    $('.budget-category-button').show();
}

if (currentStage == "8") {
    $("div[data-name='Step1']").hide();
    $("div[data-name='Step2']").hide();
    $("div[data-name='Step3']").hide();
    $("div[data-name='Step4']").hide();
    $("div[data-name='Step5']").hide();
    $("div[data-name='Step6']").hide();
    $("div[data-name='Step7']").hide();
    $("div[data-name='Step8']").show();
    $("div[data-name='Step9']").hide();
    $('.step-one').removeClass('current');
    $('.step-two').removeClass('current');
    $('.step-three').removeClass('current');
    $('.step-four').removeClass('current');
    $('.step-five').removeClass('current');
    $('.step-six').removeClass('current');
    $('.step-seven').removeClass('current');
    $('.step-eight').addClass('current');
    $('.step-nine').removeClass('current');

    $("#avtex_documents").parents('tr').hide();
    
    setAddFilesDialogue();
    $('table[data-name="document_templates"]').parents('div').first().addClass('doc-table')
    $('table[data-name="document_templates"]').after("<div id='doctemplate' class='doc-title'><h3>EZ-BAA Document Templates</h3></div>")
    var link1 = "<li><a href='../EZBAA_Cost_And_Pricing_Template.xlsx' target='_blank'>EZ-BAA Cost and Pricing Template</a></li>";
    //  var link2 = "<li><a href='../EZBAA_ROM_Template.docx' target='_blank'>EZ-BAA ROM Template</a></li>";
    //  var link3 = "<li><a href='../EZBAA_Sample_Invoice_Request.pdf' target='_blank'>EZ-BAA Sample Invoice Request</a></li>";
    //  var link4 = "<li><a href='../EZBAA_Sample_Cost_Estimate.pdf' target='_blank'>EZ-BAA Sample Cost Estimate</a></li>";
    var link5 = "<li><a href='../ATTACHMENT 1 - Statement of Work.docx' target='_blank'>EZ-BAA SOW Template</a></li>";
    //  var link6 = "<li><a href='../DRIVe_Therapeutic_WBS_Reference_Template.pdf' target='_blank'>DRIVe Therapeutic WBS Reference Template</a></li>";
    //  var link7 = "<li><a href='../DRIVe_Diagnostics_and_Device_WBS_Reference_Template.pdf' target='_blank'>DRIVe Diagnostics and Device WBS Reference Template</a></li>";
    $("#doctemplate").after("<div id='templatelink'><ul>" + link1 + link5 + "</ul></div>");
    var docTitle = "<div id='uploadtitle' class='doc-title'><h3>Upload Documents<span class='fieldError'>*</span></h3>The EZ-BAA Cost and Pricing Proposal and EZ-BAA Statement of Work (SOW) are required as a part of the EZ-BAA Submission. Any additional attachments, such as relevant publication and graphs, are for supplementary information only and may not be reviewed. ";
    docTitle += "<p>Only file types listed below are allowed:</p> <ul><li>PDF</li><li>XLS (and XLSX)</li><li>DOC (and DOCX)</li><li>XLT (and XLTX)</li><li>DOT (and DOTX)</li><li>Image Files (PNG, JPEG, GIF, BMP)</li><li>PPT (and PPTX)</li></ul>";
    docTitle += ("</div>");
    $("#templatelink").after(docTitle);

    $('fieldset:visible legend').hide();
    $("#UpdateButton").on("mouseover", function () {
        $('#avtex_currentstep').val('9');
    });
}

if (currentStage == "9") {
    $("#WebResource_NewSubmissionOptions").hide();
    $("div[data-name='Step1']").show();
    $("div[data-name='Step2']").show();
    $("div[data-name='Step3']").show();
    $("div[data-name='Step4']").show();
    $("div[data-name='Step5']").show();
    $("div[data-name='Step6']").show();
    $("div[data-name='Step7']").show();
    $("div[data-name='Step8']").show();
    $("div[data-name='Step9']").show();
    $('.step-one').removeClass('current');
    $('.step-two').removeClass('current');
    $('.step-three').removeClass('current');
    $('.step-four').removeClass('current');
    $('.step-five').removeClass('current');
    $('.step-six').removeClass('current');
    $('.step-seven').removeClass('current');
    $('.step-eight').removeClass('current');
    $('.step-nine').addClass('current');

    $('#avtex_technicalpoc').parents('.input-group').after("<a href='#' id='new_poc_link' target='popup' onclick=\"window.open('../new-technical-poc','popup','width=600,height=480'); return false;\">Add Technical POC</a>");
    
    countWordDescriptionFields();
    $("#avtex_name").change(titleOnChange);
    $("#avtex_costshareamount").change(amountOnChage);
    $("#avtex_amountrequestedfromdrive").change(amountOnChage);
    setAddFilesDialogue();
    contact_setFieldsOnChanage();
    funding_setFieldsOnChanage();
    organization_setFieldsOnChanage();
    var submissionMsg = $("#avtex_submitforreview_label").text();
    $("#avtex_submitforreview_label")[0].innerHTML = submissionMsg;
    $("#avtex_documents_label").attr("class", "custom-section");
    $('#UpdateButton').hide();
    $(".submit-button").hide();
    setRequiredFieldsTab9();
    setCurrencyField("avtex_amountrequestedfromdrive");
    setCurrencyField("avtex_costshareamount");
    addMaskNumber('avtex_amountrequestedfromdrive');
    addMaskNumber('avtex_costshareamount');
    $('#avtex_updatesubmission').val('1');
    $("#avtex_submittedbycontactid").empty();
    $("#avtex_submittedbycontactid").append($('<option></option>').attr('value', '').text(''));
    $("#avtex_submittedbycontactid").append($('<option></option>').attr('value', userid).text('{{ user.fullname}}'));
    $("#avtex_submitforreview").change(validateSubmission);
    $(window).scrollTop($('#pack_0').offset().top);
}

function clearRequiredFields() {
    makeNotRequired("avtex_name");
    makeNotRequired("avtex_primarycontact");
    makeNotRequired("avtex_technicalpoc");
    makeNotRequired("avtex_hadmarketresearchcall");
    makeNotRequired("avtex_proposaldescription");
    makeNotRequired("avtex_amountrequestedfromdrive");
    makeNotRequired("avtex_costshareamount");
    makeNotRequired("avtex_fundingsource");
    makeNotRequired("avtex_fundingsource_otherhhstext");
    makeNotRequired("avtex_fundingsource_dod_otherdodtext");
    makeNotRequired("avtex_fundingsource_otherdepartmenttext");
    makeNotRequired("avtex_proposedperiodofperformancestartdate");
    makeNotRequired("avtex_proposedperiodsofperformanceenddate");
    makeNotRequired("avtex_documents");
    makeNotRequired("avtex_keypersonnel");
    makeNotRequired("avtex_keyorganizations");

    makeNotRequired("avtex_organization");
    makeNotRequired("avtex_hascurrentbardacontractdate");   
    makeNotRequired("avtex_primaryworksitestreet1");
    makeNotRequired("avtex_primaryworksitecity");
    makeNotRequired("avtex_primaryworksitestateprovince");
    makeNotRequired("avtex_primaryworksitezippostalcode");
    makeNotRequired("avtex_primaryworksitecountry");    
    makeNotRequired("avtex_organizationtype");
    makeNotRequired("avtex_annualrevenue");
    makeNotRequired("avtex_numberofemployees");
    makeNotRequired("avtex_minorityownedbusiness");  
    makeNotRequired("avtex_veteranownedbusiness");
    makeNotRequired("avtex_womanownedbusiness");  
    makeNotRequired("avtex_othersocioeconomicstatus");
    makeNotRequired("avtex_organizationlegaltype");    
    //makeNotRequired("avtex_hasdriveappliedoptions");
    makeNotRequired("avtex_registeredsam");
    //makeNotRequired("avtex_duns");
    //makeNotRequired("avtex_cage");
    makeNotRequired("avtex_samueiuniqueentityidentifier");
   
}
function validateSubmission() {

    clearRequiredFields();
    var target = $("#avtex_submitforreview").prop('checked'); //$('#avtex_submitforreview option:selected').val();
    if (target == false) {
        $('#UpdateButton').hide();
        $(".submit-button").hide();
        $(".save-button").show();
        $("#avtex_submissionstatus").val('857220005');
        $("#avtex_submittedbycontactid option")[1].selected = false;
        if ($("#submittedby").length == 0) {
            $("#avtex_submittedbycontactid").before("<label id='submittedby'></label>");
        }
        else {
            $("#submittedby").text("");
        }
        $("#avtex_submitteddate_datepicker_description")[0].value = "";
        $("#avtex_submitteddate")[0].value = "";
        localStorage.removeItem('saveclose');

    } else {
        // $('#UpdateButton').show();
        $(".submit-button").show();
        $(".save-button").hide();
        makeRequired("avtex_name");
        makeRequired("avtex_primarycontact");
        makeRequired("avtex_technicalpoc");
        addFieldLengthValidation("avtex_proposaldescription", "Proposal Description", 100);
        makeRequired("avtex_hadmarketresearchcall");
        makeRequired("avtex_proposaldescription");
        makeRequired("avtex_amountrequestedfromdrive");
        makeRequired("avtex_costshareamount");
        makeRequired("avtex_proposedperiodofperformancestartdate");
        makeRequired("avtex_proposedperiodsofperformanceenddate");
        makeRequiredSubgrid("KeyPersonnel","avtex_keypersonnel","Please provide a list of key personnel that would be involved in this project, if awarded");
        makeRequiredSubgrid("KeyOrganizations","avtex_keyorganizations","Key Organizations");
        
         if ($("#avtex_priorgovernmentawards3years input[type='radio']:checked").val() == 1) {//true
            makeRequired("avtex_contractorgrantname");
            makeRequired("avtex_governmententities");
        }
        var govEnt = $("#avtex_governmententities").val();
        var govSubType = $("#avtex_governmententitiessubtype").val();
        if (govEnt == "4a6a28bc-475a-e911-a971-001dd800d5b0"){ //DoD
            makeRequired("avtex_governmententitiessubtype");
            if (govSubType == "c20934f0-6195-ea11-a811-001dd801892c"){
                makeRequired("avtex_othergovernmententities");
            }
        }
        else if (govEnt == "566a28bc-475a-e911-a971-001dd800d5b0" || govEnt == "626a28bc-475a-e911-a971-001dd800d5b0") {
            makeRequired("avtex_othergovernmententities");
        }

        if ($("#avtex_hascurrentbardacontract input[type='radio']:checked").val() == 1) {//true
            makeRequired("avtex_hascurrentbardacontractdate");
        }
     
        makeRequired("avtex_fundingsource");
        if ($('#avtex_fundingsource_otherhhs').is(":checked")) {
            makeRequired("avtex_fundingsource_otherhhstext");
        }

        if ($('#avtex_fundingsource_dod_otherdod').is(":checked")) {
            makeRequired("avtex_fundingsource_dod_otherdodtext");
        }

        if ($('#avtex_fundingsource_otherdepartment').is(":checked")) {
            makeRequired("avtex_fundingsource_otherdepartmenttext");
        }
        //Stage 2
        makeRequired("avtex_organization");
        //makeRequired("avtex_primaryworksitestreet1");
        //makeRequired("avtex_primaryworksitecity");
        //makeRequired("avtex_primaryworksitestateprovince");
       // makeRequired("avtex_primaryworksitezippostalcode");
        //makeRequired("avtex_primaryworksitecountry");   
        makeRequired("avtex_organizationtype");
        if ($("#avtex_organizationtype option:selected").text().toLowerCase().indexOf("other") > -1) {
            makeRequired("avtex_otherorganizationtype");
        }
        makeRequired("avtex_annualrevenue");
        makeRequired("avtex_numberofemployees");
        makeRequired("avtex_minorityownedbusiness");  
        makeRequired("avtex_veteranownedbusiness");
        makeRequired("avtex_womanownedbusiness");  
        makeRequired("avtex_othersocioeconomicstatus");
        makeRequired("avtex_registeredsam");
        //addValidationDUNS();
        if ($("#avtex_registeredsam input[type='radio']:checked").val() == 1) {//yes
            //makeRequired("avtex_duns");
            //makeRequired("avtex_cage");
            makeRequired("avtex_samueiuniqueentityidentifier");
        }
        else {
            //makeNotRequired("avtex_duns");
            //makeNotRequired("avtex_cage");
            makeNotRequired("avtex_samueiuniqueentityidentifier");
        }
        
        makeRequired("avtex_organizationlegaltype");  
        if ($("#avtex_organizationlegaltype option:selected").text().toLowerCase().indexOf("other") > -1) {
            makeRequired("avtex_organizationlegaltypenote");
        }
         //makeRequired("avtex_hasdriveappliedoptions");  

        addValidationBudget_CompanyAmount();
        addValidationBudget_DriveAmount();
        addValidationSubContractors_DriveAmount();
        addValidationSubContractors_CompanyAmount();
        
        makeRequiredSharepointSubgrid("SPDocuments","avtex_documents","Documents");
        $("#avtex_submittedbycontactid option")[1].selected = true;
        var user = '{{ user.fullname}}';
        if ($("#submittedby").length == 0) {
            $("#avtex_submittedbycontactid").before("<label id='submittedby'>" + user + "</label>");
        }
        else {
            $("#submittedby").text(user);
        }
        $("#avtex_submissionstatus").val('1');
        $("#avtex_submitteddate_datepicker_description")[0].value = getTodayDate("mdy");
        $("#avtex_submitteddate")[0].value = getTodayDate();
        //localStorage.setItem('saveclose', '1');
    }
}
$(function () {

    if ($('#avtex_proposaldescription').val() != "") {
        var nbrWord = getWordCount($('#avtex_proposaldescription').val());
        $('span#word_count5').html(nbrWord);
    }
    $('#avtex_proposaldescription').keyup(function () {
        var text = $(this).val();
        var nbrWord = getWordCount(text);
        setWordCount('span#word_count5', nbrWord, 100);
    });
});


function getWordCount(text) {
    var nbrWord = 0;
    var textString = text.replace(/\s/g, ' ').split(' ');
    for (i = 0; i < textString.length; i++) {
        if (textString[i].length > 0) nbrWord++;
    }
    return nbrWord;
}

function setWordCount(id, nbrWord, limit) {
    $(id).html(nbrWord);
    if (nbrWord > limit) {
        $(id).attr('class', 'badge alert-danger');
    }
    else {
        $(id).attr('class', 'badge alert-success');
    }
}

function callParent(id, name) {
    if (name != null){
    $("#avtex_technicalpoc_name").attr("value", name);
    }
    if (id != null){
    $("#avtex_technicalpoc").attr("value", id);
    }
    $("#avtex_technicalpoc_entityname").attr("value", "contact");
}

function countWordDescriptionFields() {
    $('#avtex_proposaldescription').before("<span id='word_count5' class='badge alert-success'>0</span> words</p>");

    text = $('#avtex_proposaldescription').val();
    nbrWord = getWordCount(text);
    setWordCount('span#word_count5', nbrWord, 100);
}

function addFieldLengthValidation(name, labelname, length) {

    var fieldName = name;
    var Requiredvalidator = document.createElement("span");
    Requiredvalidator.style.display = "none";
    Requiredvalidator.id = "RequiredFieldValidatorLength" + fieldName;// + "Validator";
    Requiredvalidator.controltovalidate = fieldName;
    Requiredvalidator.errormessage =
         "&lt;a href='#" +
         fieldName +
         "_label'&gt;" +
         labelname + " exceeds a limit of " + length + " words.&lt;/a&gt;";
    Requiredvalidator.initialvalue = "";
    Requiredvalidator.evaluationfunction = function () {
        var text = $("#" + fieldName).val();
        var nbrWord = 0;
        var textString = text.replace(/\s/g, ' ').split(' ');
        for (i = 0; i < textString.length; i++) {
            if (textString[i].length > 0) nbrWord++;
        }
        if (nbrWord > length) {
             $("#" + fieldName + "_label").addClass("required-error");
            return false;
        } else {
             $("#" + fieldName + "_label").removeClass("required-error");
            return true;
        }

    };

    Page_Validators.push(Requiredvalidator);
}

function addValidationDUNS() {
    var fieldName = "avtex_duns";
    var Requiredvalidator = document.createElement("span");
    Requiredvalidator.style.display = "none";
    Requiredvalidator.id = "RequiredFieldValidator" + fieldName;// + "Validator";
    Requiredvalidator.controltovalidate = fieldName;
    Requiredvalidator.errormessage =
         "&lt;a href='#" +
         fieldName +
         "_label'&gt;" +
         "Invalid DUNS code. Only 9 digit numerical number is allowed.&lt;/a&gt;";
    Requiredvalidator.initialvalue = "";
    Requiredvalidator.evaluationfunction = function () {
        var numbers = /^[0-9]+$/;
        var value = $("#" + fieldName).val();
        if ((value.match(numbers) && value.length == 9) || value.length == 0) {
               $("#" + fieldName + "_label").removeClass("required-error");
            return true;
        } else {
               $("#" + fieldName + "_label").addClass("required-error");
            return false;
        }

    };

    Page_Validators.push(Requiredvalidator);
}

function setRequiredFieldsTab9() {
    setRequiredFieldsTab3();
    setRequiredFieldsTab4();
    setRequiredFieldsTab8();
}
function setRequiredFieldsTab2() {
    markRequiredField("avtex_primaryworksitestreet1");
    markRequiredField("avtex_primaryworksitecity");
    markRequiredField("avtex_primaryworksitestateprovince");
    markRequiredField("avtex_primaryworksitezippostalcode");
    markRequiredField("avtex_primaryworksitecountry");    
    markRequiredField("avtex_registeredsam");
    //markRequiredField("avtex_hasdriveappliedoptions");
 //   markRequiredField("avtex_naicscodeid");
    markRequiredField("avtex_organizationtype");
    markRequiredField("avtex_annualrevenue");
    markRequiredField("avtex_numberofemployees");
    markRequiredField("avtex_minorityownedbusiness");  
    markRequiredField("avtex_veteranownedbusiness");
    markRequiredField("avtex_womanownedbusiness");  
    markRequiredField("avtex_othersocioeconomicstatus");
    markRequiredField("avtex_organizationlegaltype");    
}
function setRequiredFieldsTab4() {
    markRequiredField("avtex_fundingsource");
}

function setRequiredFieldsTab3() {
    markRequiredField("avtex_name");
    markRequiredField("avtex_technicalpoc");
    markRequiredField("avtex_costshareamount");
    markRequiredField("avtex_amountrequestedfromdrive");
    markRequiredField("avtex_primarycontact");
    markRequiredField("avtex_proposedperiodofperformancestartdate");
    markRequiredField("avtex_proposedperiodsofperformanceenddate");
    markRequiredField("avtex_hadmarketresearchcall");
    markRequiredField("avtex_proposaldescription");
    markRequiredField("avtex_keypersonnel");
    markRequiredField("avtex_keyorganizations");
}

function setRequiredFieldsTab8(){
    markRequiredField("avtex_documents");
}
function getTodayDate(format) {
    var today = new Date();
    var dd = today.getDate();
    var mm = today.getMonth() + 1;
    var yyyy = today.getFullYear();
    if (format == "mdy") {
        return today.toLocaleDateString();
    }
    else {
        return today.toString("yyyy-MM-dd") + 'T12:00:00.0000000Z';
    }
}

function funding_setFieldsOnChanage() {
    $("#avtex_fundingsource").hide();
    //$("#avtex_fundingsource_label").attr("class", "custom-section");
    $("#avtex_fundingsource_label").attr("style", "margin-left:-30px");
    $('table[data-name="fundingsource"]').attr("style", "margin-left:30px");


    $("#avtex_fundingsource_otherhhs").change(onOtherHHSOnChange);
    onOtherHHSOnChange();
    $("#avtex_fundingsource_dod_otherdod").change(onOtherDODOnChange);
    onOtherDODOnChange();
    $("#avtex_fundingsource_otherdepartment").change(onOtherDepartmentOnChange);
    onOtherDepartmentOnChange();

    $("input[id*='avtex_fundingsource_']").change(setFundingSource);
    $("#avtex_fundingsource_nousgovernmentfunding").change(setNoGovFundingSource);

    $("#avtex_fundingsource_dod_darpa").before("<span class='indent'>&nbsp;</span>");
    $("#avtex_fundingsource_dod_dtra").before("<span class='indent'>&nbsp;</span>");
    $("#avtex_fundingsource_dod_dha").before("<span class='indent'>&nbsp;</span>");
    $("#avtex_fundingsource_dod_otherdod").before("<span class='indent'>&nbsp;</span>");
    $("#avtex_fundingsource_dod_otherdodtext").before("<span class='indent'>&nbsp;</span>");
    $('table[data-name="fundingsource"]').attr("style", "margin-left:30px");

    $("#avtex_hascurrentbardacontract").change(hasCurrentBARDAContractOnChange);
    hasCurrentBARDAContractOnChange();

    $("#avtex_priorgovernmentawardsboolean").change(hasPriorGovernmentAwardsOnChange);
    hasPriorGovernmentAwardsOnChange();

    $("#avtex_priorgovernmentawards3years").change(hasPriorGovernmentAwards3YearsOnChange);
    hasPriorGovernmentAwards3YearsOnChange();

    $("#avtex_governmententities").change(governmentEntitiesOnChange);
    governmentEntitiesOnChange();

    $("#avtex_governmententitiessubtype").change(governmentEntitiesSubTypeOnChange);
    governmentEntitiesSubTypeOnChange();
}
function hasPriorGovernmentAwardsOnChange() {
    if ($("#avtex_priorgovernmentawardsboolean input[type='radio']:checked").val() == 1) {//true
        $("#avtex_priorgovernmentawards3years").parents('td').show();
    }
    else {
        $("#avtex_priorgovernmentawards3years").parents('td').hide();
        $("#avtex_priorgovernmentawards3years_0").prop("checked", true);
    }
    hasPriorGovernmentAwards3YearsOnChange();
}

function hasPriorGovernmentAwards3YearsOnChange() {
    if ($("#avtex_priorgovernmentawards3years input[type='radio']:checked").val() == 1) {//true
        $("#avtex_contractorgrantname").parents('td').show();
        $("#avtex_governmententities").parents('td').show();
        markRequiredField("avtex_contractorgrantname");
        markRequiredField("avtex_governmententities");
        governmentEntitiesOnChange();
        /*$("#avtex_governmententitiessubtype").parents('td').hide();
        $("#avtex_othergovernmententities").parents('td').hide();
        markNotRequiredField("avtex_governmententitiessubtype");
        markNotRequiredField("avtex_othergovernmententities");*/


    }
    else {
        $("#avtex_contractorgrantname").parents('td').hide();
        $("#avtex_governmententities").parents('td').hide();
        $("#avtex_governmententitiessubtype").parents('td').hide();
        $("#avtex_othergovernmententities").parents('td').hide();
        markNotRequiredField("avtex_contractorgrantname");
        markNotRequiredField("avtex_governmententities");
        markNotRequiredField("avtex_governmententitiessubtype");
        markNotRequiredField("avtex_othergovernmententities");
        $("#avtex_othergovernmententities").val("");
        $("#avtex_governmententitiessubtype").val("");
        $("#avtex_governmententities").val("");
        $("#avtex_contractorgrantname").val("");
    }
}

function governmentEntitiesOnChange() {
    var govEnt = $("#avtex_governmententities").val();
    if (govEnt == "4a6a28bc-475a-e911-a971-001dd800d5b0") //DoD
    {
        $("#avtex_governmententitiessubtype").parents('td').show(); 
        markRequiredField("avtex_governmententitiessubtype");
       /* $("#avtex_othergovernmententities").parents('td').hide();
        markNotRequiredField("avtex_othergovernmententities");
        $("#avtex_othergovernmententities").val("");*/
    }
    else if (govEnt == "566a28bc-475a-e911-a971-001dd800d5b0" || govEnt == "626a28bc-475a-e911-a971-001dd800d5b0") { //Other Department or HHS Other
        $("#avtex_othergovernmententities").parents('td').show();
        $("#avtex_governmententitiessubtype").parents('td').hide();
        markRequiredField("avtex_othergovernmententities");
        markNotRequiredField("avtex_governmententitiessubtype");
    }
    else {
        $("#avtex_governmententitiessubtype").parents('td').hide();
        $("#avtex_othergovernmententities").parents('td').hide();
        markNotRequiredField("avtex_governmententitiessubtype");
        markNotRequiredField("avtex_othergovernmententities");
        $("#avtex_othergovernmententities").val("");
    }

     governmentEntitiesSubTypeOnChange();
}
function governmentEntitiesSubTypeOnChange() {
    var govSubType = $("#avtex_governmententitiessubtype").val();
    var govEnt = $("#avtex_governmententities").val();
    if (govSubType == "c20934f0-6195-ea11-a811-001dd801892c" || govEnt == "566a28bc-475a-e911-a971-001dd800d5b0" || govEnt == "626a28bc-475a-e911-a971-001dd800d5b0") //Other DoD
    {
        $("#avtex_othergovernmententities").parents('td').show();
        markRequiredField("avtex_othergovernmententities");
    }
    else {
        $("#avtex_othergovernmententities").parents('td').hide();
        markNotRequiredField("avtex_othergovernmententities");
        $("#avtex_othergovernmententities").val("");
    }
}

function onOtherHHSOnChange() {
    if ($('#avtex_fundingsource_otherhhs').is(":checked")) {
        $("#avtex_fundingsource_otherhhstext").parents('td').show();
        markRequiredField("avtex_fundingsource_otherhhstext");
    }
    else {
        $("#avtex_fundingsource_otherhhstext").parents('td').hide();
        markNotRequiredField("avtex_fundingsource_otherhhstext");
    }
}

function onOtherDODOnChange() {
    if ($('#avtex_fundingsource_dod_otherdod').is(":checked")) {
        $("#avtex_fundingsource_dod_otherdodtext").parents('td').show();
        markRequiredField("avtex_fundingsource_dod_otherdodtext");
    }
    else {
        $("#avtex_fundingsource_dod_otherdodtext").parents('td').hide();
        markNotRequiredField("avtex_fundingsource_dod_otherdodtext");
    }
}

function onOtherDepartmentOnChange() {
    if ($('#avtex_fundingsource_otherdepartment').is(":checked")) {
        $("#avtex_fundingsource_otherdepartmenttext").parents('td').show();
        markRequiredField("avtex_fundingsource_otherdepartmenttext");
    }
    else {
        $("#avtex_fundingsource_otherdepartmenttext").parents('td').hide();
        markNotRequiredField("avtex_fundingsource_otherdepartmenttext");
    }
}

function contact_setFieldsOnChanage() {
    $("#avtex_referralsource_driveaccelerator_label").hide();
    $("#avtex_referralsource_scientificconferencetext_label").hide();
    $("#avtex_referralsource_scientificpublicationtext_label").hide();
    onDriveAcceleratorOnChange();
    onScientificConferenceOnChange();
    onScientificPublicationOnChange();
    contactTypeOnChange();

    $("#avtex_referralsource_label").attr("class", "custom-section");
    $('table[data-name="referral"]').attr("style", "margin-left:30px");
    $("#avtex_referralsource").hide();

}

function organization_setFieldsOnChanage() {
    $("#avtex_organizationlegaltype").change(onOrganizationLegalTypeChange);
    onOrganizationLegalTypeChange();

    $("#avtex_organizationtype").change(onOrganizationTypeChange);
    onOrganizationTypeChange();

    //$("#avtex_hasdriveappliedoptions").change(onHasDriveAppliedOptionsChange);

    $("#avtex_registeredsam").change(samregisteredOnChange);
    samregisteredOnChange();
}
function onHasDriveAppliedOptionsChange() {
    if ($("#avtex_hasdriveappliedoptions").val() == 1) {//yes
        $("#avtex_hasdriveapplied").val('1');
    }
    else if ($("#avtex_hasdriveappliedoptions").val() == 2) {//no
        $("#avtex_hasdriveapplied").val('0');
    }
}
function samregisteredOnChange() {
    if ($("#avtex_registeredsam input[type='radio']:checked").val() == 1 /*&& $("#avtex_registeredsam").prop("required") == true*/) {
        makeRequired("avtex_samueiuniqueentityidentifier");
        markRequiredField("avtex_samueiuniqueentityidentifier");
        //makeRequired("avtex_duns");
        //makeRequired("avtex_cage");
        //markRequiredField("avtex_duns");
        //markRequiredField("avtex_cage");
    }
    else {
        makeNotRequired("avtex_samueiuniqueentityidentifier");
        markNotRequiredField("avtex_samueiuniqueentityidentifier");
        //makeNotRequired("avtex_duns");
        //makeNotRequired("avtex_cage");
        //markNotRequiredField("avtex_duns");
        //markNotRequiredField("avtex_cage");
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

function contactTypeOnChange() {
    if ($('#avtex_contacttype').val() == "a67800be-dc5b-e911-a96e-001dd80081ad") {
        $("#avtex_contacttypenote").parents('td').show();
    }
    else {
        $("#avtex_contacttypenote").parents('td').hide();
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

function hasCurrentBARDAContractOnChange() {
    if ($("#avtex_hascurrentbardacontract input[type='radio']:checked").val() == 1) {//true
        $("#avtex_hascurrentbardacontractdate").parents('td').show();
        $("#avtex_hascurrentbardacontractpopenddate").parents('td').show();
        $("#avtex_hascurrentbardacontracttotalvalue").parents('td').show();
    }
    else {
        $("#avtex_hascurrentbardacontractdate").parents('td').hide();
        $("#avtex_hascurrentbardacontractpopenddate").parents('td').hide();
        $("#avtex_hascurrentbardacontracttotalvalue").parents('td').hide();
    }
}

function addValidationBudget_CompanyAmount() {
    var costshareamount = $("#avtex_costshareamount").val();
    costshareamount = costshareamount.replace(/[^\w\s.]/gi, '').replace('US', '');
    var costshareamountFloat = parseFloat(costshareamount);
    var bcCompanyAmount = $("#sum-company").val();
    bcCompanyAmount = bcCompanyAmount.replace(/[^\w\s.]/gi, '').replace('US', '');
    var bcCompanyAmountFloat = parseFloat(bcCompanyAmount);

    var fieldName = "avtex_costshareamount";
    var Requiredvalidator = document.createElement("span");
    Requiredvalidator.style.display = "none";
    Requiredvalidator.id = "RequiredFieldValidator" + fieldName;// + "Validator";
    Requiredvalidator.controltovalidate = fieldName;
    Requiredvalidator.errormessage =
          "&lt;a href='#BudgetCategories'&gt;" +
         "The sum of budgetary information for Company Cost doesn't equal the Cost-share Amount.&lt;/a&gt;";
    Requiredvalidator.initialvalue = "";
    Requiredvalidator.evaluationfunction = function () {
        if (costshareamountFloat != bcCompanyAmountFloat) {
            $("#WebResource_budgetTotals").contents().find("td#budgetSummary_companyCost").addClass("required-error");
            return false;
        }
        else {
            $("#WebResource_budgetTotals").contents().find("td#budgetSummary_companyCost").removeClass("required-error");
            return true;
        }

    };

    Page_Validators.push(Requiredvalidator);
}
function addValidationBudget_DriveAmount() {
    var driveamount = $("#avtex_amountrequestedfromdrive").val();
    driveamount = driveamount.replace(/[^\w\s.]/gi, '').replace('US', '');
    var driveamountFloat = parseFloat(driveamount);

    var bcDriveAmount = $("#sum-drive").val();
    bcDriveAmount = bcDriveAmount.replace(/[^\w\s.]/gi, '').replace('US', '');
    var bcDriveAmountFloat = parseFloat(bcDriveAmount);

    var fieldName = "avtex_amountrequestedfromdrive";
    var Requiredvalidator = document.createElement("span");
    Requiredvalidator.style.display = "none";
    Requiredvalidator.id = "RequiredFieldValidator" + fieldName;// + "Validator";
    Requiredvalidator.controltovalidate = fieldName;
    Requiredvalidator.errormessage =
         "&lt;a href='#BudgetCategories'&gt;" +
         "The sum of budgetary information for DRIVe Funding Amount doesn't equal the Amount requested from DRIVe.&lt;/a&gt;";
    Requiredvalidator.initialvalue = "";
    Requiredvalidator.evaluationfunction = function () {
        if (driveamountFloat != bcDriveAmountFloat) {
            $("#WebResource_budgetTotals").contents().find("td#budgetSummary_driveCost").addClass("required-error");
            return false;
        }
        else {
            $("#WebResource_budgetTotals").contents().find("td#budgetSummary_driveCost").removeClass("required-error");
            return true;
        }

    };

    Page_Validators.push(Requiredvalidator);
}

function addValidationSubContractors_DriveAmount() {
    var driveamount = $("#avtex_amountrequestedfromdrive").val();
    driveamount = driveamount.replace(/[^\w\s.]/gi, '').replace('US', '');
    var driveamountFloat = parseFloat(driveamount);

    var scDriveAmount = $("#sum-subcontractors-drive").val();
    scDriveAmount = scDriveAmount.replace(/[^\w\s.]/gi, '').replace('US', '');
    var scDriveAmountFloat = parseFloat(scDriveAmount);

    var fieldName = "avtex_amountrequestedfromdrive";
    var Requiredvalidator = document.createElement("span");
    Requiredvalidator.style.display = "none";
    Requiredvalidator.id = "RequiredFieldValidator" + fieldName;// + "Validator";
    Requiredvalidator.controltovalidate = fieldName;
    Requiredvalidator.errormessage =
         "&lt;a href='#Subcontractors'&gt;" +
         "The sum of subcontractor information for DRIVe Funding Amount doesn't equal the Amount requested from DRIVe.&lt;/a&gt;";
    Requiredvalidator.initialvalue = "";
    Requiredvalidator.evaluationfunction = function () {
        if (driveamountFloat != scDriveAmountFloat) {
            $("#WebResource_subcontractorsBudgetTotals").contents().find("td#budgetSummary_driveCost").addClass("required-error");
            return false;
        }
        else {
            $("#WebResource_subcontractorsBudgetTotals").contents().find("td#budgetSummary_driveCost").removeClass("required-error");
            return true;
        }

    };

    Page_Validators.push(Requiredvalidator);
}

function addValidationSubContractors_CompanyAmount() {
    var costshareamount = $("#avtex_costshareamount").val();
    costshareamount = costshareamount.replace(/[^\w\s.]/gi, '').replace('US', '');
    var costshareamountFloat = parseFloat(costshareamount);
    var scCompanyAmount = $("#sum-subcontractors-company").val();
    scCompanyAmount = scCompanyAmount.replace(/[^\w\s.]/gi, '').replace('US', '');
    var scCompanyAmountFloat = parseFloat(scCompanyAmount);

    var fieldName = "avtex_costshareamount";
    var Requiredvalidator = document.createElement("span");
    Requiredvalidator.style.display = "none";
    Requiredvalidator.id = "RequiredFieldValidator" + fieldName;// + "Validator";
    Requiredvalidator.controltovalidate = fieldName;
    Requiredvalidator.errormessage =
         "&lt;a href='#Subcontractors'&gt;" +
         "The sum of subcontractor information for Company Cost doesn't equal the Cost-share Amount.&lt;/a&gt;";
    Requiredvalidator.initialvalue = "";
    Requiredvalidator.evaluationfunction = function () {
        if (costshareamountFloat != scCompanyAmountFloat) {
            $("#WebResource_subcontractorsBudgetTotals").contents().find("td#budgetSummary_companyCost").addClass("required-error");
            return false;
        }
        else {
            $("#WebResource_subcontractorsBudgetTotals").contents().find("td#budgetSummary_companyCost").removeClass("required-error");
            return true;
        }

    };

    Page_Validators.push(Requiredvalidator);
}

function showiFrameDoc() {
    var src = '../proposal-doc/?id=' + $("#avtex_submission").val();
    $("#SPDocuments").hide();
    $("#SPDocuments").after("<iframe id='frameDoc' src='" + src + "' style='border:none; width:120%; height:600px' ></iframe>");

}

function setAddFilesDialogue() {
    setTimeout(function () {
        $('button:contains("Add files")').before("<button class='addfiles-button btn-default btn' type='button'>Add Files</button>");
        $('button:contains("Add files")').hide();
        $(".addfiles-button").on("click", function () {
            checkFile();
        });
    }, 2000);
}

function checkFile() {
    if ($("#errorFileName").length > 0) {
        $("#errorFileName").hide();
    }
    if ($("#errorFileType").length > 0) {
        $("#errorFileType").hide();
    }
    $("input[type=file]").each(function (index, field) {
        if (field.files.length == 0) {
            alert('Please select file(s)');
        }
        else {
            var namePass = true;
            var typePass = true;
            for (var i = 0; i < field.files.length; i++) {
                const file = field.files[i];
                var name = file.name;
                var ext = name.split('.')[name.split('.').length - 1];
                var fileName = name.substring(0,name.length-(ext.length+1));
                if (containCharacters(fileName)){
                namePass = false;
                }
                
                if (ext.toUpperCase() != "PDF" && ext.toUpperCase() != "XLS" && ext.toUpperCase() != "XLSX" && ext.toUpperCase() != "DOC" && ext.toUpperCase() != "DOCX"
                && ext.toUpperCase() != "XLT" && ext.toUpperCase() != "XLTX" && ext.toUpperCase() != "DOT" && ext.toUpperCase() != "DOTX"
                && ext.toUpperCase() != "PNG" && ext.toUpperCase() != "JPG" && ext.toUpperCase() != "JPEG" && ext.toUpperCase() != "GIF" && ext.toUpperCase() != "BMP" && ext.toUpperCase() != "PPT" && ext.toUpperCase() != "PPTX") {
                    typePass = false;
                }
            }
            if (namePass && typePass) {
                $('button:contains("Add files")').click();
            }
            else {
                if (!namePass) {
                    if ($("#errorFileName").length > 0) {
                    $("#errorFileName").show();
                }
                else { 
                    var msg1 = "Applicant cannot use the following special characters when inputting this field value: ~ \" # % & * : < > ? / \ { | } !  $ ^ '";
                    $('div').find('.form-horizontal.add-file').before("<div id='errorFileName' class='alert alert-block alert-danger error clearfix'>" + msg1 + "</div>")
                }
                }

                if (!typePass) {
                if ($("#errorFileType").length > 0) {
                    $("#errorFileType").show();
                }
                else {
                    var msg2 = "Invalid file type. Only file types listed below are allowed: <ul><li>PDF</li><li>XLS (and XLSX)</li><li>DOC (and DOCX)</li><li>XLT (and XLTX)</li><li>DOT (and DOTX)</li><li>Image Files (PNG, JPEG, GIF, BMP)</li><li>PPT (and PPTX)</li></ul></ul><p>Files have a maximum upload limit of 100MB.</p>";
                    $('div').find('.form-horizontal.add-file').before("<div id='errorFileType' class='alert alert-block alert-danger error clearfix'>" + msg2 + "</div>")
                }
                }

            }
        }
    });
}

function setFundingSource() {
    console.log($(this));
    if ($("input[id*='avtex_fundingsource_']").is(":checked")) {
        $("#avtex_fundingsource").val('OK');
        if ($(this).attr('id') != "avtex_fundingsource_nousgovernmentfunding") {
            $("#avtex_fundingsource_nousgovernmentfunding").removeAttr('checked');
        }
    }
    else {
        $("#avtex_fundingsource").val('');
    }
}

function setNoGovFundingSource() {
    if ($("#avtex_fundingsource_nousgovernmentfunding").is(":checked")) {

        $("input[id*='avtex_fundingsource_']").each(function () {
            if ((($(this).is(":checked") && $(this).attr('type') == "checkbox") || ($(this).val() != "" && $(this).attr('type') == "text")) && $(this).attr('id') != "avtex_fundingsource_nousgovernmentfunding") {
                if ($(this).attr('type') == "checkbox") {
                    $(this).removeAttr('checked');
                }
                else if ($(this).attr('type') == "text") {
                    $(this).val('');
                }
            }
        });

    }
}

function markRequiredField(fieldName) {
    $("#" + fieldName)
        .closest(".control")
        .prevAll(".info")
        .addClass("required");
}

function markNotRequiredField(fieldName) {
    $("#" + fieldName)
        .closest(".control")
        .prevAll("info")
        .removeClass("required");
}

function setCurrencyField(fieldName) {
    var name = "#" + fieldName;
    if ($(name).parent()[0].innerHTML.indexOf('input-group') == -1) {
        $(name).parent().addClass('input-group');
        $(name).before('<span class="input-group-addon">US$</span>');
    }
}

function addMaskNumber(fieldname) {
    $("#" + fieldname + "").mask('000,000,000,000,000,000,000.00', { reverse: true });
}

$("div.control").find("[id*='avtex_proposedperiodofperformancestartdate']").parent().on("dp.change", function (e) {
    performanceDateOnChange();
});

$("div.control").find("[id*='avtex_proposedperiodsofperformanceenddate']").parent().on("dp.change", function (e) {
    performanceDateOnChange();
});

function performanceDateOnChange() {
    if ($("#avtex_durationinmonths").length > 0) {
        var month = "0";
        var startDate = $("#avtex_proposedperiodofperformancestartdate_datepicker_description").val();
        var endDate = $("#avtex_proposedperiodsofperformanceenddate_datepicker_description").val();

        if (startDate != "" && startDate != undefined && endDate != undefined && endDate != "") {
            var d1 = new Date(startDate);
            var d2 = new Date(endDate);
            var monthN = monthDiff(d1, d2);
            month = monthN.toString();
        }
        $("#avtex_durationinmonths").val(month);
    }
}

function monthDiff(d1, d2) {
    var months;
    months = (d2.getFullYear() - d1.getFullYear()) * 12;
    months -= d1.getMonth();
    months += d2.getMonth();
    return months <= 0 ? 0 : months;
}

function amountOnChage() {
    //debugger;
    var driveAmount = $("#avtex_amountrequestedfromdrive").val();
    var shareAmount = $("#avtex_costshareamount").val();
    if (driveAmount == "" && shareAmount == "") {
        $("#avtex_totalprojectcost").val("");
    }
    else {
        var total = 0;
        if (driveAmount != "" && shareAmount == "") {
            total = parseFloat(driveAmount.split(',').join('')).toLocaleString('en-US', { minimumFractionDigits: 2 });
        }
        else if (driveAmount == "" && shareAmount != "") {
            total = parseFloat(shareAmount.split(',').join('')).toLocaleString('en-US', { minimumFractionDigits: 2 });
        }
        else {
            var totalFloat = parseFloat(shareAmount.split(',').join('')) + parseFloat(driveAmount.split(',').join(''));
            total = totalFloat.toLocaleString('en-US', { minimumFractionDigits: 2 });
        }

        if ($("#avtex_totalprojectcost").val() != total) {
            $("#avtex_totalprojectcost").val(total);
        }

         if (shareAmount != null && shareAmount != ""  && total != 0){
        var contractorAmountNum = (parseFloat(shareAmount.split(',').join(''))/parseFloat(total.split(',').join('')))*100;
        var contractorAmount = contractorAmountNum.toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
        $("#avtex_contractorcontribution").val(contractorAmount);
        $("#avtex_contractorcontribution").parents('div.control').find('.text-muted').hide();
            }
    }
}
function onProductTypeOnChange(){
var productTypeId = $("#avtex_producttypeid").val();
if ($("#avtex_producttypeid option:selected").text().toLowerCase() == "other") {
    $("#avtex_otherproducttype").parents('td').show();
}
else {
     $("#avtex_otherproducttype").parents('td').hide();
}
}

function containCharacters(name){
    var pattern = /[.~"#%&\*:<>\?\/\\{|}!$^'\]\[+=]/
if(name.match(pattern)) {
 return true;
}
else{
    return false;
}
}

function titleOnChange(){
var title = $("#avtex_name").val();
if (containCharacters(title)){
    $("#avtex_name").val("");
    if ($("#titleError").length > 0){
$("#titleError").show();
    }
    else{$("#avtex_name").before("<span id='titleError' class='fieldError'>Applicant cannot use the following special characters when inputting this field value: ~ \" # % & * : < > ? / \ { | } ! $ ^ + = .'</span>");
}
}
else{
    if ($("#titleError").length > 0){
$("#titleError").hide();
    }
}

}

function makeRequiredSubgrid(subgrid, fieldName, labelDesc){
 try {
     //debugger;
        if ($("#" + fieldName) != undefined) {
            $("#" + fieldName).prop("required", true);
            var label = $("#" + fieldName + "_label").html();
            label = label.replace("*", "");
            // Create new validator
            var Requiredvalidator = document.createElement("span");
            Requiredvalidator.style.display = "none";
            Requiredvalidator.id = "RequiredFieldValidator" + fieldName;// + "Validator";
            Requiredvalidator.controltovalidate = fieldName;
            Requiredvalidator.errormessage =
              "&lt;a href='#" +
              fieldName +
              "_label'&gt;" + labelDesc +
              " is a required field.&lt;/a&gt;";
            Requiredvalidator.initialvalue = "";
            Requiredvalidator.evaluationfunction = function () {
                
                if ($("#" + subgrid).find('div.entity-grid.subgrid').find('div.view-empty.message').css("display") == "none") {
                        $("#" + fieldName + "_label").removeClass("required-error");
                        return true;
                    }
                    else {
                        $("#" + fieldName + "_label").addClass("required-error");
                        return false;
                    }
         
                
            };

            // Add the new validator to the page validators array:
            Page_Validators.push(Requiredvalidator);
        }
    } catch (error) {
        errorHandler(error);
    }
}

function makeRequiredSharepointSubgrid(subgrid, fieldName, labelDesc){
 try {
        if ($("#" + fieldName) != undefined) {
            $("#" + fieldName).prop("required", true);
            var label = $("#" + fieldName + "_label").html();
            label = label.replace("*", "");
            // Create new validator
            var Requiredvalidator = document.createElement("span");
            Requiredvalidator.style.display = "none";
            Requiredvalidator.id = "RequiredFieldValidator" + fieldName;// + "Validator";
            Requiredvalidator.controltovalidate = fieldName;
            Requiredvalidator.errormessage =
              "&lt;a href='#" +
              fieldName +
              "_label'&gt;At least one document must be added within the document upload section.&lt;/a&gt;";
            Requiredvalidator.initialvalue = "";
            Requiredvalidator.evaluationfunction = function () {
                
                if ($("#" + subgrid).find('div.subgrid.sharepoint-grid').find('div.sharepoint-empty.message').css("display") == "none") {
                        $("#" + fieldName + "_label").removeClass("required-error");
                        return true;
                    }
                    else {
                        $("#" + fieldName + "_label").addClass("required-error");
                        return false;
                    }
         
                
            };
            // Add the new validator to the page validators array:
            Page_Validators.push(Requiredvalidator);
        }
    } catch (error) {
        errorHandler(error);
    }
}