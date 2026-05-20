/***************************************
 * GLOBALS / CONSTANTS
 ***************************************/
var userid = userIdVar;

// Conditional Required Fields
var onBehalfOfRequiredFields = [
  "avtex_onbehalfoforganization",
  "avtex_onbehalfof_firstname",
  "avtex_onbehalfof_lastname",
  "avtex_onbehalfof_email",
  "avtex_onbehalfof_is_uscitizen"
];

var indicationRequiredFields = [
  //"avtex_indication_discussnewindication",
  "avtex_iuetitle",
  "avtex_iuetypeid",
  "avtex_iuedescription"
];

// Conditional Required Fields
var onUSGFundingRequiredFields = [
  "avtex_ifyescontractorgrantname",
  "avtex_federalfundingtype"
];
var onPendingProposalRequiredFields = [
  "avtex_ifyespendingproposalsgrantscontracts"
];


/***************************************
 * DOCUMENT READY / INITIALIZATION
 ***************************************/

$(document).ready(function () {
    window.scrollTo(0, 0);

    if ($("#avtex_externalstatus").val() != "1") {
            //var query = '?id=' + btoa(ids) + "&amp;rec=" + recParamVar;
            window.location.replace("https://" + window.location.hostname + "/techwatch");//rec="+'{{request.params.rec}}');
        }

    var saveClose = localStorage.getItem('savecloseTW');
    if (saveClose == "1") {
        localStorage.removeItem('savecloseTW');
        //window.location.replace("https://" + window.location.hostname + "/ez-baa/");
        window.location.replace("/techwatch/");
    }

    //For any SharePoint Subgrid, remove "New Folder" functionality
    $(".sharepoint-grid").find(".add-folder").hide();

    var actions = $(".entity-action-button").closest(".actions").clone();
    $(".tab.clearfix").prepend(actions);

    if(!$("#NextButton").prop('disabled') && $("#NextButton").val() != "Submit")
    {
        $("div.actions").each(function(){
            $(this).find(".btn-group:first").before("<div role='group' class='btn-group entity-action-button'><input type='button' name='btnSaveAndClose' value='Save and Close' class='btnSaveAndClose submit-btn btn btn-primary form-action-container-left' /></div>")
            //if($(this).find(".btn-group").length > 1)
            //{
            //    $(this).find(".btn-group:first").after("<div role='group' class='btn-group entity-action-button'><input type='button' name='btnSaveAndClose' value='Save and Close' class='btnSaveAndClose submit-btn btn btn-primary form-action-container-left' /></div>")
            //}  
            //else{
            //    $(this).find(".btn-group:first").before("<div role='group' class='btn-group entity-action-button'><input type='button' name='btnSaveAndClose' value='Save and Close' class='btnSaveAndClose submit-btn btn btn-primary form-action-container-left' /></div>")
            //}
        })
    }
    
   

    loading();

    $('#UpdateButton').before("<button class='save-button btn-default btn' type='button'>Save & Close</button>");
    $('#UpdateButton').before("<button class='submit-button btn-default btn' type='button'>Submit</button>");
    $(".submit-button").hide();
    $(".submit-button").on("click", function () {
        validateSubmission();
        saveForm(true);
    });
    $(".save-button").on("click", function () {
        localStorage.setItem('savecloseTW', '1');
        saveForm(false);
    });

    $("#bdr_areasofinterestgrid").hide();
    $("#bdr_productsubtypesgrid").hide();
    $("#bdr_threatareasgrid").hide();
    $("#avtex_submittedbyid").hide();

    $("#bdr_submitforreview").attr("checked", false);
    
      

});  


/***************************************
 * VALIDATION HELPERS (REQUIRED FIELDS)
 ***************************************/
function addRequiredValidator(fieldName) {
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
              "<a href='#" +
              fieldName +
              "_label'>" + label +
              " is a required field.</a>";
            


            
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
        console.error("Error with add validator for - " + fieldName);
    }
}

function removeRequiredValidator(fieldName) {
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
        console.error("Error with remove validator for - " + fieldName);
    }
}

function makeNotRequired(fieldName) {
    try {
        if ($("#" + fieldName) != undefined && $("#" + fieldName).length > 0) {
            /* $("#" + fieldName)
               .closest(".control")
               .prev()
               .removeClass("required");*/
            $("#" + fieldName + "_label").removeClass("required-error");
            $("#" + fieldName).prop("required", false);

            for (i = 0; i < Page_Validators.length; i++) {
                if (Page_Validators[i].id == "RequiredFieldValidator" + fieldName) {
                    Page_Validators.splice(i, 1);
                }
            }
        }
    } catch (error) {
        console.error("Error with make not required - " + fieldName);
    }
}

