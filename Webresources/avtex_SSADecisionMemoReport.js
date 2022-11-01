function openSSADecisionMemoReport(executionContext){
	debugger;
	var formContext = executionContext;
	var orgUrl = formContext.context.getClientUrl();  
	var action = "run";  
	var reportId = "51c5db41-7455-ed11-bba2-001dd807278f";
	var recordid = formContext.data.entity.getId();
	var url = orgUrl +  
	"/crmreports/viewer/viewer.aspx?id=" + reportId +  	
	"&action=" + action +
	"&context=records&recordstype=10182" +
	"&records=" + recordid +
	"&helpID=SSA_Decision_Memo.rdl";	  
	window.open(url);
}