
var currentStep = $('#avtex_currentstep').val();
$(document).ready(function () {
  $("#UpdateButton").hide();
var pagetitle = 'EZ-BAA Full Proposal : '+$("#avtex_name").val();
 $("li.active").text(pagetitle);
    if (currentStep == "1"){
step1Load();
    }
      $('table[data-name="document_templates"]').parents('div').first().addClass('doc-table')
   var docTitle = "<div id='uploadtitle' class='doc-title'><h3>Upload Documents</h3>The EZ-BAA Cost and Pricing Proposal and EZ-BAA Statement of Work (SOW) are required as a part of the EZ-BAA Submission. Any additional attachments, such as relevant publication and graphs, are for supplementary information only and may not be reviewed.";
   docTitle += "</br><p>Only file types listed below are allowed:</p> <ul><li>PDF</li><li>XLS (and XLSX)</li><li>DOC (and DOCX)</li><li>XLT (and XLTX)</li><li>DOT (and DOTX)</li><li>Image Files (PNG, JPEG, GIF, BMP)</li><li>PPT (and PPTX)</li></ul>";
   docTitle += ("</div></br>");
   $('table[data-name="document_templates"]').before(docTitle);
     //$('fieldset:visible legend').hide();
    $("#avtex_keypersonnel").closest('div').find('div.text-muted').hide();
    $("#avtex_potentialcoi").closest('div').find('div.text-muted').hide();
     // showiFrameDoc();


     var target = document.querySelector('.sharepoint-loading')
    var observer = new MutationObserver(function (mutations) {
        //Remove the delete button and since that was the only option, delete the full action dropdown
        var index = $(".delete-link").closest("td").index();
        $(".delete-link").closest("td").each(function () {
            $(this).remove()
        });

    });

    // Pass in the target node, as well as the observer options.
    observer.observe(target, {
        attributes: true,
        childList: true,
        characterData: true
    });

    setTimeout(() => {
        $("#avtex_keypersonnel").closest('.control').remove();
        $("#avtex_potentialcoi").closest('.control').remove();
        $("#avtex_keyorganizations").closest('.control').remove();    
    }, 1000);

    $("#avtex_fundingsource").hide();
    //$("#avtex_fundingsource_label").attr("class", "custom-section");
    $("#avtex_fundingsource_label").attr("style", "margin-left:-30px");
    $('table[data-name="fundingsource"]').attr("style", "margin-left:30px");

    conditionalShowHides();
});
// Control of all chevrons
/*
$("div[data-name='Step1']").hide();
$("div[data-name='Step2']").hide();
$("div[data-name='Step3']").hide();
$("div[data-name='Step4']").hide();
$("div[data-name='Step5']").hide();
$("div[data-name='Step6']").hide();
$("div[data-name='Step7']").hide();*/

function conditionalShowHides(){
	if ($("#avtex_priorgovernmentawards3years input[type='radio']:checked").val() == 1) {//true
        $("#avtex_contractorgrantname").parents('td').show();
        $("#avtex_governmententities").parents('td').show();
    }
    else {
        $("#avtex_contractorgrantname").parents('td').hide();
        $("#avtex_governmententities").parents('td').hide();
        $("#avtex_governmententitiessubtype").parents('td').hide();
        $("#avtex_othergovernmententities").parents('td').hide();
    }
	
}

