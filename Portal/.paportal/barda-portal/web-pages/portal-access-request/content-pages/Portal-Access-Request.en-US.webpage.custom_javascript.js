$(document).ready(function () {
   addEmailValidation();

 });

 function addEmailValidation()
 {

      var fieldName = "av_reenteremailaddress";
        var Requiredvalidator = document.createElement("span");
    Requiredvalidator.style.display = "none";
    Requiredvalidator.id = "RequiredFieldValidator"+fieldName;// + "Validator";
    Requiredvalidator.controltovalidate = fieldName;
    Requiredvalidator.errormessage = "Email addresses do not match.";
    Requiredvalidator.initialvalue = "";
    Requiredvalidator.evaluationfunction = function () {
      if ($("#av_reenteremailaddress").val() != "" && $("#av_primaryemailaddress").val() != "" ){
  if ($("#av_primaryemailaddress").val() != $("#av_reenteremailaddress").val()){
        return false;
      } else {
        return true;
      }
        }
        return true;
    };
  
    Page_Validators.push(Requiredvalidator);
  }
 

 