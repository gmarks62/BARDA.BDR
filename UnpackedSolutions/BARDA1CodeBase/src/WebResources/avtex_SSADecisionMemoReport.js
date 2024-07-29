function openSSADecisionMemoReport(executionContext){
	debugger;
	var formContext = executionContext;
	var orgUrl = formContext.context.getClientUrl();  
	var action = "run";  
	var reportId = getReportId(executionContext);
	var recordid = formContext.data.entity.getId();//.replace("{", "").replace("}", "");  
	var url = orgUrl +  
	"/crmreports/viewer/viewer.aspx?id=" + reportId +  	
	"&action=" + action +
	"&context=records&recordstype=10182" +
	"&records=" + recordid +
	"&helpID=SSA_Decision_Memo.rdl";
	  //window.open("https://sprintdev.crm9.dynamics.com/crmreports/viewer/viewer.aspx?id=51c5db41-7455-ed11-bba2-001dd807278f&action=run&context=records&recordstype=10182&records={4CA7ABB4-0340-ED11-9DAF-001DD805EEDE}&helpID=SSA_Decision_Memo.rdl");
	window.open(url);
}

function getReportId(executionContext){
	var reportId = null;
	var req = new XMLHttpRequest();
	req.open("GET", executionContext.context.getClientUrl() + "/api/data/v9.1/reports?$select=reportid&$filter=name eq 'SSA_Decision_Memo'", false);
	req.setRequestHeader("OData-MaxVersion", "4.0");
	req.setRequestHeader("OData-Version", "4.0");
	req.setRequestHeader("Accept", "application/json");
	req.setRequestHeader("Content-Type", "application/json; charset=utf-8");
	req.setRequestHeader("Prefer", "odata.include-annotations=\"*\"");
	req.onreadystatechange = function() {
		if (this.readyState === 4) {
			req.onreadystatechange = null;
			if (this.status === 200) {
				var results = JSON.parse(this.response);
				for (var i = 0; i < results.value.length; i++) {
					var reportid = results.value[i]["reportid"];
					reportId = reportid;
				}
			} else {
				Xrm.Utility.alertDialog(this.statusText);
			}
		}
	};
	req.send();
	return reportId;
}