function makeRequired(fieldName) {
    try {
        if ($("#" + fieldName) != undefined && $("#" + fieldName).length > 0) {
            $("#" + fieldName).prop("required", true);
            /*  $("#" + fieldName)
                .closest(".control")
                .prev()
                .addClass("required");*/
            if($("#" + fieldName + "_label").length > 0)
            {
                var label = $("#" + fieldName + "_label").html();
                label = label.replace("*", "");
            }
            
            // Create new validator
            var Requiredvalidator = document.createElement("span");
            Requiredvalidator.style.display = "none";
            Requiredvalidator.id = "RequiredFieldValidator" + fieldName;// + "Validator";
            Requiredvalidator.controltovalidate = fieldName;

            if (fieldName == "avtex_technicalproposalhasfile") {
                Requiredvalidator.errormessage =
                    "<a href='#SPDocuments'>" +
                    " At least one document must be added within the technical proposal folder under the document upload section.</a>";
            }
            else if (fieldName == "avtex_pendingthisproduct_choice") {
                Requiredvalidator.errormessage =
                    "<a href='#avtex_pendingthisproduct_choice'>" +
                    " Do you have any pending submissions for grants or contracts with BARDA that pertain to this product? is required.</a>";
            }
            else if(fieldName == "avtex_currentthisproduct_choice") {
                Requiredvalidator.errormessage =
                    "<a href='#avtex_currentthisproduct_choice'>" +
                    " Do you have current USG funding for this product? is required</a>";
            }
            else if(fieldName == "avtex_pendinganyproduct_choice") {
                Requiredvalidator.errormessage =
                    "<a href='#avtex_pendinganyproduct_choice'>" +
                    " Do you have any pending submissions for grants or contracts with BARDA that pertain to any product? is required</a>";
            }
            else {
                Requiredvalidator.errormessage =

                    "<a href='#" +
                    fieldName +
                    "_label'>" + label +
                    " is a required field.</a>";
            }


            Requiredvalidator.initialvalue = "";
            Requiredvalidator.evaluationfunction = function () {
                var value = $("#" + fieldName).val();
                if (fieldName == "avtex_registeredsam" || fieldName == "avtex_technicalproposalhasfile") {
                    if ($("#" + fieldName + " input[type='radio']:checked").val() == "1") {
                        $("#" + fieldName + "_label").removeClass("required-error");
                        return true;
                    }
                    else {
                        $("#" + fieldName + "_label").addClass("required-error");
                        return false;
                    }
                }
                //validation for radio buttons
                else if ($("input[id^='" + fieldName + "']").attr("type") == "radio") {
                    if ($("input[id^='" + fieldName + "']:checked").length == 0) {
                        $("#" + fieldName + "_label").addClass("required-error");
                        return false;
                    } else {
                        $("#" + fieldName + "_label").removeClass("required-error");
                        return true;
                    }
                }
                else {
                    if (value == null || value == "") {
                        $("#" + fieldName + "_label").addClass("required-error");
                        return false;
                    } else {
                        $("#" + fieldName + "_label").removeClass("required-error");
                        return true;
                    }
                }
            };

            //Add the new validator to the page validators array:
            Page_Validators.push(Requiredvalidator);
        }
    } catch (error) {
        console.error("Error in make required - " + fieldName);
    }
}

function makeRequiredSubgrid(subgrid, fieldName, labelDesc) {
    try {
        if ($("#" + fieldName) != undefined && $("#" + fieldName).length > 0) {
            $("#" + fieldName).prop("required", true);

            if($("#" + fieldName + "_label").length > 0)
            {
                var label = $("#" + fieldName + "_label").html();
                label = label.replace("*", "");
            }
            
            // Create new validator
            var Requiredvalidator = document.createElement("span");
            Requiredvalidator.style.display = "none";
            Requiredvalidator.id = "RequiredFieldValidator" + fieldName;// + "Validator";
            Requiredvalidator.controltovalidate = fieldName;
            Requiredvalidator.errormessage =
                "<a href='#" +
                fieldName +
                "_label'>" + labelDesc +
                " is a required field.</a>";
            Requiredvalidator.initialvalue = "";
            Requiredvalidator.evaluationfunction = function () {

                if ($("#" + subgrid).find('div.entity-grid.subgrid').find('div.view-empty.message').css("display") == "none") {
                    $("#" + fieldName + "_label").removeClass("required-error");
                    return true;
                }
                else {
                    $("#" + fieldName + "_label").addClass("required-error");
                    return false;
                }


            };

            // Add the new validator to the page validators array:
            Page_Validators.push(Requiredvalidator);
        }
    } catch (error) {
        console.error("Error requiring subgrid - " + subgrid);
    }
}

function makeNotRequiredSubgrid(subgrid, fieldName) {
    try {
        if ($("#" + fieldName) != undefined && $("#" + fieldName).length > 0) {

            // Remove required attribute
            $("#" + fieldName).prop("required", false);

            // Remove required-error class from label
            $("#" + fieldName + "_label").removeClass("required-error");

            // Remove validator from Page_Validators
            if (typeof (Page_Validators) != "undefined") {

                for (var i = Page_Validators.length - 1; i >= 0; i--) {

                    if (Page_Validators[i].id == "RequiredFieldValidator" + fieldName) {

                        Page_Validators.splice(i, 1);
                    }
                }
            }

            // Remove validator span from DOM if it exists
            $("#RequiredFieldValidator" + fieldName).remove();
        }

    } catch (error) {
        errorHandler(error);
    }
}


/***************************************
 * ABOUT
 ***************************************/
