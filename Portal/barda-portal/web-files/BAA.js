
var currentStep = $('#avtex_currentstep').val();
var userid = userIdVar;
var organizationId = getUrlParameter('org');
var subcontractor = getUrlParameter('subcontractor');
var worklocation = getUrlParameter('worklocation');


$(document).ready(function () {
    var pageTitle = '';


    var m1 = Math.random();
    var m2 = Math.random();
    var m3 = Math.random();
    var m4 = Math.random();
    var ids = btoa(m1) + btoa(m2) + btoa(m3) + btoa(m4);

    if ($("#avtex_proposaltype").val() == "857220001") {
        if (organizationId != "" && subcontractor != undefined) {
            localStorage.setItem("subcontractorOrg", organizationId);
        }
        if (organizationId != "" && worklocation != undefined) {
            localStorage.setItem("worklocation", organizationId);
        }
        if ($("#avtex_submissionstatus").val() != "857220005") {
            var query = '?id=' + btoa(ids) + "&rec=" + recParamVar;
            window.location.replace("https://" + window.location.hostname + "/proposal-submitted?" + query);//rec="+'{{request.params.rec}}');
        }
        else {
            var query = '?id=' + btoa(ids) + "&rec=" + recParamVar;
            window.location.replace("https://" + window.location.hostname + "/full-proposal?" + query);//rec="+'{{request.params.rec}}');
        }
    }
    else if ($("#avtex_proposaltype").val() == "857220003") {
        if ($("#avtex_submissionstatus").val() != "857220005") {
            //var query = '?id=' + btoa(ids) + "&rec=" + recParamVar;
            window.location.replace("https://" + window.location.hostname + "/ez-baa");//rec="+'{{request.params.rec}}');
        }
        pageTitle = 'EZ-BAA Abstract : ' + $("#avtex_name").val();

        refreshDocumentLocation(recParamVar);
    }
    else if ($("#avtex_proposaltype").val() == "857220004") {
        pageTitle = 'Market Research Abstract : ' + $("#avtex_name").val();
        if ($("#avtex_submissionstatus").val() != "857220005") {
            //var query = '?id=' + btoa(ids) + "&rec=" + recParamVar;
            window.location.replace("https://" + window.location.hostname + "/baa");//rec="+'{{request.params.rec}}');
        }

        refreshDocumentLocation(recParamVar);
    }

    $("li.active").text(pageTitle);
    loading();

    $('#UpdateButton').before("<button class='save-button btn-default btn' type='button'>Save & Close</button>");
    $('#UpdateButton').before("<button class='submit-button btn-default btn' type='button'>Submit</button>");
    $(".submit-button").hide();
    $("#avtex_keypersonnel").hide();
    $("#avtex_keyorganizations").hide();
    $("#avtex_potentialcoi").hide();
    $("#avtex_submittedbycontactid").hide();
    $("#avtex_totalprojectcost").prop("readonly", true);

    $("#KeyPersonnel").find('div.entity-grid.subgrid').on("loaded", openNewKeyPersonnel);
    $("#KeyOrganizations").find('div.entity-grid.subgrid').on("loaded", openNewKeyOrganization);
    // $("#COIpersonnel").find('div.entity-grid.subgrid').on("loaded", openNewCOI);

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
        //window.location.replace("https://" + window.location.hostname + "/ez-baa/");
        if ($("#avtex_proposaltype").val() == "857220003")
            window.location.replace("https://" + window.location.hostname + "/ez-baa/");
        else if ($("#avtex_proposaltype").val() == "857220004")
            window.location.replace("https://" + window.location.hostname + "/baa/");
    }

    $("#avtex_proposedperiodofperformancestartdate").next().on("dp.change", function (e) {
        performanceDateOnChange();
    });

    $("#avtex_proposedperiodsofperformanceenddate").next().on("dp.change", function (e) {
        performanceDateOnChange();
    });

    //Hide and disable overwrite option when uploading
    $("input[name='overwrite']").attr("checked", false);
    $("input[name='overwrite']").closest(".form-group").hide();


    $("#avtex_submitforreview").attr("checked", false);
    //$("#avtex_durationinmonths").attr("placeholder", "Calculated..");

});

function openNewCOI() {
    if (localStorage.getItem("newCOI") != null) {
        localStorage.removeItem("newCOI");
        setTimeout(function () {
            $("#COIpersonnel a.btn:first-child").on('click');
        }, 700)

    }
}


function openNewKeyOrganization() {
    if (localStorage.getItem("newKO") != null) {
        localStorage.removeItem("newKO");
        setTimeout(function () {
            $("#KeyOrganizations a.btn:first-child").click();
        }, 700)

    }
}

