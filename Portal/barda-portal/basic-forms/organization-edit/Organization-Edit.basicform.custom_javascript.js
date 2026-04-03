
var idleTime = 0;
$(document).ready(function () {

      $("#avtex_organizationtypenote").parents('td').hide();
       $("#avtex_funderalfundingsubtypeid").parents('td').hide();
        $("#avtex_federalfundingotherdepartment").parents('td').hide();
         $("#avtex_federalfundingsubtypeother").parents('td').hide();
 $("#avtex_organizationtype").change(onOrganizationTypeChange);
$("#avtex_federalfundingtypeid").change(onFundingTypeChange);
 $("#avtex_funderalfundingsubtypeid").change(onFundingSubTypeChange);
addValidationDUNS();
$(':input').change(function(){
 if ($("#avtex_organizationstatus").val() == "7f1f2b4b-868c-e911-a97b-001dd800a749"){
    $("#avtex_organizationstatus_name").attr("value","Provisional");
$("#avtex_organizationstatus").attr("value","d17e3045-868c-e911-a97b-001dd800a749");
$("#avtex_organizationstatus_entityname").attr("value","avtex_reviewstatus");
} 
});

$("#avtex_federalfundingtypeid_name").parents('td').hide();
if ($("#address1_longitude").val() != "" && $("#address1_longitude").val() != "" ){
$("#avtex_geocode").parents('td').hide();
}
else {
 $("#avtex_geocode").parents('td').show();   
}
 $('table[data-name="hiddenSection"]').css("display","none");
$('#UpdateButton').after("&nbsp;&nbsp;<button class='disconnect-button btn-default btn' type='button'>Disconnect</button>");
$(".disconnect-button").on("click", function() {
    window.location.replace("https://"+window.location.hostname+"/disconnect-contact?ID="+$("#EntityFormControl_EntityFormView_EntityID").val());
});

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
    //$( "input[value='Save']").click();
    $("#UpdateButton").click()
    }
}

function alertTimeoutExist(){
		var dialogs = document.querySelectorAll('[role="dialog"]');
	var dialogExists = false;
	dialogs.forEach(function (el){
     if (el.className.indexOf("ui-dialog") > -1){
		 if (el.style.display != "none"){
			 dialogExists = true;
		 }
	 }
});
return dialogExists;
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
      if(value.match(numbers) && value.length == 9){
return true;
   }else{
       return false;
   }

    };
  
    Page_Validators.push(Requiredvalidator);
  }