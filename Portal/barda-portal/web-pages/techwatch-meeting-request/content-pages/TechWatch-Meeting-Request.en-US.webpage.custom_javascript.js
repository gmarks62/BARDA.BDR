$(document).ready(function () {

    var saveClose = localStorage.getItem('savecloseTW');
    if (saveClose == "1") {
        localStorage.removeItem('savecloseTW');
        //window.location.replace("https://" + window.location.hostname + "/ez-baa/");
        window.location.replace("/techwatch/");
    }

    //For any SharePoint Subgrid, remove "New Folder" functionality
    $(".sharepoint-grid").find(".add-folder").hide();

    var actions = $(".actions").clone();
    $(".tab").prepend(actions);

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

    // bind the click event to this custom buttton
   $(".btnSaveAndClose").bind("click", function () {
            // perform your own logic here.
            localStorage.setItem('savecloseTW', '1');
            var name = $(this).closest(".actions").find(".btn").not(this).last().attr('name');
            WebForm_DoPostBackWithOptions(new WebForm_PostBackOptions(name, '', true, '', '', false, true));
            
            });

           countCharacterDescriptionFields(); 

});  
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
function removeRequiredValidator(fieldName) {
    try {
        
        if ($("#" + fieldName) != undefined) {
            $("#" + fieldName).closest(".control").prev().removeClass("required"); 
            $("#" + fieldName).prop("required", false);

            for (i = 0; i < Page_Validators.length; i++) {
                if (Page_Validators[i].id == "RequiredFieldValidator" + fieldName) {
                    Page_Validators.splice(i);
                }
            }
        }
    } catch (error) {
        errorHandler(error);
    }
}

//ABOUT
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

function about_SetFieldsOnChange(){ 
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
//FUNDING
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
//TECHWATCH
function techwatch_setFieldsOnChange() {
    
  $("#avtex_doesrelatetoactiveezbaa_aoi").change(onRelatedEzBaaAOIChange);
  onRelatedEzBaaAOIChange();
  $("#avtex_doesrelatetoactivebaaa_aoi").change(onRelatedBaaAOIChange);
  onRelatedBaaAOIChange();
  $("#avtex_doesrelatetoactivecampaign").change(onRelatedCampaignChange);
  onRelatedCampaignChange();

}
function onRelatedEzBaaAOIChange() {
 
  var isNAChecked = $("#avtex_doesrelatetoactiveezbaa_aoi").is(":checked");
  if (isNAChecked == false){
    addRequiredValidator("avtex_areaofinterestezbaa");
    $("#avtex_areaofinterestezbaa_label").parents('td').show();   
  }
  else {
    removeRequiredValidator("avtex_areaofinterestezbaa");
   //lookup - #avtex_areaofinterestezbaa_name
   //remove existing value
   $("#avtex_areaofinterestezbaa").val("");
   //rendered as dropdown - #avtex_areaofinterestezbaa_label
    $("#avtex_areaofinterestezbaa_label").parents('td').hide(); 
  }
}
function onRelatedBaaAOIChange() {
 
  var isNAChecked = $("#avtex_doesrelatetoactivebaaa_aoi").is(":checked");
  if (isNAChecked == false){
    addRequiredValidator("avtex_areaofinterestbaa");
    $("#avtex_areaofinterestbaa_label").parents('td').show();
  }
  else {
    removeRequiredValidator("avtex_areaofinterestbaa");
    $("#avtex_areaofinterestbaa").val("");
    $("#avtex_areaofinterestbaa_label").parents('td').hide();
  }
}
function onRelatedCampaignChange() {
 
  var isNAChecked = $("#avtex_doesrelatetoactivecampaign").is(":checked");
  if (isNAChecked == false){
    addRequiredValidator("avtex_campaign");
    $("#avtex_campaign_label").parents('td').show();
  }
  else {
    removeRequiredValidator("avtex_campaign");
    $("#avtex_campaign").val("");
    $("#avtex_campaign_label").parents('td').hide();
  }
}

//PRODUCT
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
            $('[data-name="tab_Step5_section_Indication"]').parent().show();jquery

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

//Internal.js if not updating, so storing references here:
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

function countCharacterDescriptionFields() {
    $('#avtex_iuedescription').before("<span id='word_count_iuedescription' class='badge alert-success'>0</span> characters</p>");

    var text = $('#avtex_iuedescription').val();
    if(nbrChar)
    {
    var nbrChar = text.length;
    setCharacterCount('span#word_count_iuedescription', nbrChar, 100);

    $('#avtex_iuedescription').keyup(function () {
        var text = $(this).val();
        setCharacterCount('span#word_count_iuedescription', text.length, 100);
    });
    }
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