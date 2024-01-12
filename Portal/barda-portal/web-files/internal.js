var timeoutInMiliseconds = 60000;
var timeoutId; 
var varTimeout;

function resetTimerCountingDown() { 

	varTimeout = 300000;
    window.clearTimeout(timeoutId)
    startTimer();
}

function resetTimer() { 
	varTimeout = timeoutInMiliseconds;
    window.clearTimeout(timeoutId)
    startTimer();
}

function startTimer() { 
	console.log('vartimeout is '+varTimeout);
    // window.setTimeout returns an Id that can be used to start and stop a timer
    timeoutId = window.setTimeout(doInactive, varTimeout);
}
  
function doInactive() {
	var dialogs = document.querySelectorAll('[role="dialog"]');
	var dialogExists = false;
	dialogs.forEach(function (el){
     if (el.className.indexOf("ui-dialog") > -1){
		 if (el.style.display != "none"){
			 dialogExists = true;
		 }
	 }
});
	if (dialogExists){
		console.log('dialog exits');
		signOut();
	}
	else {
		console.log('dialog does not exit');
		alertMessage('Your session is about to expire.  Please choose to Stay Signed in or Log Out otherwise you will be logged out automatically in 5 min.');	
		resetTimerCountingDown();
	}
	
}
 
function setupTimers () {
    document.addEventListener("mousemove", resetTimer, false);
    document.addEventListener("mousedown", resetTimer, false);
    document.addEventListener("keypress", resetTimer, false);
    document.addEventListener("touchmove", resetTimer, false);
	varTimeout = timeoutInMiliseconds;
    startTimer();
}
 
 function alertMessage(msg, val) {
  var $dialog = $("<div></div>")
    .html(msg)
    .dialog({
      resizable: false,
      width: "auto",
      title: "Warning",
      modal: true,
      buttons: {
        "Stay Signed In": function () {
          $(this).dialog("close");
        },
		"Log Out": function () {
          $(this).dialog("close");
		  signOut();
        }
      },
	  open: function(event, ui) {
		$('.ui-widget-overlay').css({ opacity: '.8' });
	  },
	  close: function(event, ui) {
        $(this).empty().dialog('destroy');
    }
    });

  $dialog.dialog("open");
}

function signOut(){
	window.location.href = 'https://bardadevportal.dynamics365portals.us/Account/Login/LogOff';
}
