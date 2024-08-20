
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

    var resetUrl = "{{ settings['Authentication/OpenIdConnect/b2c/PasswordResetUrl'] }}"
    var html = $('<div class="panel panel-default nav-profile"><div class="panel-heading"><div class="panel-title"><span class="fa fa-lock"></span><span>Security</span></div></div><div class="list-group nav-profile"><a class="list-group-item " href="' + resetUrl + '" title="Change Password"> <span>Change Password</span></a></div></div>')
    $(".profile-info").parent().append(html);

    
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