window.setInterval(function() {

var subcontractorsCompanyCostSum = 0;

    $("td[data-attribute='avtex_companycostshare']").each(function() {
        var rowSubDollarAmount = $(this).text().replace(/[^\w\s.]/gi, '').replace('US','');
        subcontractorsCompanyCostSum += parseFloat(rowSubDollarAmount);
        $("#sum-subcontractors-company").val(subcontractorsCompanyCostSum);
    });
    var formattedSubSum = subcontractorsCompanyCostSum.toFixed(2).replace(/\d(?=(\d{3})+\.)/g, '$&,');
    if ($('#WebResource_subcontractorsBudgetTotals').length > 0){
        if ( $('#WebResource_subcontractorsBudgetTotals')[0].contentDocument.getElementsByClassName('company-cost').length > 0){
     $('#WebResource_subcontractorsBudgetTotals')[0].contentDocument.getElementsByClassName('company-cost')[0].innerText = '$' + formattedSubSum;
        }
    }

        var subcontractorsDriveCostSum = 0;
    $("td[data-attribute='avtex_drivecost']").each(function() {
        if (this.parentNode.getAttribute("data-entity") == "avtex_submissionsubcontractor"){
        var rowSubDriveDollarAmount = $(this).text().replace(/[^\w\s.]/gi, '').replace('US','');
        subcontractorsDriveCostSum += parseFloat(rowSubDriveDollarAmount);
         $("#sum-subcontractors-drive").val(subcontractorsDriveCostSum);
        }
    });
    var formattedSubDriveSum = subcontractorsDriveCostSum.toFixed(2).replace(/\d(?=(\d{3})+\.)/g, '$&,');
     if ($('#WebResource_subcontractorsBudgetTotals').length > 0){
          if ( $('#WebResource_subcontractorsBudgetTotals')[0].contentDocument.getElementsByClassName('drive-cost').length > 0){
    $('#WebResource_subcontractorsBudgetTotals')[0].contentDocument.getElementsByClassName('drive-cost')[0].innerText = '$' + formattedSubDriveSum;
          }
}


}, 100);

// Step Loading Functions 
function step1Load() {
    $("div[data-name='Step1']").show();
    $("div[data-name='Step2']").hide();
    $("div[data-name='Step3']").hide();
    $("div[data-name='Step4']").hide();
    $("div[data-name='Step5']").hide();
    $("div[data-name='Step6']").hide();
    $("div[data-name='Step7']").hide();
    $("div[data-name='Step8']").hide();
    $('.step-one').addClass('current');
    $('.step-two').removeClass('current');
    $('.step-three').removeClass('current');
    $('.step-four').removeClass('current');
    $('.step-five').removeClass('current');
    $('.step-six').removeClass('current');
    $('.step-seven').removeClass('current');
    $('.step-eight').removeClass('current');
    contactTypeOnChange();
    onDriveAcceleratorOnChange();
    onScientificConferenceOnChange();
    onScientificPublicationOnChange();
}

function step2Load() {
    $("div[data-name='Step1']").hide();
    $("div[data-name='Step2']").show();
    $("div[data-name='Step3']").hide();
    $("div[data-name='Step4']").hide();
    $("div[data-name='Step5']").hide();
    $("div[data-name='Step6']").hide();
    $("div[data-name='Step7']").hide();
    $("div[data-name='Step8']").hide();
    $('.step-one').removeClass('current');
    $('.step-two').addClass('current');
    $('.step-three').removeClass('current');
    $('.step-four').removeClass('current');
    $('.step-five').removeClass('current');
    $('.step-six').removeClass('current');
    $('.step-seven').removeClass('current');
    $('.step-eight').removeClass('current');
    onOrganizationTypeChange();
    onOrganizationLegalTypeChange();
    hasCurrentBARDAContractOnChange();
}

function step3Load() {
    $("div[data-name='Step1']").hide();
    $("div[data-name='Step2']").hide();
    $("div[data-name='Step3']").show();
    $("div[data-name='Step4']").hide();
    $("div[data-name='Step5']").hide();
    $("div[data-name='Step6']").hide();
    $("div[data-name='Step7']").hide();
    $("div[data-name='Step8']").hide();
    $('.step-one').removeClass('current');
    $('.step-two').removeClass('current');
    $('.step-three').addClass('current');
    $('.step-four').removeClass('current');
    $('.step-five').removeClass('current');
    $('.step-six').removeClass('current');
    $('.step-seven').removeClass('current');
    $('.step-eight').removeClass('current');
    onProductTypeOnChange();
}

