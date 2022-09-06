var timeoutInMiliseconds = 60000;
var timeoutId; 


$(document).ready(function () {
    // do some other initialization
   /* {% assign expireTimeSpan = settings["Authentication/ApplicationCookie/ExpireTimeSpan"] %}
    console.log('{{expireTimeSpan }}');
    var expireTimeSpanStr = '{{expireTimeSpan }}';
    var expireTimeSpan = expireTimeSpanStr.split(":");
    if (expireTimeSpan.length == 3){
        var min =  expireTimeSpan[1];
        timeoutInMiliseconds = min*1000;
        console.log(timeoutInMiliseconds);
    }
    
    setupTimers();*/
});

function resetTimer() { 
    window.clearTimeout(timeoutId)
    startTimer();
}

function startTimer() { 
    // window.setTimeout returns an Id that can be used to start and stop a timer
    timeoutId = window.setTimeout(doInactive, timeoutInMiliseconds);
}
  
function doInactive() {
    alertMessage('Your session is about to expire.  Please choose to Stay Signed in or Log Out otherwise you will be logged out automatically in 5 min.');
    // does whatever you need it to actually do - probably signs them out or stops polling the server for info
}
 
function setupTimers () {
    document.addEventListener("mousemove", resetTimer, false);
    document.addEventListener("mousedown", resetTimer, false);
    document.addEventListener("keypress", resetTimer, false);
    document.addEventListener("touchmove", resetTimer, false);
     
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
        OK: function () {
          $(this).dialog("close");
        },
      },
    });

  $dialog.dialog("open");
}
