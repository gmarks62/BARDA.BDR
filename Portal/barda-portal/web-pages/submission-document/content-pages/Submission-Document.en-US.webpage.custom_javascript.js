
removeFolder();
$(document).ready(function() {
   $("div").find(".footer_logos").parents('section').hide();
    $('#UpdateButton').hide();
   
    clickExternalFolder();
    setAddFilesDialogue();
  removeSortingHeader();
    $(window.parent).scrollTop($('#pack_0').offset().top);
   if ($("#avtex_submissionstatus").val() != "857220005") //not active
{
  //prevent user from overwriting and deleting document
  document.getElementsByName("overwrite")[0].checked = false;
  document.getElementsByName("overwrite")[0].disabled = true;
}
 

});

function clickExternalFolder(){
     if ( $("a[data-folderpath='/Applicant - External']").length == 1 ||  $(':not([data-foldername=""])').parents('tr.sp-item').length > 0 ){
          $(':not([data-foldername=""])').parents('tr.sp-item').hide();
    $("a[data-folderpath='/Applicant - External']").click();
  $(".sharepoint-breadcrumbs").remove();
  removeFolder();
     }
     else{
     setTimeout(function(){ 
 clickExternalFolder();
   }, 100); 
     }
}
function removeFolder(){
    if ($("tr[data-foldername='\"/\"']").length == 1 && $("#hideFolder").text() == "0"){
         $("tr[data-foldername='\"/\"']").remove();
         $("#hideFolder").val('1');
    }
    else {
     setTimeout(function(){ 
 removeFolder();
   }, 100); 
    }
}

function removeSortingHeader(){
  if ($("table[aria-label='Document list']").find('th').length > 0) {
  $("table[aria-label='Document list']").find('th')[0].innerHTML = "<span class=\"sharepoint-custom-header\">Name</span>";
 $("table[aria-label='Document list']").find('th')[1].innerHTML = "<span class=\"sharepoint-custom-header\">Modified On</span>";
 $("table[aria-label='Document list']").find('th')[2].innerHTML = "<span class=\"sharepoint-custom-header\">Action</span>";
}
else {
     setTimeout(function(){ 
 removeSortingHeader();
   }, 100); 
    }
}


function setAddFilesDialogue(){
    setTimeout(function(){ 
      debugger;
$('button:contains("Add files")').before("<button class='addfiles-button btn-default btn' type='button'>Add Files</button>");
$('button:contains("Add files")').hide();
$('.padding-destinationfile').remove();
$(".addfiles-button").on("click", function() {
checkFileType();
}); 
removeFolder();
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
    var ext = file.name.split('.')[file.name.split('.').length-1];
    if (ext.toUpperCase() != "PDF" && ext.toUpperCase() != "XLS" && ext.toUpperCase() != "XLSX" && ext.toUpperCase() != "DOC" && ext.toUpperCase() != "DOCX" 
    && ext.toUpperCase() != "XLT" && ext.toUpperCase() != "XLTX" && ext.toUpperCase() != "DOT"  && ext.toUpperCase() != "DOTX" 
    && ext.toUpperCase() != "PNG" && ext.toUpperCase() != "JPG" && ext.toUpperCase() != "JPEG" && ext.toUpperCase() != "GIF" && ext.toUpperCase() != "BMP")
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
      var msg = "Invalid file type. Only file types listed below are allowed: <ul><li>PDF</li><li>XLS (and XLSX)</li><li>DOC (and DOCX)</li><li>XLT (and XLTX)</li><li>DOT (and DOTX)</li><li>Image Files (PNG, JPEG, GIF, BMP)</li></ul>";
    $('div').find('.form-horizontal.add-file').before("<div id='errorFileType' class='alert alert-block alert-danger error clearfix'>"+msg+"</div>")
  }
  }
    }
});
}