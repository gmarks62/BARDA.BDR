/*$(document).ready(function () {
     $(".spinner_text")[0].innerText = "Generating PDF. Please wait...";
var modifiedonstr = $("#modifiedon").val();
var modifiedon = new Date(modifiedonstr);
//var id = "4AAB182A-A9E7-EA11-A815-001DD801877A"; //Use contact ID for Testing
var id = '{{request.params.id}}'; //Portal Submission ID
 var url = window.location.protocol+"//"+window.location.hostname +"/getSubmissionPDF/?id="+id;
    $.get(url,   function(data) {
         console.log(data);
   var attachments = JSON.parse(data.trim());
   if (attachments.length > 0){
   var pdfdatestr = attachments[0].modifiedon;
    var pdfdate = Date.parse(pdfdatestr);
    if (pdfdate.valueOf() > modifiedon.valueOf()){
showPDF(attachments[0].id);
    }
    else{
        generatePDF();
    }
   }
   else {
      generatePDF();
   }
     })
.done(function() {
   // alert( "second success" );
  })
  .fail(function() {
    alert( "Error retrieving attachment Please contact administrator." );
  })
  .always(function() {
    //alert( "finished" );
    });
});

function showPDF(annotationid){
    window.location.replace("https://"+window.location.hostname+"/_entity/annotation/"+annotationid);
}

function getTemplateID(){
   if (proposalType == "857220003"){ //abstract
    filename = "AbstractSubmission.pdf";
        return '35406d5c-eca1-eb11-b1ac-001dd801fec5';
    }
    else if (proposalType == "857220001"){//full proposal
    filename = "FullProposalSubmission.pdf";
        return '24abdd0e-fcbe-eb11-8236-001dd802dcc4';
    } 
}

function generatePDF(){
    var id = '{{request.params.id}}';
    var templateid = getTemplateID();
  var url = getUrl();
     var dataRequest = {
        portalsubmissionid: id,
        templateid: templateid
    };

function getUrl(){

    var url = "";
   if (window.location.host.indexOf("dev") > -1){
     url = "https://prod-20.usgovtexas.logic.azure.us:443/workflows/7d2e7adbc4634f17a90bc9bb4bbfc96b/triggers/manual/paths/invoke?api-version=2016-06-01&sp=%2Ftriggers%2Fmanual%2Frun&sv=1.0&sig=JUOKFNUbbiAzbk9QUGx562W4eWaClrCELKUdfL3yMt0";
  }
    else if (window.location.host.indexOf("test") > -1){
        url = "https://prod-00.usgovtexas.logic.azure.us:443/workflows/ec853f3d82474a90826f9b09082a524e/triggers/manual/paths/invoke?api-version=2016-06-01&sp=%2Ftriggers%2Fmanual%2Frun&sv=1.0&sig=-Hn750cnyc14-OS-ZTWFB3wzu3WZM9kTSXTjoS3eWnI";
    }
    else if (window.location.host.indexOf("training") > -1){
        url = "https://prod-07.usgovtexas.logic.azure.us:443/workflows/bb353390d4e049aaa43749481c2d8365/triggers/manual/paths/invoke?api-version=2016-06-01&sp=%2Ftriggers%2Fmanual%2Frun&sv=1.0&sig=rkA0-6Wk06S_6GJLcl8is1-T_wOgGlQ5dsO4qRmFPeY";
    }
    return url;
}

  
   
 /*
     $("#overlay").fadeIn(function(){

     $.ajax({
        type: "POST",
        contentType: "application/json; charset=utf-8",
        datatype: "json",
        url: url,
        data: JSON.stringify(dataRequest),
        beforeSend: function (XMLHttpRequest) {
            XMLHttpRequest.setRequestHeader("Accept", "application/json");
        },
        async: false,
        success: function (data, textStatus, xhr) {
          $('#overlay').fadeOut();
               showPDF(data.recordid);
        },
        error: function (data, textStatus, xhr) {
           $('#overlay').fadeOut();
                alert("Failed to generate PDF");
        }
    }).done(function() {
       });
       });
}*/