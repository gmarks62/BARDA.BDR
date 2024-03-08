var formContext;
var sysAdminRoleId = "8d5d6580-5e60-ea11-a977-001dd800ea72";
var powerUserRoleId = "f59dcff9-ca80-ea11-a811-001dd8018831";

function setFormReadOnly()
{
    var controls = formContext.getControl();
    for (var i in controls)
    {
        var control = controls[i];
        if (!control.getDisabled())
        {
            control.setDisabled(true);
        }
    }
}

function initGeoCode(executionContext){
	debugger;
	var formContext = executionContext.getFormContext();
	if (formContext.getAttribute('avtex_locationoverride') != null){
		var val = formContext.getAttribute('avtex_locationoverride').getValue();
		if (val != null){
			if (val === true){
				formContext.getControl('address1_latitude').setDisabled(false);
				formContext.getControl('address1_longitude').setDisabled(false);
				formContext.getAttribute('avtex_statusmsg').setValue('Geocoding overridden.');
			}else{
				formContext.getControl('address1_latitude').setDisabled(true);
				formContext.getControl('address1_longitude').setDisabled(true);				
			}
		}
	}
}

function formOnload(executionContext){
    formContext = executionContext.getFormContext(); 
    var awardeeOrg = formContext.getAttribute("avtex_awardeeorg");
    if (awardeeOrg != null){
        if (awardeeOrg.getValue() == 1){
            var isPowerUserAdmin = checkUserPowerRole();
            if (!isPowerUserAdmin) {
                setFormReadOnly();
            }
        }
    }
}

function checkUserPowerRole() {
    var globalContext = Xrm.Utility.getGlobalContext();
    var currentUserRoles = globalContext.getUserRoles();

    for (var i = 0; i < currentUserRoles.length; i++) {
        var userRoleId = currentUserRoles[i];

        if (userRoleId == sysAdminRoleId || userRoleId == powerUserRoleId) {
            return true;
        }
    }
    return false;
}

function validateDUNSCode(executionContext) {
   var formContext = typeof executionContext != 'undefined' ? executionContext.getFormContext() : Xrm.Page; // get formContext  
   //DUNS - 9 numeric characters
   var pattern = /^(?=.*[1-9].*)\d{9}$/;
   var fieldName = 'avtex_duns';
   var currentValue = formContext.getAttribute(fieldName).getValue();
   formContext.getControl(fieldName).clearNotification(); 
   if(currentValue){ //allow user to blank out the field
    if (pattern.test(currentValue)) {
        formContext.getControl(fieldName).clearNotification();
    } else {
        formContext.getControl(fieldName).setNotification('Invalid DUNS code. Only 9 digit number is allowed.');
    }
  }
}
function validateCAGECode(executionContext) {
    var formContext = typeof executionContext != 'undefined' ? executionContext.getFormContext() : Xrm.Page; // get formContext 
    //CAGE Code - 5 alpha numeric characters  
    var pattern = /^(?=.*[A-Za-z1-9].*)\w{5}$/;
    var fieldName = 'avtex_cage';
    var currentValue = formContext.getAttribute(fieldName).getValue();
    formContext.getControl(fieldName).clearNotification(); 
    if(currentValue){ //allow user to blank out the field
     if (pattern.test(currentValue)) {
         formContext.getControl(fieldName).clearNotification();
     } else {
         formContext.getControl(fieldName).setNotification('Invalid Cage code. Code must be 5 alpha-numeric characters.');
     }
   }
 }
 function validateSAMUEI(executionContext) {
    var formContext = typeof executionContext != 'undefined' ? executionContext.getFormContext() : Xrm.Page; // get formContext   
    //SAM UEI - 12 alpha numeric characters.
    var pattern = /^(?=.*[A-Za-z1-9].*)\w{12}$/;
    var fieldName = 'avtex_samueiuniqueentityidentifier';
    var currentValue = formContext.getAttribute(fieldName).getValue();
    formContext.getControl(fieldName).clearNotification(); 
    if(currentValue){ //allow user to blank out the field
     if (pattern.test(currentValue)) {
         formContext.getControl(fieldName).clearNotification();
     } else {
         formContext.getControl(fieldName).setNotification('Invalid SAM UEI. Identifier must be 12 alpha-numeric characters.');
     }
   }
 }