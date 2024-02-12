$(document).ready(function(){
        $('table[data-name="hiddenSection"]').css("display","none");
$("#avtex_federalfundingtypeid_name").parents('td').hide();
     var contactId = '{{user.contactid}}';
     var orgId = $("#EntityFormControl_EntityFormView_EntityID").val();
    var filter = "avtex_contact/Id eq guid'{"+ contactId +"}' and avtex_organization/Id eq guid'{"+ orgId +"}'";
    debugger;
    $.ajax({
        type: "GET",
        contentType: "application/json; charset=utf-8",
        datatype: "json",
        url: "~/_odata/contacttoorg?$filter=" + filter,
        beforeSend: function (XMLHttpRequest) {
            XMLHttpRequest.setRequestHeader("Accept", "application/json");
        },
        async: false,
        success: function (data, textStatus, xhr) {
            if (data != null) {
                if (data.value.length > 0) {
                   $(".form-custom-actions")[0].innerHTML = "<div class='btn-default btn'>You have already been associated with this organization</div>";
                    $(".form-custom-actions")[1].innerHTML = "<div class='btn-default btn'>You have already been associated with this organization</div>"
                }
            }
        },
        error: function (xhr, textStatus, errorThrown) {
            //alert(textStatus + " " + errorThrown);
        }

    });

});