function step4Load() {
    $("div[data-name='Step1']").hide();
    $("div[data-name='Step2']").hide();
    $("div[data-name='Step3']").hide();
    $("div[data-name='Step4']").show();
    $("div[data-name='Step5']").hide();
    $("div[data-name='Step6']").hide();
    $("div[data-name='Step7']").hide();
    $("div[data-name='Step8']").hide();
    $('.step-one').removeClass('current');
    $('.step-two').removeClass('current');
    $('.step-three').removeClass('current');
    $('.step-four').addClass('current');
    $('.step-five').removeClass('current');
    $('.step-six').removeClass('current');
    $('.step-seven').removeClass('current');
    $('.step-eight').removeClass('current');
    onOtherHHSOnChange();
    onOtherDODOnChange();
    onOtherDepartmentOnChange(); 
    hasCurrentBARDAContractOnChange();
    governmentEntitiesOnChange();
    governmentEntitiesSubTypeOnChange();
}

function step5Load() {
    $("div[data-name='Step1']").hide();
    $("div[data-name='Step2']").hide();
    $("div[data-name='Step3']").hide();
    $("div[data-name='Step4']").hide();
    $("div[data-name='Step5']").show();
    $("div[data-name='Step6']").hide();
    $("div[data-name='Step7']").hide();
    $("div[data-name='Step8']").hide();
    $('.step-one').removeClass('current');
    $('.step-two').removeClass('current');
    $('.step-three').removeClass('current');
    $('.step-four').removeClass('current');
    $('.step-five').addClass('current');
    $('.step-six').removeClass('current');
    $('.step-seven').removeClass('current');
    $('.step-eight').removeClass('current');
    // setInterval(timerIncrement, 66000);
}

function step6Load() {
    $("div[data-name='Step1']").hide();
    $("div[data-name='Step2']").hide();
    $("div[data-name='Step3']").hide();
    $("div[data-name='Step4']").hide();
    $("div[data-name='Step5']").hide();
    $("div[data-name='Step6']").show();
    $("div[data-name='Step7']").hide();
    $("div[data-name='Step8']").hide();
    $('.step-one').removeClass('current');
    $('.step-two').removeClass('current');
    $('.step-three').removeClass('current');
    $('.step-four').removeClass('current');
    $('.step-five').removeClass('current');
    $('.step-six').addClass('current');
    $('.step-seven').removeClass('current');
     $('.step-eight').removeClass('current');
}

function step7Load() {
    $("div[data-name='Step1']").hide();
    $("div[data-name='Step2']").hide();
    $("div[data-name='Step3']").hide();
    $("div[data-name='Step4']").hide();
    $("div[data-name='Step5']").hide();
    $("div[data-name='Step6']").hide();
    $("div[data-name='Step7']").show();
    $("div[data-name='Step8']").hide();
    $('.step-one').removeClass('current');
    $('.step-two').removeClass('current');
    $('.step-three').removeClass('current');
    $('.step-four').removeClass('current');
    $('.step-five').removeClass('current');
    $('.step-six').removeClass('current');
    $('.step-seven').addClass('current');
    $('.step-eight').removeClass('current');

    
}

function step8Load() {
    $("div[data-name='Step1']").hide();
    $("div[data-name='Step2']").hide();
    $("div[data-name='Step3']").hide();
    $("div[data-name='Step4']").hide();
    $("div[data-name='Step5']").hide();
    $("div[data-name='Step6']").hide();
    $("div[data-name='Step7']").hide();
    $("div[data-name='Step8']").show();
    $('.step-one').removeClass('current');
    $('.step-two').removeClass('current');
    $('.step-three').removeClass('current');
    $('.step-four').removeClass('current');
    $('.step-five').removeClass('current');
    $('.step-six').removeClass('current');
    $('.step-seven').removeClass('current');
    $('.step-eight').addClass('current');
    setAddFilesDialogue();

     
}

