 $(document).ready(function () {
 var userId = '{{user.contactid}}';
if (userId.length == 0){
    localStorage.clear();
}


if (navigator.userAgent.indexOf("Chrome") == -1 || navigator.userAgent.indexOf("Edg") > -1){
    if (window.location.href.toLowerCase().indexOf("signin") > -1 || window.location.href.toLowerCase().indexOf("register") > -1 || window.location.href.toLowerCase().indexOf("verifycode") > -1) {
    $("#content").before('<div  class="row text-center browserBanner">Please use Chrome as your browser when accessing the BDR Portal </div>');
}
if ( $("#banner").length > 0 ){
    $("#banner").show();
}
}

if (window.location.href.toLowerCase().indexOf("verifycode") > -1){
    $(".help-block").text('Please check your Inbox and Spam folders for the security code.');
}
if (window.location.href.indexOf("SignIn?") > -1 && $("#loginValidationSummary").length > 0 && $("#Username").length > 0){
    if ($("#loginValidationSummary")[0].innerText == "Invalid sign-in attempt."){
        findRemainingLoginAttempt($("#Username").val());
    }
    else  if ($("#loginValidationSummary")[0].innerText.indexOf("The user account is currently locked. Please try again later.") > -1){
    $("#loginValidationSummary")[0].innerHTML = "The user account is currently locked. </br>Please try again in 24 hours or reset your password.";
    }
}
else if (window.location.href.indexOf("Login/ResetPassword") > -1 || window.location.href.indexOf("Login/Register") > -1 || window.location.href.indexOf("Manage/ChangePassword") > -1){
var div = document.createElement('div');
div.id = "pwPolicy";
div.className = "col-sm-offset-4 col-sm-10";
div.innerHTML = "</br>Passwords must be at least 8 characters long.</br>";
div.innerHTML += "Passwords must contain at least one lowercase letter.</br>";
div.innerHTML += "Passwords must contain at least one uppercase letter.</br>";
div.innerHTML += "Passwords must contain at least one number.</br>";
div.innerHTML += "Passwords must contain at least one special character (i.e.; !,@,#,$,%,^,&,*,etc.).</br></br>";
 if (navigator.userAgent.indexOf("Trident/") > -1){
$( ".form-group" ).last()[0].appendChild(div, $( ".form-group" ).last()[0].children[0]  );
 }
 else {
     $( ".form-group" ).last()[0].append(div, $( ".form-group" ).last()[0].children[0]  );
 }
 debugger;
if (window.location.href.indexOf("Login/Register?returnUrl=") > -1){
   
    //$("#EmailTextBox").change(onEmailChange);
     // $("#UserNameTextBox").change(onUsernameChange);

     $("#UserNameTextBox").hide();
    $("#EmailTextBox").hide();

    if (navigator.userAgent.indexOf("Trident/") > -1){
    $("#UserNameTextBox").prop( "readonly", "readonly");
    $("#EmailTextBox").prop( "readonly", "readonly");
    }
    else {
    $("#UserNameTextBox").prop( "readonly", true );
    $("#EmailTextBox").prop( "readonly", true );
    }

    var name = "<label id='lblUsername' class=';'form-control'>"+$("#EmailTextBox").val()+"</label>";
    var email = "<label id='lblEmail' class=';'form-control'>"+$("#EmailTextBox").val()+"</label>";
    $("#EmailTextBox").before(name);
    $("#UserNameTextBox").before(email);
    onEmailChange();

if ($("#ValidationSummary1").lenght > 0){
    if ($("#ValidationSummary1")[0].innerHTML.indexOf("#PasswordTextBox") > -1){
formatPasswordErrorMessage("#ValidationSummary1");
}
}
}

else if (window.location.href.indexOf("Manage/ChangePassword") > -1){
    if ($("#login-validation-summary")[0].innerHTML.indexOf("Password") > -1){
        formatPasswordErrorMessage("#login-validation-summary");
    }
}

else if (window.location.href.indexOf("Login/ResetPassword") > -1){
  if ($(".validation-summary-errors").length > 0){
      if ($(".validation-summary-errors")[0].innerHTML.indexOf("Password") >-1 ){
formatPasswordErrorMessage(".validation-summary-errors");
}
  }
}

}

 });

 function formatPasswordErrorMessage(name){
      $(name)[0].innerHTML = $(name)[0].innerHTML.replace("Passwords must have at least one non letter and non digit character","Passwords must have at least one special character");
        var txt = $(name)[0].innerText.split('.')
        var str = '<ul>';
            for(var i=0;i<txt.length-1;i++){
            str += '<li>'+txt[i]+'</li>';
            }
            str += '</ul>';
            $(name)[0].innerHTML = str;
    }
 
function onEmailChange() {
 $("#UserNameTextBox").val($("#EmailTextBox").val());  
 document.getElementById('lblUsername').innerHTML = $("#EmailTextBox").val();
}

function onUsernameChange() {
 if ($("#UserNameTextBox").val() != $("#EmailTextBox").val()){
      $("#UserNameTextBox").val($("#EmailTextBox").val()); 
alert('Username must match email address.');
$("#UserNameTextBox").hide();
    if (navigator.userAgent.indexOf("Trident/") > -1){
    $("#UserNameTextBox").prop( "readonly", "readonly");
    }
    else {
    $("#UserNameTextBox").prop( "readonly", true );
    }
 }
}

 function findRemainingLoginAttempt(username){

    var url = getLoginAttemptURL();
 var dataRequest = {
        username: username
    };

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
       
               if (data != null){
                var failedCount = data.count;
                console.log(failedCount);
                debugger;
                if (failedCount == "" || failedCount == null){
                   setLoginSummary("Username not found"); 
                }
                else {
                    var countInt = parseInt(failedCount);
                if (countInt > 0 && countInt < 5){
                var remainingCount = 5-countInt;
                var txt = "<ul><li>Invalid sign-in attempt.</li><li>5 failed logins will disable your account for 24 hours.</li><li>You have "+remainingCount+" login attempt(s) remaining.</li></ul>";
                    setLoginSummary(txt);
                }
                }
            }
            else {
                setLoginSummary("Username not found");
            }
        },
        error: function (data, textStatus, xhr) {
alert(textStatus);
        }
    }).done(function() {
       });

 }

 function getLoginAttemptURL(){
      return '{{ settings["FLOW/PortalGetContactLoginFailedCount"]}}';
}

function setLoginSummary(txt){
     $("#loginValidationSummary")[0].innerHTML = txt;
}



