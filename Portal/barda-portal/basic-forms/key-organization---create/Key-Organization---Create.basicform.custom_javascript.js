$( document ).ready(function() {
$("#InsertButton").after("<button class='submit-btn btn btn-primary form-action-container-left' id='submitandnewKO' onclick='submitNewKO()'>Submit & Create New</button>");
});


function submitNewKO(){
    localStorage.setItem("newKO",1);
$("#InsertButton").click();
}