function setOrganization(id, name) {
    if (name != null){
        $("#avtex_organization_name").attr("value", name);
    }
    if (id != null){
        $('#avtex_organization_select').append($('<option>', {
                value: id,
                text: name
            }));
        $("#avtex_organization_select").val(id);
        $("#avtex_organization").val(id);
       
    }
    $("#avtex_organization_entityname").attr("value", "account");
    setCookie('tw_organization_id', id, 10);
}

function setBehalfOfOrganization(id, name){
    if (name != null){
        $("#avtex_onbehalfoforganization_name").attr("value", name);
    }
    if (id != null){
        $('#avtex_onbehalfoforganization_select').append($('<option>', {
                value: id,
                text: name
            }));
        $("#avtex_onbehalfoforganization").val(id);
        $("#avtex_onbehalfoforganization_select").val(id);
        
    }
    $("#avtex_onbehalfoforganization_entityname").attr("value", "account");
}

function contact_SetFieldsOnChange(){ 
 $("#avtex_submittingonbehalfofanothercompany").change(onBehalfOfChange);
 onBehalfOfChange();
}

function onBehalfOfChange(){
  $('[data-name="tab_Step1_section_OnBehalfOfContact"]').parent().hide();
  var isYesChecked = $("#avtex_submittingonbehalfofanothercompany_1").is(":checked");
  if (isYesChecked == true){
    onBehalfOfRequiredFields.map(addRequiredValidator);
    $('[data-name="tab_Step1_section_OnBehalfOfContact"]').parent().show();    
  }
  else {
    onBehalfOfRequiredFields.map(removeRequiredValidator);
    $('[data-name="tab_Step1_section_OnBehalfOfContact"]').parent().hide();
  }
}


/***************************************
 * FUNDING
 ***************************************/
function funding_SetFieldsOnChange() {
    //Disclaimer
    $('[data-name="tab_Step4_section_DISCLAIMER"]').parent().hide();
    $('[data-name="tab_Step4_section_DISCLAIMER"]').parent().find("legend").css({"fontWeight": "bold", "backgroundColor": "#f8d7da", "color": "#721c24"})
    $('[data-name="tab_Step4_section_DISCLAIMER"]').parent().find("legend").css("border", "3px solid #f5c6cb")

    $("#avtex_pendingthisproduct_choice").change(onPendingFundingThisProductChange);
    onPendingFundingThisProductChange();
    //Current USG Funding of this product : avtex_currentusgfundingofthisproduct
    $("#avtex_ifyescontractorgrantname").parents('td').hide();
    $("#avtex_federalfundingtype_entityname").parents('td').hide();
    $("#avtex_currentthisproduct_choice").change(onUSGFundingChange);
    onUSGFundingChange();
    //Pending Proposals Grants and Contracts with BARDA : avtex_pendinggrantscontractsanyproduct
    $("#avtex_ifyespendingproposalsgrantscontracts").parents('td').hide();
    $("#avtex_pendinganyproduct_choice").change(onPendingProposalChange);
    onPendingProposalChange();
}

function onUSGFundingChange(){
var isYesChecked = $("#avtex_currentthisproduct_choice option:selected").val();
  if (isYesChecked == "1"){ 
    onUSGFundingRequiredFields.map(addRequiredValidator);
    $("#avtex_ifyescontractorgrantname").parents('td').show();
    $("#avtex_federalfundingtype_entityname").parents('td').show(); 
  }
  else { 
    onUSGFundingRequiredFields.map(removeRequiredValidator);
   $("#avtex_ifyescontractorgrantname").parents('td').hide();
   $("#avtex_federalfundingtype_entityname").parents('td').hide(); 
  }
}

function onPendingProposalChange(){
var isYesChecked = $("#avtex_pendinganyproduct_choice option:selected").val();
  if (isYesChecked == "1"){ 
    onPendingProposalRequiredFields.map(addRequiredValidator);
    $("#avtex_ifyespendingproposalsgrantscontracts").parents('td').show();   
  }
  else { 
    onPendingProposalRequiredFields.map(removeRequiredValidator);
   $("#avtex_ifyespendingproposalsgrantscontracts").parents('td').hide();   
  }
}

function onPendingFundingThisProductChange() {
    var isYesChecked = $("#avtex_pendingthisproduct_choice option:selected").val();
    if (isYesChecked == "1") {
        //$("#NextButton").prop("disabled", true);    
        $('[data-name="tab_Step4_section_DISCLAIMER"]').parent().show();
        $("input[value='Next']").attr("disabled", "disabled")
        $(".step-four").addClass("disabled")
        $(".step-five").addClass("disabled")
        $(".step-six").addClass("disabled")
        $(".step-seven").addClass("disabled")
    }
    else {
        //$("#NextButton").prop("disabled", false);   
        $('[data-name="tab_Step4_section_DISCLAIMER"]').parent().hide();
        $("input[value='Next']").removeAttr("disabled")
        $(".step-four").removeClass("disabled")
        $(".step-five").removeClass("disabled")
        $(".step-six").removeClass("disabled")
        $(".step-seven").removeClass("disabled")

    }
}


/***************************************
 * TECHWATCH
 ***************************************/
