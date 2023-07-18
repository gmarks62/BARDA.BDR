function form_onload(executionContext) {

}

function onSave(executionContext) {
	debugger;
	var formContext = executionContext.getFormContext();	
	var flowUrl = getBardaBudgetHttpUrl(formContext);
	
	if (formContext.getAttribute("avtex_allocation") == null || formContext.getAttribute("avtex_allocation").getValue() == null)
		return;
	
	var allocation = formContext.getAttribute("avtex_allocation").getValue();
	var allocationId = allocation[0].id;
	allocationId = allocationId.substring(1, allocationId.length - 1);

	var planExistingAmount = 0.00;
	var planNewAmount = 0.00;
	var planIncrementalAmount = 0.00;
	var planPJAmount = 0.00;
	var obligatedAmount = 0.00;

	if (formContext.getAttribute("avtex_planexistingamount") != null && formContext.getAttribute("avtex_planexistingamount").getValue() != null)
		planExistingAmount = formContext.getAttribute("avtex_planexistingamount").getValue();
	
	if (formContext.getAttribute("avtex_plannewamount") != null && formContext.getAttribute("avtex_plannewamount").getValue() != null)
		planNewAmount = formContext.getAttribute("avtex_plannewamount").getValue();
	
	if (formContext.getAttribute("avtex_planincrementalamount") != null && formContext.getAttribute("avtex_planincrementalamount").getValue() != null)
		planIncrementalAmount = formContext.getAttribute("avtex_planincrementalamount").getValue();
	
	if (formContext.getAttribute("avtex_planpjamount") != null && formContext.getAttribute("avtex_planpjamount").getValue() != null)
		planPJAmount = formContext.getAttribute("avtex_planpjamount").getValue();	
	
	if (formContext.getAttribute("avtex_obligatedamount") != null && formContext.getAttribute("avtex_obligatedamount").getValue() != null)
		obligatedAmount = formContext.getAttribute("avtex_obligatedamount").getValue();	
	
	var allocation = formContext.getAttribute("avtex_allocation");
	
	if (allocation != null && allocation.getValue() != null)
	{
		var planExistingAmountValue = 0.00;
		var planNewAmountValue = 0.00;
		var planIncrementalAmountValue = 0.00;
		var planPJAmountValue = 0.00;
		var obligatedAmountValue = 0.00;
		
		var allocationId = allocation.getValue()[0].id;
		allocationId = allocationId.substring(1, allocationId.length - 1);		
		
		var totalPlanExistingAmount = getFundingActionTotal(formContext, "avtex_planexistingamount", allocationId);
		var totalPlanNewAmount = getFundingActionTotal(formContext, "avtex_plannewamount", allocationId);
		var totalPlanIncrementalAmount = getFundingActionTotal(formContext, "avtex_planincrementalamount", allocationId);
		var totalPlanAnnualAmount = getFundingActionTotal(formContext, "avtex_planannualamount", allocationId);
		var totalObligatedAmount = getFundingActionTotal(formContext, "avtex_obligatedamount", allocationId);	

		//Xrm.Utility.showProgressIndicator("Initializing Rollup to Allocation and Appropriation records");
		//var budgetID = getBardaBudgetUserID(formContext);		
		//Xrm.Utility.closeProgressIndicator();
		
		var bSuccess = false;
		var record = {};
		record.AllocationID = allocationId;
		record.RollupType = "Funding Action to Allocation";
		record.totalPlanExistingAmount = totalPlanExistingAmount;
		record.totalPlanNewAmount = totalPlanNewAmount;
		record.totalPlanIncrementalAmount = totalPlanIncrementalAmount;
		record.totalPlanAnnualAmount = totalPlanAnnualAmount;
		record.totalObligatedAmount = totalObligatedAmount;

		var req = new XMLHttpRequest();
		//req.open("POST", "https://prod-01.usgovtexas.logic.azure.us:443/workflows/fe14ab7811a544cbbc34fd1aa69c9ca1/triggers/manual/paths/invoke?api-version=2016-06-01&sp=%2Ftriggers%2Fmanual%2Frun&sv=1.0&sig=FGKqGhQaogSr40sw6T2Wmc0Voog_g4MrSq-Axum1GUg", false);
		req.open("POST", flowUrl, false);
		req.setRequestHeader("OData-MaxVersion", "4.0");
		req.setRequestHeader("OData-Version", "4.0");
		req.setRequestHeader("Content-Type", "application/json; charset=utf-8");
		req.setRequestHeader("Accept", "application/json");
		req.setRequestHeader("Prefer", "odata.include-annotations=*");
		req.onreadystatechange = function () {
			if (this.readyState === 4) {
				req.onreadystatechange = null;
				if (this.status === 200) {
					bSuccess = true;
				} else {
					console.log(this.responseText);
				}
			}
		};
		req.send(JSON.stringify(record));			
		
		/*
		var entity = {};
	
		entity.avtex_fundingactionobligatedamountsum = Number(parseFloat(totalObligatedAmount).toFixed(2));
		entity.avtex_fundingactionplanannualamountsum = Number(parseFloat(totalPlanAnnualAmount).toFixed(2));
		entity.avtex_fundingactionplanexistingamountsum = Number(parseFloat(totalPlanExistingAmount).toFixed(2));
		entity.avtex_fundingactionplanincrementalamountsum = Number(parseFloat(totalPlanIncrementalAmount).toFixed(2));
		entity.avtex_fundingactionplannewamountsum = Number(parseFloat(totalPlanNewAmount).toFixed(2));		
		
		var req = new XMLHttpRequest();
		req.open("PATCH", formContext.context.getClientUrl() + "/api/data/v9.1/avtex_allocations(" + allocationId + ")", true);
		req.setRequestHeader("OData-MaxVersion", "4.0");
		req.setRequestHeader("OData-Version", "4.0");
		req.setRequestHeader("Accept", "application/json");
		req.setRequestHeader("Content-Type", "application/json; charset=utf-8");
		req.setRequestHeader("CallerObjectId", budgetID);
		req.onreadystatechange = function() {
			if (this.readyState === 4) {
				req.onreadystatechange = null;
				if (this.status === 204) {
					//Success - No Return Data - Do Something
				} else {
					if (this.responseText == "" || this.responseText == null)
						Xrm.Utility.alertDialog("Error incurred while updating the related Allocation Record");
					else
						Xrm.Utility.alertDialog(this.responseText);
				}
			}
		};
		req.send(JSON.stringify(entity));
		*/
	}
	
	var appropriationID = getAppropriationID(formContext, allocationId);
	var bSuccess = false;
	
	if (appropriationID != null){				
	
		var record = {};
		record.AppropriationID = appropriationID;
		
		var totals = getAllocationTotalsForAppropriation(formContext, allocationId);		

		record.RollupType = "Funding Action to Appropriation";
		record.avtex_fundingactionobligatedamountsum = Number(parseFloat(totals.avtex_fundingactionobligatedamountsum).toFixed(2)); // Currency
		record.avtex_fundingactionplanannualamountsum = Number(parseFloat(totals.avtex_fundingactionplanannualamountsum).toFixed(2)); // Currency
		record.avtex_fundingactionplanincrementalamountsum = Number(parseFloat(totals.avtex_fundingactionplanincrementalamountsum).toFixed(2)); // Currency
		record.avtex_fundingactionplannewamountsum = Number(parseFloat(totals.avtex_fundingactionplannewamountsum).toFixed(2)); // Currency	
		record.avtex_fundingactionplanexistingamountsum = Number(parseFloat(totals.avtex_fundingactionplanexistingamountsum).toFixed(2)); // Currency	
		

		var req = new XMLHttpRequest();
		//req.open("POST", "https://prod-01.usgovtexas.logic.azure.us:443/workflows/fe14ab7811a544cbbc34fd1aa69c9ca1/triggers/manual/paths/invoke?api-version=2016-06-01&sp=%2Ftriggers%2Fmanual%2Frun&sv=1.0&sig=FGKqGhQaogSr40sw6T2Wmc0Voog_g4MrSq-Axum1GUg", false);
		req.open("POST", flowUrl, false);
		req.setRequestHeader("OData-MaxVersion", "4.0");
		req.setRequestHeader("OData-Version", "4.0");
		req.setRequestHeader("Content-Type", "application/json; charset=utf-8");
		req.setRequestHeader("Accept", "application/json");
		req.setRequestHeader("Prefer", "odata.include-annotations=*");
		req.onreadystatechange = function () {
			if (this.readyState === 4) {
				req.onreadystatechange = null;
				if (this.status === 200) {
					bSuccess = true;
				} else {
					console.log(this.responseText);
				}
			}
		};
		req.send(JSON.stringify(record));	
		
		/*
		

		var req = new XMLHttpRequest();
		req.open("PATCH", formContext.context.getClientUrl() + "/api/data/v9.2/avtex_appropriations("+appropriationID+")", false);
		req.setRequestHeader("OData-MaxVersion", "4.0");
		req.setRequestHeader("OData-Version", "4.0");
		req.setRequestHeader("Content-Type", "application/json; charset=utf-8");
		req.setRequestHeader("Accept", "application/json");
		req.setRequestHeader("Prefer", "odata.include-annotations=*");
		req.setRequestHeader("CallerObjectId", budgetID);
		req.onreadystatechange = function () {
			if (this.readyState === 4) {
				req.onreadystatechange = null;
				if (this.status === 204) {
					console.log("Record updated");
					bSuccess = true;
				} else {
					console.log(this.responseText);
				}
			}
		};
		req.send(JSON.stringify(record));	
		*/		
	}
	
	var budgetPlanningTab = formContext.ui.tabs.get("Budget_Planning_Tab");
	var activeSpendTab = formContext.ui.tabs.get("Active_Spend_Tab");
	
	var bpState = budgetPlanningTab.getDisplayState();
	var asState = activeSpendTab.getDisplayState();
	
	if (bSuccess){
		if (bpState == 'expanded'){			
			//active spend
			resetPage(formContext, "WebResource_ActiveSpendFundingActionAppropriationSubpage");
			resetPage(formContext, "WebResource_ActiveSpendFundingActionAllocation");			
			
			//budget planning
			resetPage(formContext, "WebResource_BudgetFundingActionAppropriationSubpage");
			resetPage(formContext, "WebResource_BudgetFundingActionAllocationSubpage");	
		}else if(asState == 'expanded'){
			//budget planning
			resetPage(formContext, "WebResource_BudgetFundingActionAppropriationSubpage");
			resetPage(formContext, "WebResource_BudgetFundingActionAllocationSubpage");				
			
			//active spend
			resetPage(formContext, "WebResource_ActiveSpendFundingActionAppropriationSubpage");
			resetPage(formContext, "WebResource_ActiveSpendFundingActionAllocation");			
		}
	}	
}

