function setTitleHiddenField(beforeFieldId, value)
{
    if($("#previousProjectTitle").length == 0)
    {
        $("#" + beforeFieldId).before("<input type='hidden' id='previousProjectTitle' />");
    }
        
    $("#previousProjectTitle").val(value);
}

function callSharePointUpdateFlow(url,dataRequest)
{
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
          console.log("Update Complete");
        },
        error: function (data, textStatus, xhr) {
            console.log("Update Error");
        }
      }).done(function () {
      });
}

function refreshDocumentLocation(recordId){
    webapi.safeAjax({
        type: "GET",
        url: "/_api/sharepointdocumentlocations?$filter=_regardingobjectid_value eq '" + recordId + "' and name ne '" + Date.now() + "'&$select=sharepointdocumentlocationid",
        contentType: "application/json",
        success: function (res) {
            if(res.value.length > 0)
            {
                var postJson = {"description": "Updated"};
        

                //Update contact with last successful login
                webapi.safeAjax({
                    type: "PATCH",
                    url: "/_api/sharepointdocumentlocations(" + res.value[0].sharepointdocumentlocationid +")",
                    contentType: "application/json",
                    data: JSON.stringify(postJson),
                    success: function (res) {
                        console.log(res);
                    }
                    });
                }
            }
            
    });
    
    


    
}