function contactTypeOnChange(){
  if ($('#avtex_contacttype').val() == "a67800be-dc5b-e911-a96e-001dd80081ad"){
      $("#avtex_contacttypenote").parents('td').show();
  }
  else {
    $("#avtex_contacttypenote").parents('td').hide();
  }
}

function onDriveAcceleratorOnChange(){
  if ($('#avtex_referralsource_driveaccelerator_selected').is(":checked")){
      $("#avtex_accelerators").parents('td').show();
  }
  else {
    $("#avtex_accelerators").parents('td').hide();
  }
}

function onScientificConferenceOnChange(){
  if ($('#avtex_referralsource_scientificconference').is(":checked")){
      $("#avtex_referralsource_scientificconferencetext").parents('td').show();
  }
  else {
    $("#avtex_referralsource_scientificconferencetext").parents('td').hide();
  }
}

function onScientificPublicationOnChange(){
  if ($('#avtex_referralsource_scientificpublication').is(":checked")){
      $("#avtex_referralsource_scientificpublicationtext").parents('td').show();
  }
  else {
    $("#avtex_referralsource_scientificpublicationtext").parents('td').hide();
  }
}

function onOrganizationLegalTypeChange(){
  if($("#avtex_organizationlegaltype_name").val() != null){
    if ($("#avtex_organizationlegaltype_name").val().toLowerCase().indexOf("other") > -1 ){
     $("#avtex_organizationlegaltypenote").parents('td').show();
  }
  else {
    $("#avtex_organizationlegaltypenote").parents('td').hide();
  }
  }
  else {
       $("#avtex_organizationlegaltypenote").parents('td').hide();
  }
}

function onOrganizationTypeChange(){
if($("#avtex_organizationtype_name").val() != null){
   if (  $("#avtex_organizationtype_name").val().toLowerCase().indexOf("other") > -1 ){
     $("#avtex_otherorganizationtype").parents('td').show();
  }
  else {
    $("#avtex_otherorganizationtype").parents('td').hide();
  }
}
 else {
    $("#avtex_otherorganizationtype").parents('td').hide();
  }
}


function governmentEntitiesOnChange() {
    var govEnt = $("#avtex_governmententities").val();
    if (govEnt == "4a6a28bc-475a-e911-a971-001dd800d5b0") //DoD
    {
        $("#avtex_governmententitiessubtype").parents('td').show();
        $("#avtex_othergovernmententities").parents('td').hide();
    }
    else if (govEnt == "566a28bc-475a-e911-a971-001dd800d5b0" || govEnt == "626a28bc-475a-e911-a971-001dd800d5b0") {
        $("#avtex_othergovernmententities").parents('td').show();
        $("#avtex_governmententitiessubtype").parents('td').hide();
    }
    else {
        $("#avtex_governmententitiessubtype").parents('td').hide();
        $("#avtex_othergovernmententities").parents('td').hide();
    }
}
function governmentEntitiesSubTypeOnChange() {
    var govSubType = $("#avtex_governmententitiessubtype").val();
     var govEnt = $("#avtex_governmententities").val();
    if (govSubType == "c20934f0-6195-ea11-a811-001dd801892c" || govEnt == "566a28bc-475a-e911-a971-001dd800d5b0" || govEnt == "626a28bc-475a-e911-a971-001dd800d5b0") //Other DoD
    {
        $("#avtex_othergovernmententities").parents('td').show();
    }
    else {
        $("#avtex_othergovernmententities").parents('td').hide();
    }
}

function hasCurrentBARDAContractOnChange(){
  if ($("#avtex_hascurrentbardacontract input[type='radio']:checked").val() == 1){//true
    $("#avtex_hascurrentbardacontractdate").parents('td').show();
    $("#avtex_hascurrentbardacontractpopenddate").parents('td').show();
    $("#avtex_hascurrentbardacontracttotalvalue").parents('td').show();
}
else {
  $("#avtex_hascurrentbardacontractdate").parents('td').hide();
    $("#avtex_hascurrentbardacontractpopenddate").parents('td').hide();
    $("#avtex_hascurrentbardacontracttotalvalue").parents('td').hide();
}
}

