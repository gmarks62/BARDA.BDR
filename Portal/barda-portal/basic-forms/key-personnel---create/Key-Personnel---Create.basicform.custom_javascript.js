$( document ).ready(function() {
$("#InsertButton").after("<button class='submit-btn btn btn-primary form-action-container-left' id='submitandnew' onclick='submitNew()'>Submit & Create New</button>");

makeNotRequired("avtex_keypersonnel");
    makeRequired("avtex_keypersonnel");
    markRequiredField("avtex_keypersonnel");

    
    
});


function submitNew(){
    localStorage.setItem("newKP",1);
$("#InsertButton").click();
}


{% include "BasicForms-RequiredField-Functions" %}