$( document ).ready(function() {
$("#InsertButton").after("<button class='submit-btn btn btn-primary form-action-container-left' id='submitandnewKO' onclick='submitNewKO()'>Submit & Create New</button>");

makeNotRequired("avtex_organization");
    makeRequired("avtex_organization");
    markRequiredField("avtex_organization");

   
});


function submitNewKO(){
    localStorage.setItem("newKO",1);
$("#InsertButton").click();
}

{% include "BasicForms-RequiredField-Functions" %}