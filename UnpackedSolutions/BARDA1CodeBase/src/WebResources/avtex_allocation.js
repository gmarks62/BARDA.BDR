function form_onload(executionContext) {

}

function onSave(executionContext) {
	debugger;
	var formContext = executionContext.getFormContext();	
	
	var flowUrl = getBardaBudgetHttpUrl(formContext);
	
	var allocationId = formContext.data.entity.getId();
	allocationId = allocationId.substring(1, allocationId.length - 1);

	var currentAllocationCRAmount = 0.00;
	var currentAllocationPBAmount = 0.00;

	if (formContext.getAttribute("avtex_plancramount") != null && formContext.getAttribute("avtex_plancramount").getValue() != null)
		currentAllocationCRAmount = formContext.getAttribute("avtex_plancramount").getValue();
	
	if (formContext.getAttribute("avtex_planpbamount") != null && formContext.getAttribute("avtex_planpbamount").getValue() != null)
		currentAllocationPBAmount = formContext.getAttribute("avtex_planpbamount").getValue();
	
	var appropriation = formContext.getAttribute("avtex_appropriationid");
	
	if (appropriation != null && appropriation.getValue() != null)
	{
		var planCRAmountValue = 0.00;
		var planPBAmountValue = 0.00;
		
		var appropriationId = appropriation.getValue()[0].id;
		appropriationId = appropriationId.substring(1, appropriationId.length - 1);
		
		var amounts = getAppropriationAmounts(formContext, appropriationId);

		var totalPlanCRAmount = getAllocationTotal(formContext, "avtex_plancramount", appropriationId, allocationId, currentAllocationCRAmount);//avtex_allocationplancramountsum
		var totalPlanPBAmount = getAllocationTotal(formContext, "avtex_planpbamount", appropriationId, allocationId, currentAllocationPBAmount);//avtex_allocationplanpbamountsum
		
		var remainingPlanCRAmount = amounts.avtex_plancramount - totalPlanCRAmount;//avtex_allocationremainingplancramount
		var remainingPlanPBAmount = amounts.avtex_planpbamount - totalPlanPBAmount;//avtex_allocationremainingplanpbamount				
	
		var bSuccess = false;
		var record = {};
		record.AppropriationID = appropriationId;
		record.RollupType = "Allocation to Appropriation";
		record.avtex_allocationplancramountsum = totalPlanCRAmount;
		record.avtex_allocationplanpbamountsum = totalPlanPBAmount;
		record.avtex_plancramount = amounts.avtex_plancramount;//remainingPlanCRAmount; 
		record.avtex_planpbamount = amounts.avtex_planpbamount;//remainingPlanPBAmount;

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
	
		entity.avtex_allocationplancramountsum = Number(parseFloat(totalPlanCRAmount).toFixed(2));
		entity.avtex_allocationplanpbamountsum = Number(parseFloat(totalPlanPBAmount).toFixed(2));

		entity.avtex_allocationremainingplancramount = Number(parseFloat(remainingPlanCRAmount).toFixed(2));
		entity.avtex_allocationremainingplanpbamount = Number(parseFloat(remainingPlanPBAmount).toFixed(2));
		
		
		var req = new XMLHttpRequest();
		req.open("PATCH", formContext.context.getClientUrl() + "/api/data/v9.1/avtex_appropriations(" + appropriationId + ")", false);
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
					bSuccess = true;
				} else {
					if (this.responseText == "" || this.responseText == null)					
						Xrm.Utility.alertDialog("Error incurred while updating the related Appropriation Record");
					else
						Xrm.Utility.alertDialog(this.responseText);
				}
			}
		};
		req.send(JSON.stringify(entity));
		*/
	}	
	
	var budgetPlanningTab = formContext.ui.tabs.get("Budget_Planning_Tab");
	var activeSpendTab = formContext.ui.tabs.get("Active_Spend_Tab");
	
	var bpState = budgetPlanningTab.getDisplayState();
	var asState = activeSpendTab.getDisplayState();
	
	if (bSuccess){
		if (bpState == 'expanded'){
			//active spend
			resetPage(formContext, "WebResource_ActiveSpendAllocationAppropriationSubpage");			
			//budget planning
			resetPage(formContext, "WebResource_BudgetAllocationAppropriationSubpage");
		}else if(asState == 'expanded'){
			//budget planning
			resetPage(formContext, "WebResource_BudgetAllocationAppropriationSubpage");
			//active spend
			resetPage(formContext, "WebResource_ActiveSpendAllocationAppropriationSubpage");			
		}
	}
}

function resetPage(formContext, page, delay){
	var webResource = formContext.getControl(page);
	var src = webResource.getSrc();

	var aboutBlank = "about:blank";
	webResource.setSrc(aboutBlank);

	setTimeout(function(){ 
		webResource.setSrc(src);
		}, 5000);
}

function getAllocationTotal(formContext, plan, appropriationId, allocationId, amount){
	var totalAmount = 0.00;
	var req = new XMLHttpRequest();
	req.open("GET", formContext.context.getClientUrl() + "/api/data/v9.2/avtex_allocations?$select=" + plan + "&$filter=_avtex_appropriationid_value eq " + appropriationId + " and statecode eq 0&$count=true", false);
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
						if (avtex_allocationid.toLowerCase() == allocationId.toLowerCase()){
							totalAmount += amount;
						}else{
							totalAmount += avtex_planamount;
						}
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

function getAppropriationAmounts(formContext, appropriationId){
	var amounts = {};
	var req = new XMLHttpRequest();
	req.open("GET", formContext.context.getClientUrl() + "/api/data/v9.2/avtex_appropriations("+appropriationId+")?$select=avtex_plancramount,avtex_planpbamount&$filter=statecode eq 0", false);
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
				var avtex_appropriationid = result["avtex_appropriationid"]; // Guid
				var avtex_plancramount = result["avtex_plancramount"]; // Currency
				amounts.avtex_plancramount = avtex_plancramount;
				var avtex_planpbamount = result["avtex_planpbamount"]; // Currency
				amounts.avtex_planpbamount = avtex_planpbamount;
			} else {
				console.log(this.responseText);
			}
		}
	};
	req.send();	
	return amounts;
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
