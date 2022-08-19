
var currentStep = $('#avtex_currentstep').val();
$(document).ready(function () {
    var pagetitle = "";
    if ($("#avtex_proposaltype").val() == "857220003")
    {
        pagetitle = 'EZ-BAA Abstract : ' + $("#avtex_name").val();
    
        if ($("#avtex_submissionstatus").val() == "4") { //Rejected, show clone button
            $('table[data-name="header"]')[0].tBodies[0].rows[0].cells[0].innerHTML = "<button id='btnClone' class='btn-default btn' title='Clone this submission' onclick='cloneDialog(); return false;'>Clone</button>";
        }
        if ($("#avtex_submissionstatus").val() == "857220003") { //Full Proposal Invited, show create to full proposal
            $('table[data-name="header"]')[0].tBodies[0].rows[0].cells[0].innerHTML = "<button id='btnProposal' class='btn-default btn' onclick='proposaleDialog();  return false;'>Convert to Full Proposal</button>";
        }
    }
    else if($("#avtex_proposaltype").val() == "857220000")
    {
        pagetitle = 'White Paper : ' + $("#avtex_name").val();
    }

    

    $("li.active").text(pagetitle);

    if (currentStep == "1") {
<<<<<<< HEAD
        step1Load();
=======
        hideshowsteps(1);
>>>>>>> Sprint-Dev
    }

    $('table[data-name="document_templates"]').parents('div').first().addClass('doc-table')
    var docTitle = "<div id='uploadtitle' class='doc-title'><h3>Documents</h3>Attachments, such as relevant publication and graphs, are for supplementary information only and may not be reviewed.";
    docTitle += ("</div></br>");
    $('table[data-name="document_templates"]').before(docTitle);
    $('fieldset:visible legend').hide();
    $("#avtex_keypersonnel").closest('div').find('div.text-muted').hide();
    $("#avtex_potentialcoi").closest('div').find('div.text-muted').hide();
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
    var id = recParamVar;
    var callerid = userIdVar;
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
                            window.location.replace("../abstract?REC=" + id);
                        }
                        else if
                            (action == "proposal") {
                            window.location.replace("../full-proposal?REC=" + id);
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
    if ($("#avtex_primarycontact").val() == userIdVar) {
        createFullProposal(userIdVar);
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
                        createFullProposal(userIdVar);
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
    if ($("#avtex_primarycontact").val() == userIdVar) {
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
                        clone(userIdVar);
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
    var callerid = userIdVar;
    var id = recParamVar;
    var url = getCloneAbstractURL();
    var dataRequest = {
        portalsubmissionid: id,
        primaryuserid: userid,
        cloneuserid: callerid
    };
    ajaxCall(dataRequest, url, "clone");

}

// Step Loading Function
function hideshowsteps(currentStageInt){

    var summaryTabIndex = 8;
    if ($("#avtex_proposaltype").val() == "857220003")
    {
        summaryTabIndex = 8;
    }
    else if($("#avtex_proposaltype").val() == "857220000")
    {
        summaryTabIndex = 6;
    }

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






function getCreateFullProposalURL() {
    return createFullProposoalUrlVar;
}

function getCloneAbstractURL() {
    return cloneAbstractUrlVar;
}