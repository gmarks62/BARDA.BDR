

$(document).ready(function () {
    var currentStep = $('#avtex_currentstep').val();
    var pagetitle ='BAA Full Proposal : ' + $("#avtex_name").val();    
    

    $("li.active").text(pagetitle);

    if (currentStep == "1") {
        hideshowsteps(1);
    }
    $($('#WebResource_budgetTotals')[0].contentDocument).find("#budgetSummary_driveCost").html("Amount Requested from BARDA Total");
    $("#doctemplate").after("<div id='templatelink'><ul>" + link1 + "</ul></div>");
        var docTitle = "<div id='uploadtitle' class='doc-title'><h3>Upload Documents</h3>The Full Proposal must be prepared in two separate Volumes as follows: Volume I Technical Proposal and Volume II Cost Proposal. ";
        docTitle += "Each Volume will have its separate related Attachments. Additional applicable forms will be provided in the letter of invitation to submit a Full Proposal.";
        docTitle += "</br></br>Submission file format for the electronic copy: Each volume of the proposal must be submitted as a separate and searchable Portable Document File (PDF) compatible with Adobe Acrobat version 11 or earlier. Each individual file shall not exceed 10 megabytes of storage space."
        docTitle += "</br></br>Only file types listed below are allowed:<ul><li>PDF</li><li>XLS (and XLSX)</li><li>DOC (and DOCX)</li><li>XLT (and XLTX)</li><li>DOT (and DOTX)</li><li>Image Files (PNG, JPEG, GIF, BMP)</li><li>PPT (and PPTX)</li></ul>";
		docTitle += "<p>Files have a maximum upload limit of 100MB.</p>"
        docTitle += ("</div>");
    $("#templatelink").after(docTitle); 
    $('fieldset:visible legend').hide();
    
    $("#avtex_keypersonnel").closest('div').find('div.text-muted').hide();
    $("#avtex_potentialcoi").closest('div').find('div.text-muted').hide();
});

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
}


