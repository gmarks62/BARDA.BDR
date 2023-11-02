$(document).ready(function () {

        var postJson = {"adx_identity_lastsuccessfullogin": new Date()};
        if('{{user.avtex_passwordlastupdatedon}}' == ""){
            postJson["avtex_passwordlastupdatedon"] = new Date()
        }

        //Update contact with last successful login
        webapi.safeAjax({
            type: "PATCH",
            url: "/_api/contacts({{user.Id}})",
            contentType: "application/json",
            data: JSON.stringify(postJson),
            success: function (res) {
                console.log(res);
            }
        });

        

    });


    

