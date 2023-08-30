$(document).ready(function(){
    AddCloseButton();
});

function AddCloseButton(){
    var redirectUrl = "";
    if(new URLSearchParams(window.location.search).get('id') != null)
        redirectUrl = new URLSearchParams(window.location.search).get('source') + "?ID=TUM0d01UQTJNemt4T0RjMk16WXpNVGcxTkRnPU1DNDBNREV3TURZd09USTRNRFExTnpjNE1DNHlNVEV4T1RjNE9URXlOek14TWpBd05RPT1NQzR3TkRFM05qVXdNVFkxTVRnNU9UQTRPVFE9&REC=" + new URLSearchParams(window.location.search).get('id');
    else
        redirectUrl = new URLSearchParams(window.location.search).get('source')

    var button ="<input type='button' class='btn btn-primary' value='Cancel' onclick=\"window.location.href='" + redirectUrl + "'\"/>"
    $("#EntityFormControl_EntityFormView").next().append(button);
};