function techwatch_setFieldsOnChange() {
   
    //$("#avtex_doesrelatetoactivecampaign").change(() => handleFieldChange("avtex_doesrelatetoactivecampaign", "avtex_campaign", false, null));
    //handleFieldChange("avtex_doesrelatetoactivecampaign", "avtex_campaign", false, null); 

    $("#bdr_isareaofinterestnotapplicable").change(() => handleFieldChange("bdr_isareaofinterestnotapplicable", "bdr_areasofinterestgrid", false, ["TechWatch_AreasOfInterest"]));
    handleFieldChange("bdr_isareaofinterestnotapplicable", "bdr_areasofinterestgrid", false, ["TechWatch_AreasOfInterest"]); 
  }
   
  function handleFieldChange(checkboxId, fieldId, setRequired, addlFieldsToShowHide) {
    var isChecked = $(`#${checkboxId}`).is(":checked");
    if (!isChecked) {
      if(setRequired)
      {
          addRequiredValidator(fieldId);
      }
      $(`#${fieldId}_label`).parents('td').show();
      if(addlFieldsToShowHide != null)
        {
            addlFieldsToShowHide.forEach(function(field) {
              $(`#${field}`).parents('td').show();
            });
        }

    } else {
        if(setRequired)
        {
            removeRequiredValidator(fieldId);
        }
      
      $(`#${fieldId}`).val("");
      $(`#${fieldId}_label`).parents('td').hide();
        if(addlFieldsToShowHide != null)
        {
            addlFieldsToShowHide.forEach(function(field) {
              $(`#${field}`).parents('td').hide();
            });
        }
    }
  }

function techwatch_SetProprietaryOnChange() {
$("#avtex_isproprietaryorconfidental").change(onProprietaryChanged);
 onProprietaryChanged();
}
function onProprietaryChanged(){
  var isYesChecked = $("#avtex_isproprietaryorconfidental_1").is(":checked");
  if(isYesChecked == true){
    $('[data-name="summary_Step6_section_Proprietary"]').parent().show();
  }
  else{
    $('[data-name="summary_Step6_section_Proprietary"]').parent().hide();
  }
}


/***************************************
 * PRODUCT
 ***************************************/
function product_addSubGridValidation(gridProductSubType, gridThreatArea) {   
   if (typeof (webFormClientValidate) != 'undefined') {
       var originalValidationFunction = webFormClientValidate;
       if (originalValidationFunction && typeof (originalValidationFunction) == "function") {
          webFormClientValidate = function() {
             originalValidationFunction.apply(this, arguments);
             //debugger;               
              if ($(gridProductSubType).find('div.entity-grid.subgrid').find('div.view-empty.message').css("display") == "none" 
                    && $(gridThreatArea).find('div.entity-grid.subgrid').find('div.view-empty.message').css("display") == "none")
              {
               $("#CustomValidationSummary").hide();
                return true;
              }
             else {
              //show error message
               $("#CustomValidationSummary").show();
               window.scrollTo(0, 0);
               return false;
             }
          };
       }
    }
}

function product_setOtherCheckboxOnChange() {
    //$avtex_sourcesample_otherspecify
  $("#avtex_sourcesample_other").change(onOtherSourceSampleChange);
  onOtherSourceSampleChange();

    //$avtex_productcategory_otherspecify
  $("#avtex_productcategory_other").change(onOtherProductCategoryChange);
  onOtherProductCategoryChange();

    //$avtex_indication_otherspecify
  $("#avtex_indication_other").change(onOtherIndicationChange);
  onOtherIndicationChange();

    //$avtex_route_otherspecify
  $("#avtex_route_other").change(onOtherRouteChange);
  onOtherRouteChange();

}

function onOtherProductCategoryChange() {
  var isYesChecked = $("#avtex_productcategory_other").is(":checked");
  if (isYesChecked == true){
    addRequiredValidator("avtex_productcategory_otherspecify");
     $("#avtex_productcategory_otherspecify_label").parents('td').show();    
  }
  else {
     removeRequiredValidator("avtex_productcategory_otherspecify");
     $("#avtex_productcategory_otherspecify_label").parents('td').hide();
  }
}
function onOtherSourceSampleChange() {
  var isYesChecked = $("#avtex_sourcesample_other").is(":checked");
  if (isYesChecked == true){
    addRequiredValidator("avtex_sourcesample_otherspecify");
     $("#avtex_sourcesample_otherspecify_label").parents('td').show();    
  }
  else {
     removeRequiredValidator("avtex_sourcesample_otherspecify");
     $("#avtex_sourcesample_otherspecify_label").parents('td').hide();
  }
}
function onOtherRouteChange() {
  var isYesChecked = $("#avtex_route_other").is(":checked");
  if (isYesChecked == true){
    addRequiredValidator("avtex_route_otherspecify");
     $("#avtex_route_otherspecify_label").parents('td').show();    
  }
  else {
     removeRequiredValidator("avtex_route_otherspecify");
     $("#avtex_route_otherspecify_label").parents('td').hide();
  }
}
function onOtherIndicationChange() {
  var isYesChecked = $("#avtex_indication_other").is(":checked");
  if (isYesChecked == true){
    addRequiredValidator("avtex_indication_otherspecify");
     $("#avtex_indication_otherspecify_label").parents('td').show();    
  }
  else {
     removeRequiredValidator("avtex_indication_otherspecify");
     $("#avtex_indication_otherspecify_label").parents('td').hide();
  }
}

