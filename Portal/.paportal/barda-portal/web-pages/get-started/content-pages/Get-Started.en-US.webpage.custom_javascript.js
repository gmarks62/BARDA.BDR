$(document).ready(function(){
    $('.view-grid').on('DOMNodeInserted', function(e){
      
      if( $('.view-grid tr').length ) 
{
      $('.details-link').each(function(){
     this.href += '&id=' + submissionId;
});
}

    });
});



var getUrlParameter = function getUrlParameter(sParam) {
    debugger;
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

var submissionId = getUrlParameter('id');


$('.btn-entitylist-filter-submit').attr('disabled','disabled');

$(document).on("click",".btn-entitylist-filter-submit", function () {
  $('.view-grid').show();
  
});

$("input").change(function(){
$('input').each(function() {
        if(!$(this).val()){
          $('.btn-entitylist-filter-submit').attr('disabled','disabled');
       
    }else{
       $('.btn-entitylist-filter-submit').removeAttr('disabled');
    }
});
});

$("input[name='0']").attr('maxlength','9');
$("input[name='1']").attr('maxlength','5');
$("input[name='0']").on("keypress keyup blur",function (event) {    
   $(this).val($(this).val().replace(/[^\d].+/, ""));
    if ((event.which < 48 || event.which > 57)) {
        event.preventDefault();
    }
});

$("input[name='1']").on('input', function() {
  var c = this.selectionStart,
      r = /[^a-z0-9]/gi,
      v = $(this).val();
  if(r.test(v)) {
    $(this).val(v.replace(r, ''));
    c--;
  }
  this.setSelectionRange(c, c);
});

$('.view-empty').html("It doesn't look like we have that Organization in our database. If you have a DUNS and CAGE / NCAGE code, you can add the organization: <a class='new-organization-button btn btn-info' >Add Organization</a>");
$('.new-organization-button').attr('href', '/new-organization/?id=' + submissionId);
