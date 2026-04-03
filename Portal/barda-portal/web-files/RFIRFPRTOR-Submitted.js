
var currentStep = $('#avtex_currentstep').val();
$(document).ready(function () {
    var pageTitle = "";
    if ($("#avtex_opportunitytype_name").val() == "RFI") {
        pageTitle = 'Request for Information : ' + $("#avtex_name").val();
        
        var docTitle = "<div id='uploadtitle' class='doc-title'><h3>Upload Documents</h3>Upload any additional documents below.  Make sure to review the posted RFI to include all requested information.";
        docTitle += "</br></br>Only file types listed below are allowed:<ul><li>PDF</li><li>XLS (and XLSX)</li><li>DOC (and DOCX)</li><li>XLT (and XLTX)</li><li>DOT (and DOTX)</li><li>Image Files (PNG, JPEG, GIF, BMP)</li><li>PPT (and PPTX)</li></ul>";
        docTitle += "<p>Files have a maximum upload limit of 100MB.</p>"
        docTitle += ("</div>");
        $('table[data-name="document_templates"]').after(docTitle);
        $('fieldset:visible legend').hide();
    }
    else if($("#avtex_opportunitytype_name").val() == "RFP") 
    {
        pageTitle = 'Request for Proposal : ' + $("#avtex_name").val();

        var docTitle = "<div id='uploadtitle' class='doc-title'><h3>Upload Documents</h3>Upload any additional documents below.  Make sure to review the posted RFI to include all requested information.";
        docTitle += "</br></br>Only file types listed below are allowed:<ul><li>PDF</li><li>XLS (and XLSX)</li><li>DOC (and DOCX)</li><li>XLT (and XLTX)</li><li>DOT (and DOTX)</li><li>Image Files (PNG, JPEG, GIF, BMP)</li><li>PPT (and PPTX)</li></ul>";
        docTitle += "<p>Files have a maximum upload limit of 100MB.</p>"
        docTitle += ("</div>");
        $('table[data-name="document_templates"]').after(docTitle);
        $('fieldset:visible legend').hide();
       
    }
    else if($("#avtex_opportunitytype_name").val() == "RTOR") 
    {
        pageTitle = 'Request for Task Order Response : ' + $("#avtex_name").val();
        
        var docTitle = "<div id='uploadtitle' class='doc-title'><h3>Upload Documents</h3>Upload any additional documents below.  Make sure to review the posted RFI to include all requested information.";
        docTitle += "</br></br>Only file types listed below are allowed:<ul><li>PDF</li><li>XLS (and XLSX)</li><li>DOC (and DOCX)</li><li>XLT (and XLTX)</li><li>DOT (and DOTX)</li><li>Image Files (PNG, JPEG, GIF, BMP)</li><li>PPT (and PPTX)</li></ul>";
        docTitle += "<p>Files have a maximum upload limit of 100MB.</p>"
        docTitle += ("</div>");
        $('table[data-name="document_templates"]').after(docTitle);
        $('fieldset:visible legend').hide();
    }

    //Hide and disable overwrite option when uploading
    $("input[name='overwrite']").attr("checked", false);
    $("input[name='overwrite']").closest(".form-group").hide();

    $("li.active").text(pageTitle);

    if (currentStep == "1") {
        hideshowsteps(1);
    }
    //$('fieldset:visible legend').hide();

    setTimeout(() => {
        $("#avtex_keypersonnel").closest('.control').remove();
        $("#avtex_potentialcoi").closest('.control').remove();
        $("#avtex_keyorganizations").closest('.control').remove();
    }, 1000);

    $("#avtex_referralsource_label").attr("class", "custom-section");
    $('table[data-name="referral"]').attr("style", "margin-left:30px");
    $("#avtex_referralsource").hide();

    conditionalShowHides();

    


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

function conditionalShowHides() {
    if ($('#avtex_referralsource_driveaccelerator_selected').is(":checked")) {
        $("#avtex_accelerators").parents('td').show();
    }
    else {
        $("#avtex_accelerators").parents('td').hide();
    }

    if ($('#avtex_contacttype').val() == "a67800be-dc5b-e911-a96e-001dd80081ad") {
        $("#avtex_contacttypenote").parents('td').show();
    }
    else {
        $("#avtex_contacttypenote").parents('td').hide();
    }


    if ($("#avtex_organizationtype").text().toLowerCase().indexOf("other") > -1) {
        $("#avtex_otherorganizationtype").parents('td').show();
    }
    else {
        $("#avtex_otherorganizationtype").parents('td').hide();
    }


    if ($("#avtex_organizationlegaltype_name").val().toLowerCase().indexOf("other") > -1) {
        $("#avtex_organizationlegaltypenote").parents('td').show();
    }
    else {
        $("#avtex_organizationlegaltypenote").parents('td').hide();
    }
    $("#UpdateButton").hide();
}



// Step Loading Function
function hideshowsteps(currentStageInt) {

    var summaryTabIndex = 8;
    if ($("#avtex_proposaltype").val() == "857220003") {
        summaryTabIndex = 8;
    }
    else if ($("#avtex_proposaltype").val() == "857220004") {
        summaryTabIndex = 6;
    }

    var array = ["zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten"]

    for (i = 1; i <= summaryTabIndex; i++) {
        if (currentStageInt == i) {
            $("div[data-name='Step" + i + "']").show();
            $('.step-' + array[i] + '').addClass('current');
        }
        else {
            $("div[data-name='Step" + i + "']").hide();
            $('.step-' + array[i] + '').removeClass('current');
        }

        if (currentStageInt == summaryTabIndex) {
            $("div[data-name='Step" + i + "']").show();
        }
    }
}


