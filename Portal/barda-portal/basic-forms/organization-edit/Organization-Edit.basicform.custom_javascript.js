
var idleTime = 0;
$(document).ready(function () {
   // $('table[data-name="hiddenSection"]').css("display","none");
$("#avtex_federalfundingtypeid_name").parents('td').hide();
if ($("#avtex_organizationstatus").val() == "7f1f2b4b-868c-e911-a97b-001dd800a749"){
    $("#avtex_organizationstatus_name").attr("value","Provisional");
$("#avtex_organizationstatus_id").attr("value","d17e3045-868c-e911-a97b-001dd800a749");
$("#avtex_organizationstatus_entityname").attr("value","avtex_reviewstatus");
}
$('#UpdateButton').after("&nbsp;&nbsp;<button class='disconnect-button btn-default btn' type='button'>Disconnect</button>");
$(".disconnect-button").on("click", function() {
    window.location.replace("https://"+window.location.hostname+"/disconnect-contact?ID="+$("#EntityFormControl_EntityFormView_EntityID").val());
});

    //Increment the idle time counter every minute.
    var idleInterval = setInterval(timerIncrement, 66000); // 1 minute
    //Zero the idle timer on mouse movement.
    $(this).mousemove(function (e) {
        idleTime = 0;
    });
    $(this).keypress(function (e) {
        idleTime = 0;
    });
});
function timerIncrement() {
    idleTime = idleTime + 1;
    var timeoutExist = alertTimeoutExist();
    if (idleTime == 15 && timeoutExist == false) { // 15 minutes  
    idleTime = 0;
    //$( "input[value='Save']").click();
    $("#UpdateButton").click()
    }
}

function alertTimeoutExist(){
		var dialogs = document.querySelectorAll('[role="dialog"]');
	var dialogExists = false;
	dialogs.forEach(function (el){
     if (el.className.indexOf("ui-dialog") > -1){
		 if (el.style.display != "none"){
			 dialogExists = true;
		 }
	 }
});
return dialogExists;
}