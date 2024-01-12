var getUrlParameter = function getUrlParameter(sParam) {
    var sPageURL = window.location.search.substring(1),
        sURLVariables = sPageURL.split('&'),
        sParameterName,
        i;

    for (i = 0; i < sURLVariables.length; i++) {
        sParameterName = sURLVariables[i].split('=');

        if (sParameterName[0] === sParam) {
            return sParameterName[1] === undefined ? true : decodeURIComponent(sParameterName[1]);
        }
    }
};
var cage = getUrlParameter('cage');
var duns = getUrlParameter('duns');
$('#avtex_cage').val(cage);
$('#avtex_duns').val(duns);
$('#av_portalcreatedorg').val('1');
$('table[data-name="hiddenSection"]').css("display","none");
/*$('#av_portalcreatedorg').parents('td').hide();
$('#primarycontactid_name').parents('td').hide();*/

var idleTime = 0;
$(document).ready(function () {
      $("#avtex_organizationtypenote").parents('td').hide();
       $("#avtex_funderalfundingsubtypeid").parents('td').hide();
        $("#avtex_federalfundingotherdepartment").parents('td').hide();
         $("#avtex_federalfundingsubtypeother").parents('td').hide();
 $("#avtex_organizationtype").change(onOrganizationTypeChange);
$("#avtex_federalfundingtypeid").change(onFundingTypeChange);
 $("#avtex_funderalfundingsubtypeid").change(onFundingSubTypeChange);
//addValidationDUNS();
makeNotRequired("avtex_duns");
makeNotRequired("avtex_cage");
makeNotRequired("avtex_samueiuniqueentityidentifier");
    //Increment the idle time counter every minute.
    var idleInterval = setInterval(timerIncrement, 66000); // 1 minute
    //Zero the idle timer on mouse movement.
    $(this).mousemove(function (e) {
        idleTime = 0;
    });
    $(this).keypress(function (e) {
        idleTime = 0;
    });
});
function timerIncrement() {
    idleTime = idleTime + 1;
     var timeoutExist = alertTimeoutExist();
    if (idleTime == 15 && timeoutExist == false) { // 15 minutes
    idleTime = 0;
    $("#InsertButton").click();
    }
}

function onOrganizationTypeChange(){
  if ($("#avtex_organizationtype option:selected").text().toLowerCase().indexOf("other") > -1){
      $("#avtex_organizationtypenote").parents('td').show();
      makeRequired("avtex_organizationtypenote");
  }
  else {
       makeNotRequired("avtex_organizationtypenote");
       $("#avtex_organizationtypenote").val('');
    $("#avtex_organizationtypenote").parents('td').hide();
  }
}

function onFundingTypeChange(){
  if ($('#avtex_federalfundingtypeid').val() == "626a28bc-475a-e911-a971-001dd800d5b0"){ //other department, enter name
      $("#avtex_federalfundingotherdepartment").parents('td').show();
      makeRequired("avtex_federalfundingotherdepartment");
  }
  else {
      if ($('#avtex_federalfundingtypeid').val() == "4a6a28bc-475a-e911-a971-001dd800d5b0"){ //DoD, show sub-type
      $("#avtex_funderalfundingsubtypeid").parents('td').show();
      makeRequired("avtex_funderalfundingsubtypeid");
        }
    else {
      
      makeNotRequired("avtex_funderalfundingsubtypeid");
       $("#avtex_funderalfundingsubtypeid").val('');
         $("#avtex_funderalfundingsubtypeid").parents('td').hide();
    }
        makeNotRequired("avtex_federalfundingotherdepartment");
      $("#avtex_federalfundingotherdepartment").val('');
      $("#avtex_federalfundingotherdepartment").parents('td').hide();
  }
     
}

function onFundingSubTypeChange(){
 if ($('#avtex_funderalfundingsubtypeid').val() == "c20934f0-6195-ea11-a811-001dd801892c"){ //other DoD, enter name
 $("#avtex_federalfundingsubtypeother").parents('td').show();
      makeRequired("avtex_federalfundingsubtypeother");
 }
 else {
      makeNotRequired("avtex_federalfundingsubtypeother");
      $("#avtex_federalfundingsubtypeother").val('');
      $("#avtex_federalfundingsubtypeother").parents('td').hide();
      
 }
}

function makeNotRequired(fieldName) {
    try {
      if ($("#" + fieldName) != undefined) {
        $("#" + fieldName)
          .closest(".control")
          .prev()
          .removeClass("required");
        $("#" + fieldName).prop("required", false);
  
        for (i = 0; i < Page_Validators.length; i++) {
          if (Page_Validators[i].id == "RequiredFieldValidator"+fieldName) {
            Page_Validators.splice(i);
          }
        }
      }
    } catch (error) {
      errorHandler(error);
    }
  }

function makeRequired(fieldName) {
    try {
      if ($("#" + fieldName) != undefined) {
        $("#" + fieldName).prop("required", true);
        $("#" + fieldName)
          .closest(".control")
          .prev()
          .addClass("required");
  
        // Create new validator
        var Requiredvalidator = document.createElement("span");
        Requiredvalidator.style.display = "none";
        Requiredvalidator.id = "RequiredFieldValidator"+fieldName;// + "Validator";
        Requiredvalidator.controltovalidate = fieldName;
        Requiredvalidator.errormessage =
          "&lt;a href='#" +
          fieldName +
          "_label'&gt;" +
          $("#" + fieldName + "_label").html() +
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

 function addValidationDUNS() {
    var fieldName = "avtex_duns";
    var Requiredvalidator = document.createElement("span");
    Requiredvalidator.style.display = "none";
    Requiredvalidator.id = "RequiredFieldValidator"+fieldName;// + "Validator";
    Requiredvalidator.controltovalidate = fieldName;
     Requiredvalidator.errormessage =
          "&lt;a href='#" +
          fieldName +
          "_label'&gt;" +
          "Invalid DUNS code. Only 9 digit numerical number is allowed.&lt;/a&gt;";
    Requiredvalidator.initialvalue = "";
    Requiredvalidator.evaluationfunction = function () {
      var numbers = /^[0-9]+$/;
        var value = $("#" + fieldName).val();
      if(value == "" || (value.match(numbers) && value.length == 9)){
return true;
   }else{
       return false;
   }

    };
  
    Page_Validators.push(Requiredvalidator);
  }
/*

$("#avtex_duns").keypress(function(){
 if((event.which != 8 && isNaN(String.fromCharCode(event.which))) ||$("#avtex_duns").val().length >= 9){
           event.preventDefault(); //stop character from entering input
       }
});*/