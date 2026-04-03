
var currentStep = $('#avtex_currentstep').val();
$(document).ready(function () {
    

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
    $('[data-name="tab_Step1_section_OnBehalfOfContact"]').parent().hide();
    var isYesChecked = $("#avtex_submittingonbehalfofanothercompany_1").is(":checked");
    if (isYesChecked == true){
        $('[data-name="tab_Step1_section_OnBehalfOfContact"]').parent().show();    
    }
    else {     
        $('[data-name="tab_Step1_section_OnBehalfOfContact"]').parent().hide();
    }


    var isYesChecked = $("#avtex_currentthisproduct_choice option:selected").val();
    if (isYesChecked == "1"){ 
        $("#avtex_ifyescontractorgrantname").parents('td').show();
        $("#avtex_federalfundingtype_entityname").parents('td').show(); 
    }
    else { 

        $("#avtex_ifyescontractorgrantname").parents('td').hide();
        $("#avtex_federalfundingtype_entityname").parents('td').hide(); 
    }

    var isYesChecked = $("#avtex_pendinganyproduct_choice option:selected").val();
      if (isYesChecked == "1"){ 
        $("#avtex_ifyespendingproposalsgrantscontracts").parents('td').show();   
      }
      else { 
       $("#avtex_ifyespendingproposalsgrantscontracts").parents('td').hide();   
      }

        var isYesChecked = $("#avtex_isproprietaryorconfidental_1").is(":checked");
  if(isYesChecked == true){
    $('[data-name="summary_Step6_section_Proprietary"]').parent().show();
  }
  else{
    $('[data-name="summary_Step6_section_Proprietary"]').parent().hide();
  }




    $("#UpdateButton").hide();
}


// Step Loading Function
function hideshowsteps(currentStageInt) {

    var summaryTabIndex = 7;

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