function product_setProductTypeOnChange() {
    $("#avtex_mainproducttypeid").change(onProductTypeChange);
    onProductTypeChange();   
}

function onProductTypeChange() {
    //hide Indication
    $('[data-name="tab_Step5_section_Indication"]').parent().hide();
    removeRequiredValidator("avtex_indication_otherspecify");

    //hide Route
    $('[data-name="tab_Step5_section_Route"]').parent().hide();
    removeRequiredValidator("avtex_route_otherspecify");

    //hide Product Category 
    $('[data-name="tab_Step5_section_ProductCategory"]').parent().hide();
    removeRequiredValidator("avtex_productcategory_otherspecify");

    //hide Source Sample
    $('[data-name="tab_Step5_section_SourceSample"]').parent().hide();
    removeRequiredValidator("avtex_sourcesample_otherspecify");

    //hide Temperature
    $('[data-name="tab_Step5_section_Temperature"]').parent().hide();
    //hide Stability
    $('[data-name="tab_Step5_section_Stability"]').parent().hide();
    //hide Efficacy
    $('[data-name="tab_Step5_section_Efficacy"]').parent().hide();
    //debugger;
    var sel = document.getElementById("avtex_mainproducttypeid");
    //<option value="857220003">Other</option>
    switch (sel.options[sel.selectedIndex].value) {
        case "20c0b69f-7874-ec11-8f8e-001dd801e3d4": //<option value="20c0b69f-7874-ec11-8f8e-001dd801e3d4">Vaccine</option>
            //show Proposed Indication for Use
            $('[data-name="tab_Step5_section_Indication"]').parent().show();
            //show Route of Administration
            $('[data-name="tab_Step5_section_Route"]').parent().show();
            //show Efficacy
            $('[data-name="tab_Step5_section_Efficacy"]').parent().show();
            //show Product Stability
            $('[data-name="tab_Step5_section_Stability"]').parent().show();
            //show Temperature
            $('[data-name="tab_Step5_section_Temperature"]').parent().show();
            break;
        case "b2a0a699-7874-ec11-8f8e-001dd801e3d4": //<option value="b2a0a699-7874-ec11-8f8e-001dd801e3d4">Device</option>
            //show Source Sample
            $('[data-name="tab_Step5_section_SourceSample"]').parent().show();
            break;
        case "c1a0a699-7874-ec11-8f8e-001dd801e3d4": //<option value="c1a0a699-7874-ec11-8f8e-001dd801e3d4">Therapeutic</option>
            //show Proposed Indication for Use
            $('[data-name="tab_Step5_section_Indication"]').parent().show();
            //show Route of Administration
            $('[data-name="tab_Step5_section_Route"]').parent().show();
            //show Efficacy
            $('[data-name="tab_Step5_section_Efficacy"]').parent().show();
            //show Product Stability
            $('[data-name="tab_Step5_section_Stability"]').parent().show();
            //show Temperature
            $('[data-name="tab_Step5_section_Temperature"]').parent().show();
            break;
        case "32c0b69f-7874-ec11-8f8e-001dd801e3d4": //<option value="32c0b69f-7874-ec11-8f8e-001dd801e3d4">Other</option>
            $('[data-name="tab_Step5_section_ProductCategory"]').parent().show();
            break;
    }
}

function product_setExistingIndicationOnChange() {
$("#avtex_indication_doesproducthaveexisting").change(product_onExistingIndicationChanged);
 product_onExistingIndicationChanged();
}

function product_onExistingIndicationChanged() {
var isYesChecked = $("#avtex_indication_doesproducthaveexisting_1").is(":checked");
  if(isYesChecked == true){
    $("#avtex_indication_discussnewindication").parents('td').show();
    indicationRequiredFields.map(addRequiredValidator);
    indicationRequiredFields.map(showField);
  }
  else{
    $("#avtex_indication_discussnewindication").parents('td').hide();
    indicationRequiredFields.map(removeRequiredValidator);
    indicationRequiredFields.map(hideField);
  }
}

function showField(fieldName) {
  $("#" + fieldName).parents('td').show();
} 
function hideField(fieldName) {
  $("#" + fieldName).parents('td').hide();
}


/***************************************
 * UI HELPERS / FIELD MARKING
 ***************************************/
function markRequiredField(fieldName) {
    $("#" + fieldName)
        .closest(".control")
        .prevAll(".info")
        .addClass("required");
}

function markNotRequiredField(fieldName) {
    $("#" + fieldName)
        .closest(".control")
        .prevAll("info")
        .removeClass("required");
}


/***************************************
 * COOKIES (Internal.js fallback)
 ***************************************/
function setCookie(name, value, days) {
    var expires = "";
    if (days) {
        var date = new Date();
        date.setTime(date.getTime() + (days * 24 * 60 * 60 * 1000));
        expires = "; expires=" + date.toUTCString();
    }
    document.cookie = name + "=" + (value || "") + expires + "; path=/";
}

