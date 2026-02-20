var timeoutInMiliseconds = 60000;
var timeoutId; 
var varTimeout;
var idleTimeX = 0;
var timeoutInMinutes = 60;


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
	//console.log('vartimeout is '+varTimeout);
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
		//resetTimerCountingDown();
	}
	
}
 
function setupTimers () {
	/*
    document.addEventListener("mousemove", resetTimer, false);
    document.addEventListener("mousedown", resetTimer, false);
    document.addEventListener("keypress", resetTimer, false);
    document.addEventListener("touchmove", resetTimer, false);
	varTimeout = timeoutInMiliseconds;
    startTimer();*/
		console.log('idle time in minute '+localStorage.getItem('idleTimeX'));
	var idleIntervalX = setInterval(timerIncrementX, 60000); // 1 minute
	$(this).mousemove(function (e) {
        setIdleTimeX(0);
		
    });
    $(this).keypress(function (e) {
        setIdleTimeX(0);
    });
}
 
 function timerIncrementX() {
    //idleTimeX = idleTimeX + 1;
	var currIdleTime = parseInt(getIdleTimeX());
	setIdleTimeX(currIdleTime + 1);
	var newIdleTime = parseInt(getIdleTimeX());
    if (newIdleTime == timeoutInMinutes)
	{
		doInactive();
	} 
	else if (newIdleTime == timeoutInMinutes+5) { // 55 minutes
		 setIdleTimeX(0);
		doInactive();
    }
}

function getIdleTimeX(){
	return localStorage.getItem('idleTimeX');
}

function setIdleTimeX(minX){
	//idleTimeX = minX;
	console.log('idle time in minute '+minX);
	localStorage.setItem('idleTimeX',minX);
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
	window.location.href = '../Account/Login/LogOff';
}

//Adds *Required validator to a control and the Page_Validators array
function addRequiredValidator(fieldName) {
    try {
        if ($("#" + fieldName) != undefined) {
            $("#" + fieldName).prop("required", true);
            $("#" + fieldName).closest(".control").prev().addClass("required"); // adds the '*'           
            var label = $("#" + fieldName + "_label").html();
            label = label.replace("*", "");
            // Create new validator
            var Requiredvalidator = document.createElement("span");
            Requiredvalidator.style.display = "none";
            Requiredvalidator.id = "RequiredFieldValidator" + fieldName;
            Requiredvalidator.controltovalidate = fieldName;
            Requiredvalidator.errormessage =
              "&lt;a href='#" +
              fieldName +
              "_label'&gt;" + label +
              " is a required field.&lt;/a&gt;";
            Requiredvalidator.initialvalue = "";
            Requiredvalidator.evaluationfunction = function () {
              var value = $("#" + fieldName).val();
                if (value == null || value == "") {
                    return false;
                } else {
                    return true;
                }
            };
            // Add the new validator to the page validators array:
            Page_Validators.push(Requiredvalidator);
        }
    } catch (error) {
        errorHandler(error);
    }
}

//Removes a *Required validator from a control and the Page_Validators array
function removeRequiredValidator(fieldName) {
    try {
        if ($("#" + fieldName) != undefined) {
            $("#" + fieldName).closest(".control").prev().removeClass("required"); 
            $("#" + fieldName).prop("required", false);

            for (i = 0; i < Page_Validators.length; i++) {
                if (Page_Validators[i].id == "RequiredFieldValidator" + fieldName) {
                    Page_Validators.splice(i);
                }
            }
        }
    } catch (error) {
        errorHandler(error);
    }
}
