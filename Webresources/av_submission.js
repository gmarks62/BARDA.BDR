function SwitchBPF(executionContext){
debugger;
    let formContext = executionContext.getFormContext();
		
	//4883 - this can cause script error and is not being used at all in this function - commented out
    //let submissionType = formContext.getAttribute("avtex_solicitationtype").getText();
	
	if (formContext.getAttribute("avtex_clientprocessid") != null){//4883
		let processId = formContext.getAttribute("avtex_clientprocessid").getValue();
		if(formContext.data.process.getActiveProcess()){
			let activeProcessId = formContext.data.process.getActiveProcess().getId();
			if(processId ){
				formContext.data.process.setActiveProcess(processId,callbackFunction);
			}
			}
		}//4883
    } 

function callbackFunction(result){
    if(result =="success"){
        console.log("SwitchBPF - Success");
    }
    else{
        console.log("SwitchBPF - Failed");
    }
}