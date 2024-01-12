

$(document).ready(function () {
    var currentStep = 1; //$('#avtex_currentstep').val();
    var pagetitle ='BAA Proposal : ' + $("#avtex_name").val();   
    

    $("li.active").text(pagetitle);

    if (currentStep == "1") {
        hideshowsteps(1);
    }
    $($('#WebResource_budgetTotals')[0].contentDocument).find("#budgetSummary_driveCost").html("Amount Requested from BARDA Total");

    $('table[data-name="document_templates"]').parents('div').first().addClass('doc-table')
    $('table[data-name="document_templates"]').after("<div id='doctemplate' class='doc-title'><h3>BAA Proposal Document Templates</h3></div>")
    //var link1 = "<li><a href='../BAA_ROM_Template.docx' target='_blank'>BAA ROM Template</a></li>";
    $("#doctemplate").after("<div id='templatelink'>Tools and templates related to the BAA submission can be found in the <a target='_blank' href='https://www.medicalcountermeasures.gov/barda/barda-baa#toolkit'>BARDA BAA Toolkit</a></div>");
        var docTitle = "<div id='uploadtitle' class='doc-title'><h3>Upload Documents</h3>The Proposal must be prepared in two separate Volumes as follows: Volume I Technical Proposal and Volume II Cost Proposal. ";
        docTitle += "Each Volume will have its separate related Attachments. Additional applicable forms will be provided in the letter of invitation to submit a Proposal.";
        docTitle += "</br></br>Submission file format for the electronic copy: Each volume of the proposal must be submitted as a separate and searchable Portable Document File (PDF) compatible with Adobe Acrobat version 11 or earlier. Each individual file shall not exceed 10 megabytes of storage space."
        docTitle += "</br></br>Only file types listed below are allowed:<ul><li>PDF</li><li>XLS (and XLSX)</li><li>DOC (and DOCX)</li><li>XLT (and XLTX)</li><li>DOT (and DOTX)</li><li>Image Files (PNG, JPEG, GIF, BMP)</li><li>PPT (and PPTX)</li></ul>";
		docTitle += "<p>Files have a maximum upload limit of 100MB.</p>"
        docTitle += ("</div>");
    $("#templatelink").after(docTitle); 
    //$('fieldset:visible legend').hide();
    
<<<<<<< HEAD
    $("#avtex_keypersonnel").closest('div').find('div.text-muted').hide();
    $("#avtex_potentialcoi").closest('div').find('div.text-muted').hide();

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


});

=======
    setTimeout(() => {
        $("#avtex_keypersonnel").closest('.control').remove();
        $("#avtex_potentialcoi").closest('.control').remove();
        $("#avtex_keyorganizations").closest('.control').remove();    
    }, 1000);

	conditionalShowHides();
    

});

function conditionalShowHides(){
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
	
	if ($("#avtex_producttypeid_name").val().toLowerCase() == "other") {
        $("#avtex_otherproducttype").parents('td').show();
    }
    else {
        $("#avtex_otherproducttype").parents('td').hide();
        $("#avtex_otherproducttype").val('');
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
	
}

>>>>>>> 97ac297afccec7cf86ead94251168368f045db8f
// Step Loading Function
function hideshowsteps(currentStageInt){

    var summaryTabIndex = 7;
    

    var array = ["zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten"]

    for(i = 1; i <= summaryTabIndex; i++)
        {
            if(currentStageInt == i)
            {
                $("div[data-name='Step" + i + "']").show();
                $('.step-' + array[i] +'').addClass('current');
            }
            else{
                $("div[data-name='Step" + i + "']").hide();
                $('.step-' + array[i] +'').removeClass('current');
            }

            if(currentStageInt == summaryTabIndex)
            {
                $("div[data-name='Step" + i + "']").show();
            }
        }


        //TEAM
    if (currentStageInt == "5" ) {
        $($('#WebResource_budgetTotals')[0].contentDocument).find("#budgetSummary_driveCost").html("Amount Requested from BARDA Total");
        
        var subcontractorsCompanyCostSum = 0;

    $("td[data-attribute='avtex_companycostshare']").each(function () {
        var rowSubDollarAmount = $(this).text().replace(/[^\w\s.]/gi, '').replace('US', '');
        subcontractorsCompanyCostSum += parseFloat(rowSubDollarAmount);
        $("#sum-subcontractors-company").val(subcontractorsCompanyCostSum);
    });
    var formattedSubSum = subcontractorsCompanyCostSum.toFixed(2).replace(/\d(?=(\d{3})+\.)/g, '$&,');
    if ($('#WebResource_budgetTotals').length > 0) {
        if ($('#WebResource_budgetTotals')[0].contentDocument.getElementsByClassName('company-cost').length > 0) {
            $('#WebResource_budgetTotals')[0].contentDocument.getElementsByClassName('company-cost')[0].innerText = '$' + formattedSubSum;
        }
    }

    var subcontractorsDriveCostSum = 0;
    $("td[data-attribute='avtex_drivecost']").each(function () {
        if (this.parentNode.getAttribute("data-entity") == "avtex_submissionsubcontractor") {
            var rowSubDriveDollarAmount = $(this).text().replace(/[^\w\s.]/gi, '').replace('US', '');
            subcontractorsDriveCostSum += parseFloat(rowSubDriveDollarAmount);
            $("#sum-subcontractors-drive").val(subcontractorsDriveCostSum);
        }
    });
    var formattedSubDriveSum = subcontractorsDriveCostSum.toFixed(2).replace(/\d(?=(\d{3})+\.)/g, '$&,');
    if ($('#WebResource_budgetTotals').length > 0) {
        if ($('#WebResource_budgetTotals')[0].contentDocument.getElementsByClassName('drive-cost').length > 0) {
            $('#WebResource_budgetTotals')[0].contentDocument.getElementsByClassName('drive-cost')[0].innerText = '$' + formattedSubDriveSum;
        }
    }
        
    }	
}


