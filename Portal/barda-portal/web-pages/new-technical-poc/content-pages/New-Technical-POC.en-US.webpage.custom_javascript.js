$(document).ready(function() {

 //$('#parentcustomerid').parents('.control').after("<a href='#' id='new_org_link' target='_self' onclick=\"window.location = '../new-poc-organization'\">Add Organization</a>");

    //loadOrganizations();
   $("div").find(".footer_logos").parents('section').hide();
   $('#InsertButton').before("<button class='save-button btn-default btn' type='button' onclick='checkContactExist()'>Save</button>");
    $('#InsertButton').hide();

    //Set Organization if it exists in the querystring
    let newOrgId = getUrlParameter("id");
    if(newOrgId != null)
    {
        $("#parentcustomerid").val(newOrgId)
    }
    else{
        $("#parentcustomerid").val("")
    }

});

function getURL(){
 return '{{ settings["FLOW/PortalFindContactByEmail"]}}';
}

function checkContactExist(){
    
    var email = $("#emailaddress1").val();
var fullname = $("#firstname").val() + " " +$("#lastname").val();
     var url = getURL();
     var dataRequest = {
        email: email
    };
    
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
            debugger;
            if (data.Contact == null){
                if(typeof opener.callParent === 'function')
                {
                    //opener.callParent(null,fullname);
                }
                
                 $('#InsertButton').click();
            }
            else {
                var contact = data.Contact;
                // $("#save_error").show();
                if(typeof opener.callParent === 'function')
                {
                    //opener.callParent(contact.contactid,contact.fullname);
                }
    
    window.close();
            }
        },
        error: function (data, textStatus, xhr) {
            debugger;
        console.log(data.Contact);
        }
    }).done(function() {
       });

}

function loadOrganizations(){
  var url = window.location.protocol+"//"+window.location.hostname +"/getMyOrganizations";
  var currentUserAccountId =  '{{ user.parentcustomerid.id}}';
    $.get(url,   function(data) { 
    var orgs = JSON.parse(data.trim());
 if (orgs.length > 0){
     $("#parentcustomerid option").remove();
      $("#parentcustomerid").append($('<option></option>').attr('value', '').text('--'));
     $.each(orgs, function (key, entry) {
     $("#parentcustomerid").append($('<option></option>').attr('value', entry.id).text(entry.name));
   })
   $("#parentcustomerid option[value='"+currentUserAccountId+"']").attr("selected", true);
 
   $("#parentcustomerid option[value='']").attr("selected", true);
 }
      })
      .fail(function() {
     alert( "error" );
   });
}

function calledviaopener(){
    alert('hi');
}

function removeContact(){
    var id = "";
    var url = "";
$("#parentcustomerid option").each(function()
{  
    var id = $(this).val();
    removeOption(id);
});
}

function removeOption(id){
   var url = window.location.protocol+"//"+window.location.hostname +"/getContactById?id="+id;
    $.get(url,   function(data) { 
   var contacts = JSON.parse(data.trim());
if (contacts.length > 0){
    id="\""+id+"\"";
    var query = '#parentcustomerid option[value='+id+']';
$(query).remove()
}
     })
     .fail(function() {
    alert( "error" );
  });
}

function getUrlParameter(sParam) {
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
}