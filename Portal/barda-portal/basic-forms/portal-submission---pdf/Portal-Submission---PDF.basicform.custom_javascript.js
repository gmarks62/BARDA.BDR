var title = $("h4:contains('View details')", window.parent.document);
  for (var i=0;i<title.length;i++){
      title[i].innerText = "Download PDF";
  }
  var proposalType;
  var opportunityType;
  var modifiedonstr;
  var filename;
  $('head').append('<link rel="stylesheet" type="text/css" href="/portalsubmission.css">'); 
$(document).ready(function () {
  //  $("#modifiedon").parents('tr').hide();
 // $("#avtex_proposaltype").parents('tr').hide();

    
   $('table[data-name="titleSection"]')[0].innerHTML = "<tr><td><div id='overlay'><div class='cv-spinner'><div class='spinner_text'>Generating PDF. Please wait...</div><div class='spinner'></div></div></div></td></tr>";
     $("#overlay").fadeIn();
        proposalType = $("#avtex_proposaltype").val();
        opportunityType = $('#avtex_opportunitytype option:selected').text();
        generatePDF();
    /*     modifiedonstr = $("#modifiedon").val();
        var modifiedon = new Date(modifiedonstr);
        var id = '{{request.params.id}}'; //Portal Submission ID
        

var url = window.location.protocol+"//"+window.location.hostname +"/getSubmissionPDF/?id="+id;
    $.get(url,   function(data) {
         console.log(data);
   var attachments = JSON.parse(data.trim());

   if (attachments.length > 0){
   var pdfdatestr = attachments[0].modifiedon;
    var pdfdate = new Date(pdfdatestr);
    pdfdate.setHours(pdfdate.getHours() - 4);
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
    });*/
});

function showPDF(annotationid){
  window.location.replace("https://"+window.location.hostname+"/_entity/annotation/"+annotationid);
    $('#overlay').fadeOut();
     $("h4:contains('Download PDF')", window.parent.document).closest('div').find('button').click();
    //$(".close", window.parent.document)[2].click();
}

function getTemplateID(){
    if (proposalType == "857220003"){ //EZ-BAA Abstract
    filename = "EZ-BAA Abstract Submission.pdf";
        return '{{settings["Template-EZ-BAA Abstract Submission.pdf"]}}';
    }
    else if (proposalType == "857220001"){//EZ-BAA Full Proposal
    filename = "EZ-BAA Full Proposal Submission.pdf";
        return '{{settings["Template-EZ-BAA Full Proposal Submission.pdf"]}}';
    } 
    if (proposalType == "857220004"){ //BAA Market Research Abstract
    filename = "BAA Market Research Abstract Submission.pdf";
        return '{{settings["Template-BAA Market Research Abstract Submission.pdf"]}}';
    }
    else if (proposalType == "857220005"){//BAA Proposal
    filename = "BAA Proposal Submission.pdf";
        return '{{settings["Template-BAA Proposal Submission.pdf"]}}';
    }
    else if (opportunityType == "RFI"){//RFI
    filename = "RFI Submission.pdf";
        return '{{settings["Template-RFI Submission.pdf"]}}';
    } 
    else if (opportunityType == "RFP"){//RFP
    filename = "RFP Submission.pdf";
        return '{{settings["Template-RFP Submission.pdf"]}}';
    } 
    else if (opportunityType == "RTOR"){//RTOR
    filename = "RTOR Submission.pdf";
        return '{{settings["Template-RTOR Submission.pdf"]}}';
    }  
}

function getgeneratePDFURL(){
     return '{{ settings["FLOW/PortalSubmissionCreateSubmissionPDF"]}}';
}

function generatePDF(){
    debugger;
    var id = '{{request.params.id}}';
    var templateid = getTemplateID();
    var url = getgeneratePDFURL();
 var dataRequest = {
        portalsubmissionid: id,
        templateid: templateid,
        filename: filename
    };
 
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
       
               showPDF(data.recordid);
        },
        error: function (data, textStatus, xhr) {
           $('#overlay').fadeOut();
                alert("Failed to generate PDF");
        }
    }).done(function() {
       });
       });
}