function getCookie(name) {
    var nameEQ = name + "=";
    var ca = document.cookie.split(';');
    for (var i = 0; i < ca.length; i++) {
        var c = ca[i];
        while (c.charAt(0) == ' ') c = c.substring(1, c.length);
        if (c.indexOf(nameEQ) == 0) return c.substring(nameEQ.length, c.length);
    }
    return null;
}

function eraseCookie(name) { 
    setCookie(name, '', -1);
}


/***************************************
 * CHARACTER COUNT
 ***************************************/
function countCharacterDescriptionFields() {
    $('#avtex_iuedescription').before("<span id='word_count_iuedescription' class='badge alert-success'>0</span> characters</p>");

    var text = $('#avtex_iuedescription').val();
    var nbrChar = text.length;
    setCharacterCount('span#word_count_iuedescription', nbrChar, 100);

    $('#avtex_iuedescription').keyup(function () {
        var text = $(this).val();
        setCharacterCount('span#word_count_iuedescription', text.length, 100);
    });
}

function setCharacterCount(id, nbrChar, limit) {
    $(id).html(nbrChar);
    if (nbrChar > limit) {
        $(id).attr('class', 'badge alert-danger');
    }
    else {
        $(id).attr('class', 'badge alert-success');
    }
}


/***************************************
 * STEP LOADING / NAVIGATION
 ***************************************/
function step1Load() {
    $('#bdr_currentstep').val('1');
    saveForm(false);
}

function step2Load() {
    $('#bdr_currentstep').val('2');
    saveForm(false);
}

function step3Load() {
    $('#bdr_currentstep').val('3');
    saveForm(false);
}

function step4Load() {
    $('#bdr_currentstep').val('4');
    saveForm(false);
}

function step5Load() {
    $('#bdr_currentstep').val('5');
    saveForm(false);
}

function step6Load() {
    $('#bdr_currentstep').val('6');
    saveForm(false);
}

function step7Load() {
    $('#bdr_currentstep').val('7');
    saveForm(false);
}

function step8Load() {
    $('#bdr_currentstep').val('8');
    saveForm(false);
}

function step9Load() {
    $('#bdr_currentstep').val('9');
    saveForm(false);
}


/***************************************
 * CORE PAGE FLOW / LOADING
 ***************************************/