function resetPage(formContext, page){
	var webResource = formContext.getControl(page);
	var src = webResource.getSrc();

	var aboutBlank = "about:blank";
	webResource.setSrc(aboutBlank);

	setTimeout(function(){ 
		webResource.setSrc(src);
		}, 5000);
}

function getAllocationTotalsForAppropriation(formContext, allocationID){
	
	var allocation = {};
	
	var req = new XMLHttpRequest();
	req.open("GET", formContext.context.getClientUrl() + "/api/data/v9.2/avtex_allocations("+allocationID+")?$select=avtex_fundingactionobligatedamountsum,avtex_fundingactionplanannualamountsum,avtex_fundingactionplanexistingamountsum,avtex_fundingactionplanincrementalamountsum,avtex_fundingactionplannewamountsum", false);	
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
				var avtex_allocationid = result["avtex_allocationid"]; // Guid
				allocation.avtex_fundingactionobligatedamountsum = result["avtex_fundingactionobligatedamountsum"]; // Currency
				allocation.avtex_fundingactionplanannualamountsum = result["avtex_fundingactionplanannualamountsum"]; // Currency
				allocation.avtex_fundingactionplanexistingamountsum = result["avtex_fundingactionplanexistingamountsum"]; // Currency
				allocation.avtex_fundingactionplanincrementalamountsum = result["avtex_fundingactionplanincrementalamountsum"]; // Currency
				allocation.avtex_fundingactionplannewamountsum = result["avtex_fundingactionplannewamountsum"]; // Currency
			} else {
				console.log(this.responseText);
			}
		}
	};
	req.send();	
	return allocation;
}

