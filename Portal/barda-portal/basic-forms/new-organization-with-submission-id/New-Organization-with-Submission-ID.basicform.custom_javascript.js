$(document).ready(function(){
    AddCloseButton();
});

function AddCloseButton(){
    var button ="<input type='button' class='btn btn-primary' value='Cancel' onclick=\"window.location.href='" + new URLSearchParams(window.location.search).get('source') + "'\"/>"
    $("#EntityFormControl_EntityFormView").next().append(button);
};