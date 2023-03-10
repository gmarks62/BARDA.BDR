function removeValidator(fieldName) {
    try {
        if ($("#" + fieldName) != undefined) {
            $("#" + fieldName).closest(".control").prev().removeClass("required"); 
            $("#" + fieldName).prop("required", false);

            for (i = 0; i < Page_Validators.length; i++) {
                if (Page_Validators[i].id == "RequiredFieldValidator" + fieldName) {
                    Page_Validators.splice(i,1);
                }
            }
        }
    } catch (error) {
        errorHandler(error);
    }
}

function addValidator(fieldName) {
    try {
        if ($("#" + fieldName) != undefined) {
            $("#" + fieldName).prop("required", true);
            $("#" + fieldName).closest(".control").prev().addClass("required"); // adds the '*'           
            var label = $("#" + fieldName + "_label").html();
            label = label.replace("*", "");
            // Create new validator
            var Requiredvalidator = document.createElement("span");
            Requiredvalidator.style.display = "none";
            Requiredvalidator.id = "RequiredFieldValidator" + fieldName;
            Requiredvalidator.controltovalidate = fieldName;
            Requiredvalidator.errormessage =
              "&lt;a href='#" +
              fieldName +
              "_label'&gt;" + label +
              " is a required field.&lt;/a&gt;";
            Requiredvalidator.initialvalue = "";
            Requiredvalidator.evaluationfunction = function () {
              var value = $("#" + fieldName).val();
                if (value == null || value == "") {
                    return false;
                } else {
                    return true;
                }
            };
            // Add the new validator to the page validators array:
            Page_Validators.push(Requiredvalidator);
        }
    } catch (error) {
        errorHandler(error);
    }
}