function getAppropriationID(formContext, allocationID){
	var appropriationID = null;
	var req = new XMLHttpRequest();
	req.open("GET", formContext.context.getClientUrl() + "/api/data/v9.2/avtex_allocations("+allocationID+")?$select=_avtex_appropriationid_value", false);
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
				var avtex_allocationid = result["avtex_allocationid"]; // Guid
				var avtex_appropriationid = result["_avtex_appropriationid_value"]; // Lookup
				appropriationID = avtex_appropriationid;
				var avtex_appropriationid_formatted = result["_avtex_appropriationid_value@OData.Community.Display.V1.FormattedValue"];
				var avtex_appropriationid_lookuplogicalname = result["_avtex_appropriationid_value@Microsoft.Dynamics.CRM.lookuplogicalname"];
			} else {
				console.log(this.responseText);
			}
		}
	};
	req.send();	
	return appropriationID;
}

function getFundingActionTotal(formContext, plan, allocationId, amount){
	var totalAmount = 0.00;
	var req = new XMLHttpRequest();
	req.open("GET", formContext.context.getClientUrl() + "/api/data/v9.2/avtex_fundingactions?$select=" + plan + "&$filter=_avtex_allocation_value eq " + allocationId + " and statecode eq 0&$count=true", false);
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
				var odata_count = results["@odata.count"];
				for (var i = 0; i < results.value.length; i++) {
					var result = results.value[i];
					// Columns
					var avtex_allocationid = result["avtex_allocationid"]; // Guid
					var avtex_planamount = result[plan]; // Currency
					if (avtex_planamount != null){
						totalAmount += avtex_planamount;
					}
				}
			} else {
				console.log(this.responseText);
			}
		}
	};
	req.send();	
	return totalAmount;
}