function openNewKeyPersonnel() {
    if (localStorage.getItem("newKP") != null) {
        localStorage.removeItem("newKP");
        setTimeout(function () {
            $("#KeyPersonnel a.btn:first-child").click();
        }, 700)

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

function callParent(id, name) {
    if (name != null) {
        $("#avtex_technicalpoc_name").attr("value", name);
    }
    if (id != null) {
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
        if ($("#" + fieldName) != undefined && $("#" + fieldName).length > 0) {
            /* $("#" + fieldName)
               .closest(".control")
               .prev()
               .removeClass("required");*/
            $("#" + fieldName + "_label").removeClass("required-error");
            $("#" + fieldName).prop("required", false);

            for (i = 0; i < Page_Validators.length; i++) {
                if (Page_Validators[i].id == "RequiredFieldValidator" + fieldName) {
                    Page_Validators.splice(i, 1);
                }
            }
        }
    } catch (error) {
        errorHandler(error);
    }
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

            if (fieldName == "avtex_technicalproposalhasfile") {
                Requiredvalidator.errormessage =
                    "<a href='#SPDocuments'>" +
                    " At least one document must be added within the technical proposal folder under the document upload section.</a>";
            }
            else {
                Requiredvalidator.errormessage =

                    "<a href='#" +
                    fieldName +
                    "_label'>" + label +
                    " is a required field.</a>";
            }


            Requiredvalidator.initialvalue = "";
            Requiredvalidator.evaluationfunction = function () {
                var value = $("#" + fieldName).val();
                if (fieldName == "avtex_registeredsam" || fieldName == "avtex_technicalproposalhasfile") {
                    if ($("#" + fieldName + " input[type='radio']:checked").val() == "1") {
                        $("#" + fieldName + "_label").removeClass("required-error");
                        return true;
                    }
                    else {
                        $("#" + fieldName + "_label").addClass("required-error");
                        return false;
                    }
                }
                //validation for radio buttons
                else if ($("input[id^='" + fieldName + "']").attr("type") == "radio") {
                    if ($("input[id^='" + fieldName + "']:checked").length == 0) {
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

function makeRequiredSubgrid(subgrid, fieldName, labelDesc) {
    try {
        if ($("#" + fieldName) != undefined && $("#" + fieldName).length > 0) {
            $("#" + fieldName).prop("required", true);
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
                "_label'>" + labelDesc +
                " is a required field.</a>";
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

function onSolicitationChange() {

    var selectedId = $("#avtex_areaofinterest").val();
    $("#avtex_areaofinterest").empty();
    $("#avtex_areaofinterest").append($('<option></option>').attr('value', '').text(''));
    var solicitationId = $("#avtex_solicitation").val();
    if (solicitationId != "") {
        var url = window.location.protocol + "//" + window.location.hostname + "/getAOIs?id=" + solicitationId;
        $.get(url, function (data) {
            var aois = JSON.parse(data.trim());
            $.each(aois, function (key, entry) {
                $("#avtex_areaofinterest").append($('<option></option>').attr('value', entry.id).text(entry.name));
            })
            if (selectedId != "") {
                $("#avtex_areaofinterest option[value='" + selectedId + "']").attr("selected", true);
            }
        })
            .done(function () {
                // alert( "second success" );
            })
            .fail(function () {
                alert("Error retrieving area of interest. Please contact admin.");
            })
            .always(function () {
                //alert( "finished" );
            });
    }
    setSolicitationCloseDate();
}

function loading() {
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


    var currentStage = $('#avtex_currentstep option:selected').val();
    var currentStageInt = parseInt(currentStage);

    //Fix any legacy forms to ensure an empty screen is not shown
    if (currentStageInt == 2 && $("#avtex_proposaltype").val() == "857220004")
        currentStageInt = 1;

    if (currentStageInt == 5 && $("#avtex_proposaltype").val() == "857220003")
        currentStageInt = 4;


    //Show and hide as needed
    var array = ["zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten"]

    var summaryTabIndex = 8;
    if ($("#avtex_proposaltype").val() == "857220003") {
        summaryTabIndex = 8;
    }
    else if ($("#avtex_proposaltype").val() == "857220004") {
        summaryTabIndex = 6;
    }

    if (currentStage != null && currentStage != "") {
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

        $("#UpdateButton").on("mouseover", function () {
            //Hack when removing the contact form, need to do this until updates are made for abstract as well!
            if (currentStageInt == 1) {
                $('#avtex_currentstep').val(currentStageInt + 2);
            }
            else if ($("#avtex_proposaltype").val() == "857220003" && currentStageInt == 4) {
                $('#avtex_currentstep').val(currentStageInt + 2);
            }
            else {
                $('#avtex_currentstep').val(currentStageInt + 1);
            }
        });


        if (currentStageInt == 1 || currentStageInt == 2) {
            $('#avtex_updatecontact').val('1');
        }
    }



    if (currentStage == "1") {
        makeRequired("avtex_organization");
        $("#avtex_organization").change(onOrganizationChange);
        if (organizationId != "") {
            $("#avtex_organization option[value='" + organizationId + "']").attr("selected", true);
        }
        onOrganizationChange();
        setRequiredFieldsTab1();
        contact_setFieldsOnChange();
        setRequiredFieldsTab2();

        var sType = "";
        if($("#avtex_proposaltype").val() == "857220003")
            sType = "EZ-BAA";
        else if($("#avtex_proposaltype").val() == "857220004")
            sType = "BAA";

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
      <a class="btn btn-info find-organization" href="#" onclick=\"window.open('../../new-org?type=about&rtype=Submitter&stype=` + sType + `','popup','width=1600,height=1480'); return false;\">Add Organization</a>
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
    }

    if (currentStage == "3") {

        organization_setFieldsOnChange();
        //  setCurrencyField("avtex_hascurrentbardacontracttotalvalue");
        // addMaskNumber('avtex_hascurrentbardacontracttotalvalue');
        setRequiredFieldsTab3();
        site_setFieldsOnChange();
    }


    if (currentStage == "4" && $("#avtex_proposaltype").val() == "857220003") {

        funding_setFieldsOnChange();
        setRequiredFieldsTab4();
    }

    if (currentStage == "4" && $("#avtex_proposaltype").val() == "857220004") {

        setTitleHiddenField("avtex_name", $("#avtex_name").val());
    }

    if (currentStage == "5" && $("#avtex_proposaltype").val() == "857220004") {

        setAddFilesDialogue();
        $('table[data-name="document_templates"]').parents('div').first().addClass('doc-table')
        $('table[data-name="document_templates"]').after("<div id='doctemplate' class='doc-title'><h3>Market Research Abstract Document Templates</h3></div>")
        //var link1 = "<li><a href='../BAA_ROM_Template.docx' target='_blank'>BAA ROM Template</a></li>";
        // var link2 = "<li><a href='../EZBAA_Sample_Cost_Estimate.pdf' target='_blank'>EZ-BAA Sample Cost Estimate</a></li>";
        // var link3 = "<li><a href='../DRIVe_Therapeutic_WBS_Reference_Template.pdf' target='_blank'>DRIVe Therapeutic WBS Reference Template</a></li>";
        // var link4 = "<li><a href='../DRIVe_Diagnostics_and_Device_WBS_Reference_Template.pdf' target='_blank'>DRIVe Diagnostics and Device WBS Reference Template</a></li>";
        $("#doctemplate").after("<div id='templatelink'>Tools and templates related to the BAA submission can be found in the <a target='_blank' href='https://www.medicalcountermeasures.gov/barda/barda-baa#toolkit'>BARDA BAA Toolkit</a></div>");
        var docTitle = "<div id='uploadtitle' class='doc-title'><h3>Upload Documents</h3>Interested Offerors shall submit a Quad Chart and Market Research Abstract, which expands on the information provided in the Quad Chart. The initial submission is limited to a cover page, one-page Quad Chart, Market Research Abstract not to exceed 10 pages, and an addendum (not to exceed two pages) as discussed below. ";
        docTitle += "This results in a submission packet not to exceed 14 pages. If submissions exceed these limitations, only those pages previously defined will be reviewed.";
        docTitle += "</br></br>Combine all files and forms into a single searchable PDF file before submitting.";
        docTitle += "</br></br>Only file types listed below are allowed:<ul><li>PDF</li><li>XLS (and XLSX)</li><li>DOC (and DOCX)</li><li>XLT (and XLTX)</li><li>DOT (and DOTX)</li><li>Image Files (PNG, JPEG, GIF, BMP)</li><li>PPT (and PPTX)</li></ul>";
        docTitle += "<p>Files have a maximum upload limit of 130MB.</p>"
        docTitle += ("</div>");
        $("#templatelink").after(docTitle); $('fieldset:visible legend').hide();
    }

    if ((currentStage == "6" && $("#avtex_proposaltype").val() == "857220003") || (currentStage == "4" && $("#avtex_proposaltype").val() == "857220004")) {

        $('#avtex_technicalpoc').parents('.input-group').after("<a href='#' id='new_poc_link' target='popup' onclick=\"window.open('../../new-technical-poc','popup','width=1000,height=800'); return false;\">Add Technical POC</a>");
        countWordDescriptionFields();
        setDefaultSolicitation();
        $("#avtex_name").change(titleOnChange);
        $("#avtex_solicitation").change(onSolicitationChange);
        onSolicitationChange();
        setCurrencyField("avtex_amountrequestedfromdrive");
        setCurrencyField("avtex_costshareamount");
        setCurrencyField("avtex_totalprojectcost");
        performanceDateOnChange();
        $('#avtex_updatesubmission').val('1');
        setRequiredFieldsTab6();
        addMaskNumber('avtex_amountrequestedfromdrive');
        addMaskNumber('avtex_costshareamount');
        addMaskNumber('avtex_totalprojectcost');
        $("#avtex_costshareamount").change(amountOnChange);
        $("#avtex_amountrequestedfromdrive").change(amountOnChange);
        $("#avtex_totalprojectcost").change(amountOnChange);
        $("#avtex_producttypeid").change(onProductTypeOnChange);
        onProductTypeOnChange();

    }

    if ((currentStage == "6" && $("#avtex_proposaltype").val() == "857220003")) {
        var solicitationText = "<div id='solicitationText'> ";
        solicitationText += "</br>";
        solicitationText += "<h5>BAA-22-100-SOL-00003</h5>";
        solicitationText += "<ul>";
        solicitationText += "<li><strong>Primary solicitation - this option should be selected for all initial submissions.</strong>";
        solicitationText += "<li>Awards may not exceed $750,000 USG funding.";
        solicitationText += "</ul>";
        solicitationText += "<h5>BAA-22-100-SOL-00003 Plus</h5>";
        solicitationText += "<ul>";
        solicitationText += "<li><strong>Open ONLY to Respondents who have received an initial award under the EZ-BAA (i.e. under $750,000).</strong>";
        solicitationText += "<li>Submissions must be for the development of the same technology supported by the EZ-BAA award and must be received by BARDA DRIVe before two years after the completion date of the initial EZ-BAA award.";
        solicitationText += "<li>All other submissions will be deemed ineligible and will be directed to submit an Abstract Submission under BAA-22-100-SOL-00003 for consideration of an initial award under this EZ-BAA.";
        solicitationText += "<li>Awards may not exceed $20 million USG funding. Note: The majority of + Phase awards under this EZ-BAA area‚ anticipated to be in the $2 to $12 million range.";
        solicitationText += "</ul>";
        solicitationText += "</br>";
        solicitationText += "</div>";
        $("#avtex_solicitation_label").after(solicitationText);
    }


    if (currentStage == "7" && $("#avtex_proposaltype").val() == "857220003") {

        setAddFilesDialogue();
        $('table[data-name="document_templates"]').parents('div').first().addClass('doc-table')
        $('table[data-name="document_templates"]').after("<div id='doctemplate' class='doc-title'><h3>EZ-BAA Document Templates</h3></div>")
        var link1 = "<li><a href='../../EZBAA_ROM_Template.xlsx' target='_blank'>EZ-BAA ROM Template</a></li>";
        // var link2 = "<li><a href='../EZBAA_Sample_Cost_Estimate.pdf' target='_blank'>EZ-BAA Sample Cost Estimate</a></li>";
        // var link3 = "<li><a href='../DRIVe_Therapeutic_WBS_Reference_Template.pdf' target='_blank'>DRIVe Therapeutic WBS Reference Template</a></li>";
        // var link4 = "<li><a href='../DRIVe_Diagnostics_and_Device_WBS_Reference_Template.pdf' target='_blank'>DRIVe Diagnostics and Device WBS Reference Template</a></li>";
        $("#doctemplate").after("<div id='templatelink'><ul>" + link1 + "</ul></div>");
        
        
        var docTitle = "<div id='uploadtitle' class='doc-title'><h3>Upload Documents</h3>Attachments, such as relevant publication and graphs, are for supplementary information only and may not be reviewed.";
        docTitle += "</br></br>Only file types listed below are allowed:<ul><li>PDF</li><li>XLS (and XLSX)</li><li>DOC (and DOCX)</li><li>XLT (and XLTX)</li><li>DOT (and DOTX)</li><li>Image Files (PNG, JPEG, GIF, BMP)</li><li>PPT (and PPTX)</li></ul>";
        docTitle += "<p>Files have a maximum upload limit of 130MB.</p>"
        docTitle += ("</div>");
        $("#templatelink").after(docTitle); $('fieldset:visible legend').hide();

        $("#doctemplate, #templatelink").remove();
    }

    if (currentStage == summaryTabIndex) {
        $("#WebResource_NewSubmissionOptions").parents('fieldset').hide();
        //Don't allow editing of the title on the summary page.
        $("#avtex_name").prop('readonly', true);

        $('#avtex_technicalpoc').parents('.input-group').after("<a href='#' id='new_poc_link' target='popup' onclick=\"window.open('../../new-technical-poc','popup','width=600,height=480'); return false;\">Add Technical POC</a>");
        //  setSolicitationCloseDate();
        site_setFieldsOnChange();
        contact_setFieldsOnChange();
        organization_setFieldsOnChange();

        if ($("#avtex_proposaltype").val() == "857220003") {
            funding_setFieldsOnChange();
        }



        $("#avtex_name").change(titleOnChange);
        setDefaultSolicitation();
        $("#avtex_solicitation").change(onSolicitationChange);
        onSolicitationChange();
        $("#avtex_organization").change(onOrganizationChange);
        $("#avtex_producttypeid").change(onProductTypeOnChange);
        onProductTypeOnChange();
        //onOrganizationChange();
        //$('#UpdateButton').attr('value', 'Submit for Review');
        $('#UpdateButton').hide();
        $(".submit-button").hide();
        setAddFilesDialogue();
        setCurrencyField("avtex_amountrequestedfromdrive");
        setCurrencyField("avtex_costshareamount");
        setCurrencyField("avtex_totalprojectcost");
        //  setCurrencyField("avtex_hascurrentbardacontracttotalvalue");
        addMaskNumber('avtex_amountrequestedfromdrive');
        addMaskNumber('avtex_costshareamount');
        addMaskNumber('avtex_totalprojectcost');
        //  addMaskNumber('avtex_hascurrentbardacontracttotalvalue');
        $("#avtex_costshareamount").change(amountOnChange);
        $("#avtex_amountrequestedfromdrive").change(amountOnChange);
        $("#avtex_totalprojectcost").change(amountOnChange);

        countWordDescriptionFields();
        setRequiredFieldsTab8();
        $('#avtex_updatesubmission').val('1');
        $("#avtex_submittedbycontactid").empty();
        $("#avtex_submittedbycontactid").append($('<option></option>').attr('value', '').text(''));
        $("#avtex_submittedbycontactid").append($('<option></option>').attr('value', userid).text(userFullNameVar));
        $("#avtex_submitforreview").change(validateSubmission);

        //$("#avtex_organization").css('pointer-events','none');
        $("#avtex_organization").attr('readonly', 'readonly');
    }
}



function countWordDescriptionFields() {
    $('#avtex_proposaldescription').before("<span id='word_count5' class='badge alert-success'>0</span> words</p>");
    $('#avtex_fundingimpact').before("<span id='word_count0' class='badge alert-success'>0</span> words</p>");
    $('#avtex_majorprojectdeliverable').before("<span id='word_count1' class='badge alert-success'>0</span> words</p>");
    $('#avtex_projectdescription').before("<span id='word_count2' class='badge alert-success'>0</span> characters</p>");
    $('#avtex_projectcosts').before("<span id='word_count3' class='badge alert-success'>0</span> characters</p>");

    var text = $('#avtex_fundingimpact').val();
    var nbrWord = getWordCount(text);
    setWordCount('span#word_count0', nbrWord, 100);

    text = $('#avtex_proposaldescription').val();
    nbrWord = getWordCount(text);
    setWordCount('span#word_count5', nbrWord, 100);

    text = $('#avtex_majorprojectdeliverable').val();
    nbrWord = getWordCount(text);
    setWordCount('span#word_count1', nbrWord, 100);

    text = $('#avtex_projectdescription').val();
    if (text != null && text != undefined)
        setCharCount('span#word_count2', text.length, 12500);

    text = $('#avtex_projectcosts').val();
    if (text != null && text != undefined)
        setCharCount('span#word_count3', text.length, 12500);

    $('#avtex_projectcosts').keyup(function () {
        var text = $(this).val();
        if (text != null && text != undefined)
            setCharCount('span#word_count3', text.length, 12500);
    });

    $('#avtex_projectdescription').keyup(function () {
        var text = $(this).val();
        if (text != null && text != undefined)
            setCharCount('span#word_count2', text.length, 12500);
    });
}

function clearRequiredFields() {
    makeNotRequired("avtex_firstname");
    makeNotRequired("avtex_lastname");
    makeNotRequired("avtex_emailaddress");
    makeNotRequired("avtex_telephone1");
    makeNotRequired("avtex_uscitizenship");
    makeNotRequired("avtex_organization");
    makeNotRequired("avtex_hascurrentbardacontractdate");
    makeNotRequired("avtex_organization");
    makeNotRequired("avtex_address1_line1");
    makeNotRequired("avtex_address1_city");
    makeNotRequired("avtex_address1_stateorprovince");
    makeNotRequired("avtex_address1_postalcode");
    makeNotRequired("avtex_address1_country");
    makeNotRequired("avtex_organizationtype");
    makeNotRequired("avtex_annualrevenue");
    makeNotRequired("avtex_numberofemployees");
    makeNotRequired("avtex_minorityownedbusiness");
    makeNotRequired("avtex_veteranownedbusiness");
    makeNotRequired("avtex_womanownedbusiness");
    makeNotRequired("avtex_othersocioeconomicstatus");
    makeNotRequired("avtex_organizationlegaltype");
    makeNotRequired("avtex_hasdriveappliedoptions");
    makeNotRequired("avtex_registeredsam");
    makeNotRequired("avtex_duns");
    makeNotRequired("avtex_cage");
    makeNotRequired("avtex_samueiuniqueentityidentifier");
    makeNotRequired("avtex_name");
    makeNotRequired("avtex_solicitation");
    makeNotRequired("avtex_areaofinterest");
    makeNotRequired("avtex_primarycontact");
    makeNotRequired("avtex_technicalpoc");
    makeNotRequired("avtex_proposaldescription");
    makeNotRequired("avtex_fundingimpact");
    makeNotRequired("avtex_iptype");
    makeNotRequired("avtex_hadmarketresearchcall");
    makeNotRequired("avtex_majorprojectdeliverable");
    makeNotRequired("avtex_projectdescription");
    makeNotRequired("avtex_projectcosts");
    makeNotRequired("avtex_producttypeid");
    makeNotRequired("avtex_stageofdevelopment");
    makeNotRequired("avtex_amountrequestedfromdrive");
    makeNotRequired("avtex_costshareamount");
    makeNotRequired("avtex_totalprojectcost");
    makeNotRequired("avtex_proposedperiodofperformancestartdate");
    makeNotRequired("avtex_proposedperiodsofperformanceenddate");
    makeNotRequired("avtex_submittedbycontactid");
    makeNotRequired("avtex_referralsource");
    makeNotRequired("avtex_fundingsource");
    makeNotRequired("avtex_fundingsource_otherhhstext");
    makeNotRequired("avtex_fundingsource_dod_otherdodtext");
    makeNotRequired("avtex_fundingsource_otherdepartmenttext");
    makeNotRequired("avtex_accelerators");
    makeNotRequired("avtex_referralsource_scientificpublicationtext");
    makeNotRequired("avtex_referralsource_scientificconferencetext");
    makeNotRequired("avtex_contacttypenote");
    makeNotRequired("avtex_organizationlegaltypenote");
    makeNotRequired("avtex_otherorganizationtype");
    makeNotRequired("avtex_contractorgrantname");
    makeNotRequired("avtex_governmententities");
    makeNotRequired("avtex_governmententitiessubtype");
    makeNotRequired("avtex_othergovernmententities");
    makeNotRequired("avtex_keypersonnel");
    makeNotRequired("avtex_keyorganizations");
    makeNotRequired("avtex_technicalproposalhasfile");
}
function validateSubmission() {

    clearRequiredFields();
    var target = $("#avtex_submitforreview").prop('checked');//$('#avtex_submitforreview option:selected').val();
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
        makeRequired("avtex_firstname");
        makeRequired("avtex_lastname");
        makeRequired("avtex_emailaddress");
        makeRequired("avtex_telephone1");
        makeRequired("avtex_uscitizenship");
        makeRequired("avtex_referralsource");
        if ($('#avtex_referralsource_driveaccelerator_selected').is(":checked")) {
            makeRequired("avtex_accelerators");
        }

        if ($('#avtex_referralsource_scientificpublication').is(":checked")) {
            makeRequired("avtex_referralsource_scientificpublicationtext");
        }

        if ($('#avtex_referralsource_scientificconference').is(":checked")) {
            makeRequired("avtex_referralsource_scientificconferencetext");
        }

        if ($('#avtex_contacttype').val() == "a67800be-dc5b-e911-a96e-001dd80081ad") {
            makeRequired("avtex_contacttypenote");
        }


        makeRequired("avtex_organization");
        makeRequired("avtex_address1_line1");
        makeRequired("avtex_address1_city");
        makeRequired("avtex_address1_stateorprovince");
        makeRequired("avtex_address1_postalcode");
        makeRequired("avtex_address1_country");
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
        //        makeRequired("avtex_registeredsam");
        //addValidationDUNS();
        if ($("#avtex_registeredsam input[type='radio']:checked").val() == 1) {//yes
            //makeRequired("avtex_duns");
            //makeRequired("avtex_cage");
            makeRequired("avtex_samueiuniqueentityidentifier");
            makeNotRequired("avtex_reasonfornotbeingregisteredinsamgov");
        }
        else {
            makeRequired("avtex_reasonfornotbeingregisteredinsamgov");
            makeNotRequired("avtex_samueiuniqueentityidentifier");
            //makeNotRequired("avtex_duns");
            //makeNotRequired("avtex_cage");
        }

        makeRequired("avtex_organizationlegaltype");
        if ($("#avtex_organizationlegaltype option:selected").text().toLowerCase().indexOf("other") > -1) {
            makeRequired("avtex_organizationlegaltypenote");
        }
        makeRequired("avtex_hasdriveappliedoptions");

        if ($("#avtex_priorgovernmentawards3years input[type='radio']:checked").val() == 1) {//true
            makeRequired("avtex_contractorgrantname");
            makeRequired("avtex_governmententities");
        }
        var govEnt = $("#avtex_governmententities").val();
        var govSubType = $("#avtex_governmententitiessubtype").val();
        if (govEnt == "4a6a28bc-475a-e911-a971-001dd800d5b0") { //DoD
            makeRequired("avtex_governmententitiessubtype");
            if (govSubType == "c20934f0-6195-ea11-a811-001dd801892c") {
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

        makeRequired("avtex_name");
        makeRequired("avtex_solicitation");
        addValidationSolicitation();
        makeRequired("avtex_areaofinterest");
        makeRequired("avtex_primarycontact");
        makeRequired("avtex_technicalpoc");
        makeRequired("avtex_proposaldescription");
        addFieldLengthValidation("avtex_proposaldescription", "Proposal Description", 100);
        makeRequired("avtex_producttypeid");
        makeRequired("avtex_stageofdevelopment");
        makeRequired("avtex_amountrequestedfromdrive");
        makeRequired("avtex_costshareamount");
        makeRequired("avtex_totalprojectcost");
        makeRequired("avtex_proposedperiodofperformancestartdate");
        makeRequired("avtex_proposedperiodsofperformanceenddate");

        makeRequired("avtex_technicalproposalhasfile");

        if ($("#avtex_proposaltype").val() == "857220003") {
            makeRequired("avtex_fundingimpact");
            addFieldLengthValidation("avtex_fundingimpact", "DRIVe funding Impact", 100);
            makeRequired("avtex_majorprojectdeliverable");
            addFieldLengthValidation("avtex_majorprojectdeliverable", "Major Project Deliverables", 100);
            makeRequired("avtex_projectdescription");
            addFieldLengthCharValidation("avtex_projectdescription", "Proposed Project Description", 12500);
            makeRequired("avtex_projectcosts");
            addFieldLengthCharValidation("avtex_projectcosts", "Proposed Project Costs", 12500);
        }

        makeRequired("avtex_iptype");
        makeRequired("avtex_hadmarketresearchcall");


        makeRequiredSubgrid("KeyPersonnel", "avtex_keypersonnel", "Please provide a list of key personnel that would be involved in this project, if awarded");
        makeRequiredSubgrid("KeyOrganizations", "avtex_keyorganizations", "Key Organizations");
        makeRequired("avtex_submittedbycontactid");
        markRequiredField("avtex_submittedbycontactid");

        $("#avtex_submittedbycontactid option")[1].selected = true;
        var user = userFullNameVar;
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
        /*  $("#avtex_submittedbycontactid").val('{{ user.id}}');
          $("#avtex_submittedbycontactid_name").val('{{ user.fullname}}');
          $("#avtex_submittedbycontactid_entityname").val("contact");*/
    }
}
function onOrganizationChange() {
    var orgId = $("#avtex_organization").val();
    if (orgId != "") {
        var url = window.location.protocol + "//" + window.location.hostname + "/getOrgById?id=" + orgId;
        $.get(url, function (data) {

            var orgs = JSON.parse(data.trim());
            if (orgs.length > 0) {
                $("#avtex_organizationwebsite").val(orgs[0].websiteurl);
            }
        });
    }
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

function funding_setFieldsOnChange() {
    /* $("#avtex_fundingsource_otherhhstext_label").hide();
     $("#avtex_fundingsource_dod_otherdodtext_label").hide();
     $("#avtex_fundingsource_otherdepartmenttext_label").hide();*/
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

function setFundingSource() {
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

function site_setFieldsOnChange() {
    $("#avtex_sameaddressasorganization").change(sameAddressOnChange);
}

function organization_setFieldsOnChange() {
    $("#avtex_organizationlegaltype").change(onOrganizationLegalTypeChange);
    onOrganizationLegalTypeChange();

    $("#avtex_organizationtype").change(onOrganizationTypeChange);
    onOrganizationTypeChange();

    $("#avtex_hasdriveappliedoptions").change(onHasDriveAppliedOptionsChange);

    $("#avtex_registeredsam").change(samregisteredOnChange);
    samregisteredOnChange();

}

function sameAddressOnChange() {
    if ($('#avtex_sameaddressasorganization input:checked').val() == "1" || $('#avtex_sameaddressasorganization').is(":checked")) {//yes, copy address field
        $("#avtex_primaryworksitestreet1").val($("#avtex_address1_line1").val());
        $("#avtex_primaryworksitestreet2").val($("#avtex_address1_line2").val());
        $("#avtex_primaryworksitecity").val($("#avtex_address1_city").val());
        $("#avtex_primaryworksitestateprovince").val($("#avtex_address1_stateorprovince").val());
        $("#avtex_primaryworksitezippostalcode").val($("#avtex_address1_postalcode").val());
        $("#avtex_primaryworksitecountry").val($("#avtex_address1_country").val());
    }
    else {
        $("#avtex_primaryworksitestreet1").val("");
        $("#avtex_primaryworksitestreet2").val("");
        $("#avtex_primaryworksitecity").val("");
        $("#avtex_primaryworksitestateprovince").val("");
        $("#avtex_primaryworksitezippostalcode").val("");
        $("#avtex_primaryworksitecountry").val("");
    }
}


function onHasDriveAppliedOptionsChange() {
    if ($("#avtex_hasdriveappliedoptions").val() == 1) {//yes
        $("#avtex_hasdriveapplied").val('1');
    }
    else if ($("#avtex_hasdriveappliedoptions").val() == 2) {//no
        $("#avtex_hasdriveapplied").val('0');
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

function onOrganizationLegalTypeChange() {
    if ($("#avtex_organizationlegaltype option:selected").text().toLowerCase().indexOf("other") > -1) {
        $("#avtex_organizationlegaltypenote").parents('td').show();
        markRequiredField("avtex_organizationlegaltypenote");
    }
    else {
        $("#avtex_organizationlegaltypenote").parents('td').hide();
        markNotRequiredField("avtex_organizationlegaltypenote");
    }
}

function onOrganizationTypeChange() {

    if ($("#avtex_organizationtype option:selected").text().toLowerCase().indexOf("other") > -1) {
        $("#avtex_otherorganizationtype").parents('td').show();
        markRequiredField("avtex_otherorganizationtype");
    }
    else {
        $("#avtex_otherorganizationtype").parents('td').hide();
        markNotRequiredField("avtex_otherorganizationtype");
    }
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
        /*
                $("#avtex_governmententitiessubtype").parents('td').hide();
                $("#avtex_othergovernmententities").parents('td').hide();
                markNotRequiredField("avtex_governmententitiessubtype");
                markNotRequiredField("avtex_othergovernmententities");
                $("#avtex_othergovernmententities").val("");
                $("#avtex_governmententitiessubtype").val("");*/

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
    else if (govEnt == "566a28bc-475a-e911-a971-001dd800d5b0" || govEnt == "626a28bc-475a-e911-a971-001dd800d5b0") {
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

function hasCurrentBARDAContractOnChange() {
    if ($("#avtex_hascurrentbardacontract input[type='radio']:checked").val() == 1) {//true
        $("#avtex_hascurrentbardacontractdate").parents('td').show();
        // $("#avtex_hascurrentbardacontractpopenddate").parents('td').show();
        // $("#avtex_hascurrentbardacontracttotalvalue").parents('td').show();
        markRequiredField("avtex_hascurrentbardacontractdate");
        // markRequiredField("avtex_hascurrentbardacontractpopenddate");
        // markRequiredField("avtex_hascurrentbardacontracttotalvalue");
    }
    else {
        $("#avtex_hascurrentbardacontractdate").parents('td').hide();
        //  $("#avtex_hascurrentbardacontractpopenddate").parents('td').hide();
        //  $("#avtex_hascurrentbardacontracttotalvalue").parents('td').hide();
        markNotRequiredField("avtex_hascurrentbardacontractdate");
        //   markNotRequiredField("avtex_hascurrentbardacontractpopenddate");
        //   markNotRequiredField("avtex_hascurrentbardacontracttotalvalue");
    }
}

function samregisteredOnChange() {
    if ($("#avtex_registeredsam input[type='radio']:checked").val() == 1 /*&& $("#avtex_registeredsam").prop("required") == true*/) {
        // makeRequired("avtex_duns");
        // makeRequired("avtex_cage");
        // markRequiredField("avtex_duns");
        // markRequiredField("avtex_cage");
        makeRequired("avtex_samueiuniqueentityidentifier");
        markRequiredField("avtex_samueiuniqueentityidentifier");
        makeNotRequired("avtex_reasonfornotbeingregisteredinsamgov");
        markNotRequiredField("avtex_reasonfornotbeingregisteredinsamgov");

        $("#avtex_reasonfornotbeingregisteredinsamgov").parents('td').hide();
    }
    else {
        //makeNotRequired("avtex_duns");
        //makeNotRequired("avtex_cage");
        //markNotRequiredField("avtex_duns");
        //markNotRequiredField("avtex_cage");
        makeNotRequired("avtex_samueiuniqueentityidentifier");
        markNotRequiredField("avtex_samueiuniqueentityidentifier");
        makeRequired("avtex_reasonfornotbeingregisteredinsamgov");
        markRequiredField("avtex_reasonfornotbeingregisteredinsamgov");

        $("#avtex_reasonfornotbeingregisteredinsamgov").parents('td').show();
    }
}

// Word Count for TextAreas

$(function () {
    if ($('#avtex_fundingimpact').val() != "") {
        var nbrWord = getWordCount($('#avtex_fundingimpact').val());
        $('span#word_count0').html(nbrWord);
    }
    $('#avtex_fundingimpact').keyup(function () {
        var text = $(this).val();
        if (text != null && text != undefined) {
            var nbrWord = getWordCount(text);
            setWordCount('span#word_count0', nbrWord, 100);
        }
    });
});


$(function () {

    if ($('#avtex_proposaldescription').val() != "") {
        var nbrWord = getWordCount($('#avtex_proposaldescription').val());
        $('span#word_count5').html(nbrWord);
    }
    $('#avtex_proposaldescription').keyup(function () {
        var text = $(this).val();
        if (text != null && text != undefined) {
            var nbrWord = getWordCount(text);
            setWordCount('span#word_count5', nbrWord, 100);
        }

    });
});


function getWordCount(text) {
    var nbrWord = 0;
    if (text != null && text != undefined) {
        var textString = text.replace(/\s/g, ' ').split(' ');
        for (i = 0; i < textString.length; i++) {
            if (textString[i].length > 0) nbrWord++;
        }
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

function setCharCount(id, nbrChar, limit) {
    $(id).html(nbrChar);
    if (nbrChar > limit) {
        $(id).attr('class', 'badge alert-danger');
    }
    else {
        $(id).attr('class', 'badge alert-success');
    }
}

function setSolicitationCloseDate() {
    var solicitationId = $("#avtex_solicitation").val();
    if (solicitationId != "") {
        var url = window.location.protocol + "//" + window.location.hostname + "/getSolicitationById?id=" + solicitationId;
        $.get(url, function (data) {
            var solicitation = JSON.parse(data.trim());
            if (solicitation.length > 0) {
                var closedateStr = solicitation[0].closedate;
                $("#solicitationclosedate").text(closedateStr);
            }

        })
            .done(function () {
                // alert( "second success" );
            })
            .fail(function () {
                alert("Error retrieving solicitation close date. Please contact admin.");
            })
    }
}

function addValidationSolicitation() {
    var fieldName = "avtex_solicitation";
    var Requiredvalidator = document.createElement("span");
    Requiredvalidator.style.display = "none";
    Requiredvalidator.id = "RequiredFieldValidator" + fieldName;// + "Validator";
    Requiredvalidator.controltovalidate = fieldName;
    Requiredvalidator.errormessage =
        "<a href='#" +
        fieldName +
        "_label'>" +
        "Solicitation has expired and you no longer can submit abstracts under this solicitation. Please select other solicatiation.</a>";
    Requiredvalidator.initialvalue = "";
    Requiredvalidator.evaluationfunction = function () {
        if ($("#solicitationclosedate").text() != undefined && $("#solicitationclosedate").text() != "") {
            var closedateStr = $("#solicitationclosedate").text();
            var closedate = Date.parse(closedateStr);
            closedate.setHours(0, 0, 0, 0);
            var t = new Date();
            var date1 = new Date(t.getFullYear(), t.getMonth(), t.getDate());
            date1.setHours(0, 0, 0, 0);
            //date1.addDays(30);
            if (date1.valueOf() > closedate.valueOf()) {
                return false;
            } else {
                return true;
            }
        }
        else {
            return true;
        }

    };

    Page_Validators.push(Requiredvalidator);
}

function setDefaultSolicitation() {
    if ($("#avtex_solicitation option").length == 2 && $("#avtex_solicitation").val() == "") {
        $("#avtex_solicitation option")[1].selected = true;
    }
}

// Word Count for TextAreas
$(function () {
    if ($('#avtex_majorprojectdeliverable').val() != "") {
        var nbrWord = getWordCount($('#avtex_majorprojectdeliverable').val());
        $('span#word_count1').html(nbrWord);
    }
    $('#avtex_majorprojectdeliverable').keyup(function () {
        var text = $(this).val();
        var nbrWord = getWordCount(text);
        setWordCount('span#word_count1', nbrWord, 100);
    });
});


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
                var fileName = name.substring(0, name.length - (ext.length + 1));
                if (containCharacters(fileName)) {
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
                        var msg2 = "Invalid file type. Only file types listed below are allowed: <ul><li>PDF</li><li>XLS (and XLSX)</li><li>DOC (and DOCX)</li><li>XLT (and XLTX)</li><li>DOT (and DOTX)</li><li>Image Files (PNG, JPEG, GIF, BMP)</li><li>PPT (and PPTX)</li></ul></ul>";
                        $('div').find('.form-horizontal.add-file').before("<div id='errorFileType' class='alert alert-block alert-danger error clearfix'>" + msg2 + "</div>")
                    }
                }

            }
        }
    });
}


function addFieldLengthValidation(name, labelname, length) {

    var fieldName = name;
    var Requiredvalidator = document.createElement("span");
    Requiredvalidator.style.display = "none";
    Requiredvalidator.id = "RequiredFieldValidatorLength" + fieldName;// + "Validator";
    Requiredvalidator.controltovalidate = fieldName;
    Requiredvalidator.errormessage =
        "<a href='#" +
        fieldName +
        "_label'>" +
        labelname + " exceeds a limit of " + length + " words.</a>";
    Requiredvalidator.initialvalue = "";
    Requiredvalidator.evaluationfunction = function () {
        var text = $("#" + fieldName).val();
        if (text != null && text != undefined) {
            var nbrWord = 0;
            var textString = text.replace(/\s/g, ' ').split(' ');
            for (i = 0; i < textString.length; i++) {
                if (textString[i].length > 0) nbrWord++;
            }
            if (nbrWord > length) {
                $("#" + fieldName + "_label").addClass("required-error");
                return false;
            } else {
                //  $("#" + fieldName + "_label").removeClass("required-error");
                return true;
            }
        }
    };

    Page_Validators.push(Requiredvalidator);
}

function addFieldLengthCharValidation(name, labelname, length) {

    var fieldName = name;
    var Requiredvalidator = document.createElement("span");
    Requiredvalidator.style.display = "none";
    Requiredvalidator.id = "RequiredFieldValidatorLength" + fieldName;// + "Validator";
    Requiredvalidator.controltovalidate = fieldName;
    Requiredvalidator.errormessage =
        "<a href='#" +
        fieldName +
        "_label'>" +
        labelname + " exceeds a limit of " + length + " characters.</a>";
    Requiredvalidator.initialvalue = "";
    Requiredvalidator.evaluationfunction = function () {
        var text = $("#" + fieldName).val();
        if (text != null && text != undefined) {
            if (text.length > 12500) {
                $("#" + fieldName + "_label").addClass("required-error");
                return false;
            } else {
                // $("#" + fieldName + "_label").removeClass("required-error");
                return true;
            }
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
        "<a href='#" +
        fieldName +
        "_label'>" +
        "Invalid DUNS code. Only 9 digit numerical number is allowed.</a>";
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

function setCurrencyField(fieldName) {
    var name = "#" + fieldName;
    if ($(name).parent()[0].innerHTML.indexOf('input-group') == -1) {
        $(name).parent().addClass('input-group');
        $(name).before('<span class="input-group-addon">US$</span>');
    }
}
/*
$("#avtex_duns").keypress(function(){
if((event.which != 8 && isNaN(String.fromCharCode(event.which))) ||$("#avtex_duns").val().length >= 9){
           event.preventDefault(); //stop character from entering input
       }
});*/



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

function setRequiredFieldsTab1() {
    markRequiredField("avtex_firstname");
    markRequiredField("avtex_lastname");
    markRequiredField("avtex_emailaddress");
    markRequiredField("avtex_telephone1");
    markRequiredField("avtex_uscitizenship");
    markRequiredField("avtex_organization");
}

function setRequiredFieldsTab2() {
    markRequiredField("avtex_referralsource");
    //markRequiredField("avtex_attenddriveconference");
}

function setRequiredFieldsTab3() {
    markRequiredField("avtex_address1_line1");
    markRequiredField("avtex_address1_city");
    markRequiredField("avtex_address1_stateorprovince");
    markRequiredField("avtex_address1_postalcode");
    markRequiredField("avtex_address1_country");
    //    markRequiredField("avtex_registeredsam");
    markRequiredField("avtex_hasdriveappliedoptions");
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
    //markRequiredField("avtex_priorgovernmentawardsboolean");
}

function setRequiredFieldsTab6() {
    markRequiredField("avtex_name");
    markRequiredField("avtex_solicitation");
    markRequiredField("avtex_areaofinterest");
    markRequiredField("avtex_technicalpoc");
    markRequiredField("avtex_producttypeid");
    markRequiredField("avtex_stageofdevelopment");
    markRequiredField("avtex_costshareamount");
    markRequiredField("avtex_amountrequestedfromdrive");
    markRequiredField("avtex_totalprojectcost");
    markRequiredField("avtex_proposedperiodofperformancestartdate");
    markRequiredField("avtex_proposedperiodsofperformanceenddate");
    markRequiredField("avtex_proposaldescription");
    markRequiredField("avtex_fundingimpact");
    markRequiredField("avtex_iptype");
    markRequiredField("avtex_majorprojectdeliverable");
    markRequiredField("avtex_projectdescription");
    markRequiredField("avtex_projectcosts");
    markRequiredField("avtex_keypersonnel");
    markRequiredField("avtex_keyorganizations");
    markRequiredField("avtex_hadmarketresearchcall");
}

function setRequiredFieldsTab8() {
    setRequiredFieldsTab1();
    setRequiredFieldsTab2();
    setRequiredFieldsTab3();
    setRequiredFieldsTab4();
    setRequiredFieldsTab6();
}
function addMaskNumber(fieldname) {
    $("#" + fieldname + "").mask('000,000,000,000,000,000,000.00', { reverse: true });
}
/*
$('.modal-add-file .margin-addfile input').change(function () {
  // check to see how many files have already been uploaded, and only allow the upload if it won't exceed the limit of 3
   var existingFiles = $('.sharepoint-data tr').length - 1;
   var self = $(this);
   if (existingFiles + self[0].files.length > 3) {
       alert('You can only upload up to 3 files.');
       self.val('');
       return;
   }
   // loop through each file to validate that the type is correct
   $.each(self[0].files, function(i, e) {
       var validTypes = ['image/jpeg','image/png'];
       if (validTypes.indexOf(e.type) < 0) {
           alert('Your file should be an image (JPEG or PNG).');
           self.val('');
           return false;
       }
   });
});*/

function amountOnChange() {
    var driveAmount = $("#avtex_amountrequestedfromdrive").val();
    var shareAmount = $("#avtex_costshareamount").val();
    if (driveAmount == "" && shareAmount == "") {
        $("#avtex_totalprojectcost").val("");
        $("#avtex_contractorcontribution").val("");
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
        if (shareAmount != null && shareAmount != "" && total != 0) {
            var contractorAmountNum = (parseFloat(shareAmount.split(',').join('')) / parseFloat(total.split(',').join(''))) * 100;
            var contractorAmount = contractorAmountNum.toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
            $("#avtex_contractorcontribution").val(contractorAmount);
            $("#avtex_contractorcontribution").parents('div.control').find('.text-muted').hide();
        }
    }
}

function onProductTypeOnChange() {
    var productTypeId = $("#avtex_producttypeid").val();
    if ($("#avtex_producttypeid option:selected").text().toLowerCase() == "other") {
        $("#avtex_otherproducttype").parents('td').show();
    }
    else {
        $("#avtex_otherproducttype").parents('td').hide();
        $("#avtex_otherproducttype").val('');
    }
}

function containCharacters(name) {
    var pattern = /[.~"#%&\*:<>\?\/\\{|}!$^'\]\[+=©™®]/;
    return pattern.test(name);
}

function titleOnChange() {
    var title = $("#avtex_name").val();

    //Clean Title
    $("#avtex_name").val(title?.trim().replace(/ {2,3}/g, " "))

    if (containCharacters(title)) {
        $("#avtex_name").val("");
        if ($("#titleError").length > 0) {
            $("#titleError").show();
        }
        else {
            $("#avtex_name").before("<span id='titleError' class='fieldError'>Applicant cannot use the following special characters when inputting this field value: ~ \" # % & * : < > ? / \ { | } ! $ ^ [ ] . + = © ™ ®'</span>");
        }
    }
    else {
        if ($("#titleError").length > 0) {
            $("#titleError").hide();
        }

        //Call Flow to update related sharepoint folder
        if($("#avtex_name").val().trim() != $("#previousProjectTitle").val()?.trim())
        {
            var dataRequest = {
                portalsubmissionid: recParamVar,
                previoustitle: $("#previousProjectTitle").val(),
                title: $("#avtex_name").val()
              };

            callSharePointUpdateFlow(SharPointUpdateFlowUrl, dataRequest)
            setTitleHiddenField("avtex_name", $("#avtex_name").val());
        }
    }

    
    


}

function callFlowToUpdateSharePointFolder(){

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
    setCookie('tw_organization_id', id, 10);
}