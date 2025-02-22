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