function loading() {
    // Control of all chevrons
    $("div[data-name='Step1']").hide();
    $("div[data-name='Step2']").hide();
    $("div[data-name='Step3']").hide();
    $("div[data-name='Step4']").hide();
    $("div[data-name='Step5']").hide();
    $("div[data-name='Step6']").hide();
    $("div[data-name='Step7']").hide();
    $("div[data-name='Step8']").hide();
    $("div[data-name='Step9']").hide();


    var currentStage = $('#bdr_currentstep option:selected').val();
    var currentStageInt = parseInt(currentStage);


    //Show and hide as needed
    var array = ["zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten"]

    var summaryTabIndex = 7;
    

    if (currentStage != null && currentStage != "") {
        for (i = 1; i <= summaryTabIndex; i++) {
            if (currentStageInt == i) {
                $("div[data-name='Step" + i + "']").show();
                $('.step-' + array[i] + '').addClass('current');
            }
            else {
                $("div[data-name='Step" + i + "']").hide();
                $('.step-' + array[i] + '').removeClass('current');
            }

            if (currentStageInt == summaryTabIndex) {
                $("div[data-name='Step" + i + "']").show();
            }
        }

        $("#UpdateButton").on("mouseover", function () {
            //Hack when removing the contact form, need to do this until updates are made for abstract as well!
            $('#bdr_currentstep').val(currentStageInt + 1);
        });

    }



    if (currentStage == "1" || currentStage == summaryTabIndex) {
 
        contact_SetFieldsOnChange();

        //Add Organization Link
        $('#avtex_organization').parents('.control').after("<a href='#' id='new_org_link' target='popup' onclick=\"window.open('../../new-org?type=about&stype=TechWatch&rtype=Submitter','popup','width=1600,height=1480'); return false;\">Add Organization</a>");
        $('#avtex_onbehalfoforganization').parents('.control').after("<a href='#' id='new_org_link2' target='popup' onclick=\"window.open('../../new-org?type=behalfof&stype=TechWatch&rtype=Technical PoC','popup','width=1600,height=1480'); return false;\">Add Organization</a>");
            
        if($("#avtex_organization").val() != '')
        {
                setCookie('tw_organization_id', $("#avtex_organization").val(), 10);
        }

        $("#avtex_organization").change(
            function(){ 
            setCookie('tw_organization_id', $(this).val(), 10);
            }
        )

        $("input#avtex_phone").removeAttr('placeholder');
        $("input#avtex_onbehalfof_phone").removeAttr('placeholder');
        $("#avtex_addtodriveeventslist").parent(".control").hide();
    }

    if (currentStage == "2" || currentStage == summaryTabIndex) {

        //  setCurrencyField("avtex_hascurrentbardacontracttotalvalue");
        // addMaskNumber('avtex_hascurrentbardacontracttotalvalue');
        setRequiredFieldsTab2();

        //Handle multi-select focus issue
        waitForElementById("avtex_consortiumtype_ledit")
            .then(() => {
                window.scrollTo({ top: 0 });
            })
    }


    if (currentStage == "3" || currentStage == summaryTabIndex) {

        funding_SetFieldsOnChange();
        setRequiredFieldsTab3();

    }

    if (currentStage == "4" || currentStage == summaryTabIndex) {

        product_setProductTypeOnChange();
        product_setOtherCheckboxOnChange();
        product_setExistingIndicationOnChange();
        
        product_addSubGridValidation("#TechWatch_ProductSubTypes","#TechWatch_Product_ThreatAreas");
        
        addFilters("avtex_mainproducttypeid", "TechWatch_ProductSubTypes", "avtex_producttypeid");
        addFilters("avtex_threatareagroupid", "TechWatch_Product_ThreatAreas", "avtex_threatareagroupid");

        setRequiredFieldsTab4();
    }

    if (currentStage == "5" || currentStage == summaryTabIndex) 
    {
        techwatch_setFieldsOnChange();
        techwatch_SetProprietaryOnChange();
        setRequiredFieldsTab5();

        $("#avtex_isrrpvorbiomap_label").html(`Does your meeting request relate to an <a target="_blank" style="text-decoration:underline" href="https://www.rrpv.org/">RRPV</a> or <a target="_blank" style="text-decoration:underline" href="https://www.biomap-consortium.org/">BioMaP Consortium</a> RPP?`);
        $("#avtex_isrrpvorbiomap_ledit").attr("placeholder", "Select");

        //Remove unneeded columns for Area of Interest

        const interval = setInterval(function () {
            const field = document.querySelector("#TechWatch_AreasOfInterest");
            if (field) {
                clearInterval(interval);
                $("#TechWatch_AreasOfInterest").find(".modal-body").find("table").find("th:last").remove();
                $("#TechWatch_AreasOfInterest").find("table").not(".modal-body table").find("th:nth-last-child(2)").remove();

                WildcardSearch.Init("#TechWatch_AreasOfInterest")


            }
        }, 200);

        //Handle multi-select focus issue
        waitForElementById("avtex_isrrpvorbiomap_ledit")
            .then(() => {
                window.scrollTo({ top: 0 });
            })

        
    }

    if (currentStage == "6" || currentStage == summaryTabIndex) {


    }


    if (currentStage == summaryTabIndex) {
        $("#avtex_submittedbyid").empty();
        $("#avtex_submittedbyid").append($('<option></option>').attr('value', '').text(''));
        $("#avtex_submittedbyid").append($('<option></option>').attr('value', userid).text(userFullNameVar));
        $("#bdr_submitforreview").change(validateSubmission);
        $('#UpdateButton').hide();

        $("table[data-name='tab_Step1_section_6']").closest(".tab-column").before("<div>" + `<b>**This is a meeting request, not a submission for funding.**</b>​<br />All TechWatch Meeting Request submissions to the BDR Stakeholder Portal are voluntary and for information only; however, submission of complete information will facilitate the review and routing of your request. The information that you have submitted will be kept on file and will be available to relevant personnel in various agencies within the federal government.<br /><br />​Submission of a TechWatch Meeting Request does not commit the government to issue a solicitation, make a contract award, or pay any costs associated with preparing the meeting request or attending a meeting. The BDR Stakeholder Portal does not accept unsolicited proposals, as described in FAR Subpart 15.6. ​
<br /><br />It is the responsibility of the submitter to mark all proprietary, confidential, or trade secret material appropriately. Authorized System Administrators, Agency Administrators, and Subject Matter Experts may have access to submitted information and materials; however, submissions are not releasable to the Public.​
<br /><br />Any changes to this form will not be saved until you Submit. If you are inactive on this page for 15 minutes you will be automatically logged out and any changes will not be saved. ` + "</div>")

    }
}




/***************************************
 * SUBMISSION / REQUIRED FIELD STATE
 ***************************************/
