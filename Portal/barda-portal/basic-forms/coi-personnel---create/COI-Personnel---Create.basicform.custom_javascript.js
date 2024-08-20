/*$(document).ready(function() {
$("#InsertButton").after("<button class='submit-btn btn btn-primary form-action-container-left' id='submitandnewCOI' onclick='submitNewCOI()'>Submit & Create New</button>");
});


function submitNewCOI(){
    localStorage.setItem("newCOI",1);
$("#InsertButton").click();
}*/

$(document).ready(function () {

    makeNotRequired("avtex_name");
    makeRequired("avtex_name");
    markRequiredField("avtex_name");

    
});

{% include "BasicForms-RequiredField-Functions" %}