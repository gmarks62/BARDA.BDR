$( document ).ready(function() {
$("#InsertButton").after("<button class='submit-btn btn btn-primary form-action-container-left' id='submitandnew' onclick='submitNew()'>Submit & Create New</button>");
});


function submitNew(){
    localStorage.setItem("newKP",1);
$("#InsertButton").click();
}
