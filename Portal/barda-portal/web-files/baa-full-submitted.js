

$(document).ready(function () {
    var currentStep = $('#avtex_currentstep').val();
    var pagetitle ='BAA Full Proposal : ' + $("#avtex_name").val();    
    

    $("li.active").text(pagetitle);

    if (currentStep == "1") {
        hideshowsteps(1);
    }

    $('table[data-name="document_templates"]').parents('div').first().addClass('doc-table')
    var docTitle = "<div id='uploadtitle' class='doc-title'><h3>Documents</h3>Attachments, such as relevant publication and graphs, are for supplementary information only and may not be reviewed.";
    docTitle += ("</div></br>");
    $('table[data-name="document_templates"]').before(docTitle);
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


