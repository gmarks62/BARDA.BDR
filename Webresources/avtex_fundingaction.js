function form_onload(executionContext) {

}

function onSave(executionContext) {
	debugger;
	var formContext = executionContext.getFormContext();	
	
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
		req.onreadystatechange = function() {
			if (this.readyState === 4) {
				req.onreadystatechange = null;
				if (this.status === 204) {
					//Success - No Return Data - Do Something
				} else {
					Xrm.Utility.alertDialog(this.statusText);
				}
			}
		};
		req.send(JSON.stringify(entity));
	}
	
	var appropriationID = getAppropriationID(formContext, allocationId);
	var bSuccess = false;
	
	if (appropriationID != null){
		
		var record = {};
		
		var totals = getAllocationTotalsForAppropriation(formContext, allocationId);
		
		record.avtex_fundingactionobligatedamountsum = Number(parseFloat(totals.avtex_fundingactionobligatedamountsum).toFixed(2)); // Currency
		record.avtex_fundingactionplanannualamountsum = Number(parseFloat(totals.avtex_fundingactionplanannualamountsum).toFixed(2)); // Currency
		record.avtex_fundingactionplanincrementalamountsum = Number(parseFloat(totals.avtex_fundingactionplanincrementalamountsum).toFixed(2)); // Currency
		record.avtex_fundingactionplannewamountsum = Number(parseFloat(totals.avtex_fundingactionplannewamountsum).toFixed(2)); // Currency

		var req = new XMLHttpRequest();
		req.open("PATCH", formContext.context.getClientUrl() + "/api/data/v9.2/avtex_appropriations("+appropriationID+")", false);
		req.setRequestHeader("OData-MaxVersion", "4.0");
		req.setRequestHeader("OData-Version", "4.0");
		req.setRequestHeader("Content-Type", "application/json; charset=utf-8");
		req.setRequestHeader("Accept", "application/json");
		req.setRequestHeader("Prefer", "odata.include-annotations=*");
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