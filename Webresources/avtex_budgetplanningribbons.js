function getAccessForBudgetAccountUser(executionContext) {
	debugger;
	
	var formContext = executionContext;
	var userSettings = Xrm.Utility.getGlobalContext().userSettings;
	var currentuserid = userSettings.userId;
	var userRoles = userSettings.securityRoles;		
	var value = true;
	
	var roles = getBARDABudgetRoles();
	if (roles != null){
		for(i = 0; i < roles.length; i++){
			var role = roles[i].split(';');
			if (role[0] == 'BARDA Budget Account User'){
				var bardaBudgetAccountUserID = role[1];
				for (var i = 0; i < userRoles.length; i++) {
					if (userRoles[i].toUpperCase() == bardaBudgetAccountUserID.toUpperCase()) {
						value = false;
						break;
					}
				}
			}
		}
	}
	return value;
}

function getAccessForAllBudgetUsers(executionContext) {
	debugger;
	var formContext = executionContext;
	var userSettings = Xrm.Utility.getGlobalContext().userSettings;
	var currentuserid = userSettings.userId;
	var userRoles = userSettings.securityRoles;	
	var value = true;
	
	var roles = getBARDABudgetRoles();
	var bardaBudgetAccountUserID = "";
	var bardaBudgetUserID = "";
	var bardaBudgetODTeam = "";
	
	if (roles != null){
		for(i = 0; i < roles.length; i++){
			var role = roles[i].split(';');
			if (role[0] == 'BARDA Budget Account User')
				bardaBudgetAccountUserID = role[1];
			if (role[0] == 'BARDA Budget User')
				bardaBudgetUserID = role[1];
			if (role[0] == 'BARDA Budget OD Team')
				bardaBudgetODTeam = role[1];
		}
	}
		
	for (var i = 0; i < userRoles.length; i++) {
		if (userRoles[i].toUpperCase() == bardaBudgetAccountUserID.toUpperCase() || 
			userRoles[i].toUpperCase() == bardaBudgetUserID.toUpperCase() ||
			userRoles[i].toUpperCase() == bardaBudgetODTeam.toUpperCase()) {
			value = false;
			break;
		}
	}
	return value;
}

function getAccessForAllBudgetUsersExceptBardaBudget(executionContext) {
	debugger;
	var formContext = executionContext;
	var userSettings = Xrm.Utility.getGlobalContext().userSettings;
	var currentuserid = userSettings.userId;
	var userRoles = userSettings.securityRoles;	
	var value = true;
	var bardaBudgetAccountUserID = "";
	var bardaBudgetODTeam = "";
		
	var roles = getBARDABudgetRoles();
	var bardaBudgetAccountUserID = "";
	var bardaBudgetUserID = "";
	var bardaBudgetODTeam = "";
	
	if (roles != null){
		for(i = 0; i < roles.length; i++){
			var role = roles[i].split(';');
			if (role[0] == 'BARDA Budget Account User')
				bardaBudgetAccountUserID = role[1];
			if (role[0] == 'BARDA Budget OD Team')
				bardaBudgetODTeam = role[1];
		}
	}		
		
	for (var i = 0; i < userRoles.length; i++) {
		if (userRoles[i].toUpperCase() == bardaBudgetAccountUserID.toUpperCase() || 
			userRoles[i].toUpperCase() == bardaBudgetODTeam.toUpperCase()) {
			value = false;
			break;
		}
	}
	return value;
}


function getBARDABudgetRoles(){
	const roles = [];
	var req = new XMLHttpRequest();
	var globalContext = Xrm.Utility.getGlobalContext();
	req.open("GET", globalContext.getClientUrl() + "/api/data/v9.1/roles?$select=name,roleid&$filter=startswith(name,'BARDA%20Budget')", false);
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
					var name = results.value[i]["name"];
					var roleid = results.value[i]["roleid"];
					roles.push(name + ";" + roleid);
				}
			} else {
				Xrm.Utility.alertDialog(this.statusText);
			}
		}
	};
	req.send();
	return roles;
}