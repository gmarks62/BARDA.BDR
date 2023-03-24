
var idleTime = 0;
$(document).ready(function () {

   $("#ProfileFormView").parents('fieldset').hide();
    //Increment the idle time counter every minute.
    var idleInterval = setInterval(timerIncrement, 66000); // 1.1 minute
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
    //$( "input[value='Update']").click();
    $("#UpdateButton").click();
    //    window.location.reload();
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

if('{{request.params.Message}}' == "ChangePasswordSuccess")
{
    webapi.safeAjax({
            type: "PATCH",
            url: "/_api/contacts({{user.Id}})",
            contentType: "application/json",
            data: JSON.stringify({"avtex_passwordlastupdatedon": new Date()}),
            success: function (res) {
                console.log(res);
            }
        });
}