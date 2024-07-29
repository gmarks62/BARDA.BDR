function onRegardingChange(executionContext)
{
	debugger;
	var formContext = typeof executionContext != 'undefined' ? executionContext.getFormContext() : Xrm.Page;
	
	var regarding = formContext.getAttribute("regardingobjectid");
	var regardingValue = null;
	var regardingValueId = null;
	
	if (regarding != null)
	{
		regardingValue = formContext.getAttribute("regardingobjectid").getValue();
		
		if (regardingValue != null)
		{
			regardingValueId = regardingValue[0].id;
			
			if (regardingValueId.includes('{'))
				regardingValueId = regardingValueId.substring(1, regardingValueId.length - 1);			
			
			var req = new XMLHttpRequest();
			req.open("GET", Xrm.Utility.getGlobalContext().getClientUrl() + "/api/data/v9.2/incidents("+regardingValueId+")?$select=_avtex_categoryid_value,_avtex_subcategory_value", false);
			req.setRequestHeader("OData-MaxVersion", "4.0");
			req.setRequestHeader("OData-Version", "4.0");
			req.setRequestHeader("Content-Type", "application/json; charset=utf-8");
			req.setRequestHeader("Accept", "application/json");
			req.setRequestHeader("Prefer", "odata.include-annotations=*");
			req.onreadystatechange = function () {
				if (this.readyState === 4) {
					req.onreadystatechange = null;
					if (this.status === 200) {
						var result = JSON.parse(this.response);
						console.log(result);
						// Columns
						var incidentid = result["incidentid"]; // Guid
						var avtex_categoryid = result["_avtex_categoryid_value"]; // Lookup
						var avtex_categoryid_formatted = result["_avtex_categoryid_value@OData.Community.Display.V1.FormattedValue"];
						var avtex_categoryid_lookuplogicalname = result["_avtex_categoryid_value@Microsoft.Dynamics.CRM.lookuplogicalname"];
						var avtex_subcategory = result["_avtex_subcategory_value"]; // Lookup
						var avtex_subcategory_formatted = result["_avtex_subcategory_value@OData.Community.Display.V1.FormattedValue"];
						var avtex_subcategory_lookuplogicalname = result["_avtex_subcategory_value@Microsoft.Dynamics.CRM.lookuplogicalname"];
						
						var queueId = null;
						
						if (avtex_categoryid_formatted == "BARDA Application")
						{
							queueId = getEnvironmentVariableValueByName("BARDA Admin Inbox");
							setFromActivityParty(formContext, queueId);
						}
						else if (avtex_categoryid_formatted == "BARDA Website")
						{
							switch(avtex_subcategory_formatted)
							{
								case "CHEMM":
								case "REMM":
								case "REMM/CHEMM":
									queueId = getEnvironmentVariableValueByName("REMM Support Email");
									setFromActivityParty(formContext, queueId);
									break;
									
								case "DRIVe":
									queueId = getEnvironmentVariableValueByName("DRIVe Webmaster Email");
									setFromActivityParty(formContext, queueId);
									break;
									
								case "MCM.gov":
									queueId = getEnvironmentVariableValueByName("MCM Email");
									setFromActivityParty(formContext, queueId);
									break;
							}
						}
						
					} else {
						console.log(this.responseText);
					}
				}
			};
			req.send();				
		}
	}
}

function getEnvironmentVariableValueByName(envVariableName)
{
	var envVariableValue = null;
	
	var req = new XMLHttpRequest();
	req.open("GET", Xrm.Utility.getGlobalContext().getClientUrl() + "/api/data/v9.2/environmentvariabledefinitions?$filter=displayname eq '"+envVariableName+"'", false);
	req.setRequestHeader("OData-MaxVersion", "4.0");
	req.setRequestHeader("OData-Version", "4.0");
	req.setRequestHeader("Content-Type", "application/json; charset=utf-8");
	req.setRequestHeader("Accept", "application/json");
	req.setRequestHeader("Prefer", "odata.include-annotations=*");
	req.onreadystatechange = function () {
		if (this.readyState === 4) {
			req.onreadystatechange = null;
			if (this.status === 200) {
				var results = JSON.parse(this.response);
				console.log(results);
				for (var i = 0; i < results.value.length; i++) {
					var result = results.value[i];
					// Columns
					var environmentvariabledefinitionid = result["environmentvariabledefinitionid"]; // Guid
					
					if (environmentvariabledefinitionid != null)
					{
						var req1= new XMLHttpRequest();
						req1.open("GET", Xrm.Utility.getGlobalContext().getClientUrl() + "/api/data/v9.2/environmentvariablevalues?$select=value&$filter=_environmentvariabledefinitionid_value eq " + environmentvariabledefinitionid, false);
						req1.setRequestHeader("OData-MaxVersion", "4.0");
						req1.setRequestHeader("OData-Version", "4.0");
						req1.setRequestHeader("Content-Type", "application/json; charset=utf-8");
						req1.setRequestHeader("Accept", "application/json");
						req1.setRequestHeader("Prefer", "odata.include-annotations=*");
						req1.onreadystatechange = function () {
							if (this.readyState === 4) {
								req.onreadystatechange = null;
								if (this.status === 200) {
									var results = JSON.parse(this.response);
									console.log(results);
									for (var i = 0; i < results.value.length; i++) {
										var result = results.value[i];
										// Columns
										var environmentvariablevalueid = result["environmentvariablevalueid"]; // Guid
										var value = result["value"]; // Multiline Text
										envVariableValue = value;
									}
								} else {
									console.log(this.responseText);
								}
							}
						};
						req1.send();	
					}					
					
				}
			} else {
				console.log(this.responseText);
			}
		}
	};
	req.send();
	
	return envVariableValue;
}

function setFromActivityParty(formContext, queueId)
{
	var req = new XMLHttpRequest();
	req.open("GET", Xrm.Utility.getGlobalContext().getClientUrl() + "/api/data/v9.2/queues("+queueId+")?$select=queueid,name", false);
	req.setRequestHeader("OData-MaxVersion", "4.0");
	req.setRequestHeader("OData-Version", "4.0");
	req.setRequestHeader("Content-Type", "application/json; charset=utf-8");
	req.setRequestHeader("Accept", "application/json");
	req.setRequestHeader("Prefer", "odata.include-annotations=*");
	req.onreadystatechange = function () {
		if (this.readyState === 4) {
			req.onreadystatechange = null;
			if (this.status === 200) {
				var result = JSON.parse(this.response);
				console.log(result);
				// Columns
				var queueid = result["queueid"]; // Guid
				var name = result["name"]; // Text
				
				var fromParty = formContext.getAttribute("from");
				var partyList = new Array();
				
				partyList[0] = new Object();
				partyList[0].id = queueid;
				partyList[0].name = name;
				partyList[0].entityType = "queue";
				
				fromParty.setValue(partyList);
				
			} else {
				console.log(this.responseText);
			}
		}
	};
	req.send();
}