/*
function getBardaBudgetUserID(formContext){
	var guid = null;
	var req = new XMLHttpRequest();
	req.open("GET", "https://prod-19.usgovtexas.logic.azure.us:443/workflows/533398cf5ebc4f6b97f06e68f4409c1c/triggers/manual/paths/invoke?api-version=2016-06-01&sp=%2Ftriggers%2Fmanual%2Frun&sv=1.0&sig=x4RNN2YUXLYhiYyzLPRN7FjeRsIuAbkl4TkD0dpv7ck", false);
	req.setRequestHeader("OData-MaxVersion", "4.0");
	req.setRequestHeader("OData-Version", "4.0");
	req.setRequestHeader("Content-Type", "application/json; charset=utf-8");
	req.setRequestHeader("Accept", "application/json");
	req.setRequestHeader("Prefer", "odata.include-annotations=*");
	req.onreadystatechange = function () {
		if (this.readyState === 4) {
			req.onreadystatechange = null;
			if (this.status === 200) {
				guid = this.responseText;
				console.log(this.responseText);
			}else{
				console.log(this.responseText);
			}
		}else{
			console.log(this.responseText);
		}
	}
	req.send();
	return guid;
}
*/

function getBardaBudgetHttpUrl(formContext){
	var URL = null;
	
	var req = new XMLHttpRequest();
	req.open("GET", formContext.context.getClientUrl() + "/api/data/v9.2/environmentvariabledefinitions?$select=environmentvariabledefinitionid,defaultvalue&$filter=schemaname eq 'avtex_BudgetRollupFlowURL'", false);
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
					var defaultValue = result["defaultvalue"]; 
					
					var innerReq = new XMLHttpRequest();
					innerReq.open("GET", Xrm.Utility.getGlobalContext().getClientUrl() + "/api/data/v9.2/environmentvariablevalues?$select=value&$filter=_environmentvariabledefinitionid_value eq " + environmentvariabledefinitionid, false);
					innerReq.setRequestHeader("OData-MaxVersion", "4.0");
					innerReq.setRequestHeader("OData-Version", "4.0");
					innerReq.setRequestHeader("Content-Type", "application/json; charset=utf-8");
					innerReq.setRequestHeader("Accept", "application/json");
					innerReq.setRequestHeader("Prefer", "odata.include-annotations=*");
					innerReq.onreadystatechange = function () {
						if (this.readyState === 4) {
							innerReq.onreadystatechange = null;
							if (this.status === 200) {
								var results = JSON.parse(this.response);
								console.log(results);
								for (var i = 0; i < results.value.length; i++) {
									var result = results.value[i];
									// Columns
									var environmentvariablevalueid = result["environmentvariablevalueid"]; // Guid
									var value = result["value"];
									
									if (value == "" || value == null)
										URL = defaultValue;
									else
										URL = value;
								}
							} else {
								console.log(this.responseText);
							}
						}
					};
					innerReq.send();					
					
				}
			} else {
				console.log(this.responseText);
			}
		}
	};
	req.send();	
	return URL;
}