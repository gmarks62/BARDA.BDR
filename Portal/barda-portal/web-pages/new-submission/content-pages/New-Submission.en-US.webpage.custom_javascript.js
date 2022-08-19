if ($('#avtex_organizationid option').length <= 1) {
   
    $('#av_currentstep').val('1');
    $('#avtex_organizationid').parents('td').hide();

} else {
    $('#avtex_organizationid').parents('td').show();
    $('#av_currentstep').val('2');
  
}


// Set all required field client side
$(document).ready(function () {
    debugger;
    $("#WebResource_ContactOrgCards").hide();
    $('.required-field').parents('td').find('.info label').after("<span class='required-indicator'>*</span>");

    if(window.location.href.indexOf("?new-organization=") > -1) {
        $("table[data-name='orgCreate']").show();
        $("table[data-name='orgSelect']").hide();
        window.setInterval(function(){
var reqlength = $('.required-field').length;

    var value = $('.required-field').filter(function () {
        return this.value != '';
    });

    if (value.length>=0 && (value.length !== reqlength)) {
        $('#InsertButton').hide();
    } else {
        $('#InsertButton').show();
    }
  }, 200);
}
    else {
        $("table[data-name='orgSelect']").show();
  	    $("table[data-name='orgCreate']").hide();
      
    }

  $("#av_submissiontypeid_name").attr("value","EZ BAA");
  // $("#av_submissiontypeid_name").attr("value","BAA (Full Proposal)");
  $("#av_submissiontypeid").attr("value","14a180d8-6f66-eb11-a812-001dd80099a1");
 // $("#av_submissiontypeid").attr("value","0b3aed46-99b0-ea11-a812-001dd8018866");
  $("#av_submissiontypeid_entityname").attr("value","av_submissiontype");


  $("#avtex_proposaltype").val("857220001");

  $("#WebResource_NewSubmissionOptions").load(function(){
       var webresource = document.getElementById("WebResource_NewSubmissionOptions").contentDocument;
var findOrgButton = webresource.getElementsByClassName('find-organization')[0];
var createOrgButton = webresource.getElementsByClassName('create-organization')[0];
findOrgButton.onclick = function(e) {e.preventDefault(); 
 window.location.href = '../get-started-new?neworg=1';
 return false; }; 
createOrgButton.onclick = function(e) {e.preventDefault(); 
 window.location.href = '../new-organization';
 return false; }; 
  });
});

function saveForm() {
  $('#av_currentstep').val('2');
  $('#InsertButton').click();
  $('#UpdateButton').click();
}


// Add bottom nav to 