function onOtherHHSOnChange(){
  if ($('#avtex_fundingsource_otherhhs').is(":checked")){
      $("#avtex_fundingsource_otherhhstext").parents('td').show();
  }
  else {
    $("#avtex_fundingsource_otherhhstext").parents('td').hide();
  }
}

function onOtherDODOnChange(){
  if ($('#avtex_fundingsource_dod_otherdod').is(":checked")){
      $("#avtex_fundingsource_dod_otherdodtext").parents('td').show();
  }
  else {
    $("#avtex_fundingsource_dod_otherdodtext").parents('td').hide();
  }
}

function onOtherDepartmentOnChange(){
  if ($('#avtex_fundingsource_otherdepartment').is(":checked")){
      $("#avtex_fundingsource_otherdepartmenttext").parents('td').show();
  }
  else {
    $("#avtex_fundingsource_otherdepartmenttext").parents('td').hide();
  }
}

function showiFrameDoc(){
    var src = '../proposal-doc/?id='+$("#avtex_submission").val();
    $("#SPDocuments").hide();
    $("#SPDocuments").after("<iframe id='frameDoc' src='"+src+"' style='border:none; width:120%; height:600px' ></iframe>");

}


function setAddFilesDialogue(){
    setTimeout(function(){ 
        document.getElementsByName("overwrite")[0].checked = false;
        $( ".checkbox:contains('Overwrite')" ).hide();
$('button:contains("Add files")').before("<button class='addfiles-button btn-default btn' type='button'>Add Files</button>");
$('button:contains("Add files")').hide();
$(".addfiles-button").on("click", function() {
checkFileType();
});
  }, 2000); 
}

function checkFileType(){
 if ($("#errorFileType").length > 0){
    $("#errorFileType").hide();
 }
$("input[type=file]").each(function(index, field){
    if (field.files.length == 0){
        alert('Please select file(s)');
    }
    else{
        var pass = true;
  for(var i=0;i<field.files.length;i++) {
    const file = field.files[i];
    debugger;
    var ext = file.name.split('.')[file.name.split('.').length-1];
    if (ext.toUpperCase() != "PDF" && ext.toUpperCase() != "XLS" && ext.toUpperCase() != "XLSX" && ext.toUpperCase() != "DOC" && ext.toUpperCase() != "DOCX" 
    && ext.toUpperCase() != "XLT" && ext.toUpperCase() != "XLTX" && ext.toUpperCase() != "DOT"  && ext.toUpperCase() != "DOTX" 
    && ext.toUpperCase() != "PNG" && ext.toUpperCase() != "JPG" && ext.toUpperCase() != "JPEG" && ext.toUpperCase() != "GIF" && ext.toUpperCase() != "BMP" && ext.toUpperCase() != "PPT" && ext.toUpperCase() != "PPTX")
    {
      pass = false;
    }
  }
  if (pass){
    
      $('button:contains("Add files")').click();
  }
  else{
      if ($("#errorFileType").length > 0){
    $("#errorFileType").show();
 }
 else {
      var msg = "Invalid file type. Only file types listed below are allowed: <ul><li>PDF</li><li>XLS (and XLSX)</li><li>DOC (and DOCX)</li><li>XLT (and XLTX)</li><li>DOT (and DOTX)</li><li>Image Files (PNG, JPEG, GIF, BMP)</li><li>PPT (and PPTX)</li></ul></ul>";
    $('div').find('.form-horizontal.add-file').before("<div id='errorFileType' class='alert alert-block alert-danger error clearfix'>"+msg+"</div>")
  }
  }
    }
});
}
function onProductTypeOnChange(){
var productTypeId = $("#avtex_producttypeid").val();
if ($("#avtex_producttypeid option:selected").text().toLowerCase() == "other") {
    $("#avtex_otherproducttype").parents('td').show();
}
else {
     $("#avtex_otherproducttype").parents('td').hide();
}
}