function validateSubmission() {

    clearRequiredFields();
    var target = $("#bdr_submitforreview").prop('checked');//$('#avtex_submitforreview option:selected').val();
    if (target == false) {
        $('#UpdateButton').hide();
        $(".submit-button").hide();
        $(".save-button").show();

        $("#avtex_submittedbyid option")[1].selected = false;
        if ($("#submittedby").length == 0) {
            $("#avtex_submittedbyid").before("<label id='submittedby'></label>");
        }
        else {
            $("#submittedby").text("");
        }
        $("#avtex_submissiondate_datepicker_description")[0].value = "";
        $("#avtex_submissiondate")[0].value = "";
        localStorage.removeItem('savecloseTW');
        $("#avtex_externalstatus").val('1');

    } else {
        // $('#UpdateButton').show();
        $(".submit-button").show();
        $(".save-button").hide();

        makeRequired("avtex_primaryworksitestreet1");
        makeRequired("avtex_primaryworksitecity");
        makeRequired("avtex_primaryworksitestateprovince");
        makeRequired("avtex_primaryworksitepostalcode");
        makeRequired("avtex_primaryworksitecountry");
        makeRequired("avtex_organizationdomaintype");
        makeRequired("avtex_organizationtype");

        makeRequired("avtex_pendingthisproduct_choice");
        makeRequired("avtex_currentthisproduct_choice");
        makeRequired("avtex_pendinganyproduct_choice");

        makeRequired("avtex_mainproducttypeid");
        makeRequiredSubgrid("TechWatch_ProductSubTypes", "bdr_productsubtypesgrid", "Provide at least one Product Sub Type");
        makeRequired("avtex_proprietaryname");
        makeRequired("avtex_nonproprietaryname");
        makeRequired("avtex_productdescription");
        makeRequired("avtex_threatareagroupid");
        makeRequiredSubgrid("TechWatch_Product_ThreatAreas", "bdr_threatareasgrid", "Provide at least one Threat Area");
        makeRequired("avtex_technologyreadinesslevel");
        
        if(!$("#bdr_isareaofinterestnotapplicable").prop('checked'))
            makeRequiredSubgrid("TechWatch_AreasOfInterest", "bdr_areasofinterestgrid", "Provide at least one Area of Interest");

        //if(!$("#avtex_doesrelatetoactivecampaign").prop('checked'))
        //    makeRequired("avtex_campaign");
        
        makeRequired("avtex_primaryobjective");
        //makeRequired("avtex_campaign");

        $("#avtex_submittedbyid option")[1].selected = true;
        var user = userFullNameVar;
        if ($("#submittedby").length == 0) {
            $("#avtex_submittedbyid").before("<label id='submittedby'>" + user + "</label>");
        }
        else {
            $("#submittedby").text(user);
        }
        $("#avtex_externalstatus").val('2');
        $("#avtex_submissiondate_datepicker_description")[0].value = getTodayDate("mdy");
        $("#avtex_submissiondate")[0].value = getTodayDate();

        
    }
}

function clearRequiredFields() {
    makeNotRequired("avtex_primaryworksitestreet1");
    makeNotRequired("avtex_primaryworksitecity");
    makeNotRequired("avtex_primaryworksitestateprovince");
    makeNotRequired("avtex_primaryworksitepostalcode");
    makeNotRequired("avtex_primaryworksitecountry");
    makeNotRequired("avtex_organizationdomaintype");
    makeNotRequired("avtex_organizationtype");

    makeNotRequired("avtex_pendingthisproduct_choice");
    makeNotRequired("avtex_currentthisproduct_choice");
    makeNotRequired("avtex_pendinganyproduct_choice");

    makeNotRequired("avtex_mainproducttypeid");
    makeNotRequiredSubgrid
    makeNotRequiredSubgrid("TechWatch_ProductSubTypes", "bdr_productsubtypesgrid");
    makeNotRequired("avtex_proprietaryname");
    makeNotRequired("avtex_nonproprietaryname");
    makeNotRequired("avtex_productdescription");
    makeNotRequired("avtex_threatareagroupid");
    makeNotRequiredSubgrid("TechWatch_Product_ThreatAreas", "bdr_threatareasgrid");
    makeNotRequired("avtex_technologyreadinesslevel");
    
    makeNotRequiredSubgrid("TechWatch_AreasOfInterest", "bdr_areasofinterestgrid");

    
    makeNotRequired("avtex_primaryobjective");
    //makeNotRequired("avtex_campaign");

}

function saveForm(isSubmit) {
    //$('#InsertButton').click();

    if(!isSubmit)
    {
        $("#avtex_submitforreview").prop("checked", false);
        $("#avtex_submitforreview").change();
    }
    $('#UpdateButton').click();
}


/***************************************
 * REQUIRED FIELD MARKING PER TAB
 ***************************************/
function setRequiredFieldsTab2() {
    markRequiredField("avtex_primaryworksitestreet1");
    markRequiredField("avtex_primaryworksitecity");
    markRequiredField("avtex_primaryworksitestateprovince");
    markRequiredField("avtex_primaryworksitepostalcode");
    markRequiredField("avtex_primaryworksitecountry");
    //    markRequiredField("avtex_registeredsam");
    markRequiredField("avtex_organizationdomaintype");
    //   markRequiredField("avtex_naicscodeid");
    markRequiredField("avtex_organizationtype");

}

function setRequiredFieldsTab3() {}

function setRequiredFieldsTab4() {
    markRequiredField("avtex_proprietaryname");
    markRequiredField("avtex_nonproprietaryname");
    markRequiredField("avtex_pendingthisproduct_choice");
    markRequiredField("avtex_currentthisproduct_choice");
    markRequiredField("avtex_pendinganyproduct_choice");
    markRequiredField("avtex_threatareagroupid");
    markRequiredField("avtex_technologyreadinesslevel");
    markRequiredField("avtex_productdescription");
    markRequiredField("avtex_mainproducttypeid");

    //Need to mark Product Sub Type as required!

}

function setRequiredFieldsTab5() {
    markRequiredField("avtex_primaryobjective");
    //markRequiredField("avtex_campaign");
}


/***************************************
 * DATE HELPERS
 ***************************************/
function getTodayDate(format) {
    var today = new Date();
    var dd = today.getDate();
    var mm = today.getMonth() + 1;
    var yyyy = today.getFullYear();
    if (format == "mdy") {
        return today.toLocaleDateString();
    }
    else {
        return today.toString("yyyy-MM-dd") + 'T12:00:00.0000000Z';
    }
}