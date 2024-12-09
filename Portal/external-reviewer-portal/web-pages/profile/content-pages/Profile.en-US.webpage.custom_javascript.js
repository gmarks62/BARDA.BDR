$(document).ready(function(){
    $("#avtex_uscitizenship").closest("td").hide();
    $("#avtex_contacttype_name").closest("td").hide();
    $("#jobtitle").closest("td").hide();
    $("#ProfileFormView").parents('fieldset').hide();
    //$("#emailaddress1").attr('disabled', 'disabled')

    var resetUrl = "{{ settings['Authentication/OpenIdConnect/b2c/PasswordResetUrl'] }}"
    var html = $('<div class="panel panel-default nav-profile"><div class="panel-heading" style="padding-bottom:5px;padding-left:2px;"><div class="panel-title"><span>Security</span></div></div><div class="list-group nav-profile"><a class="list-group-item " href="' + resetUrl + '" title="Change Password"> <span>Change Password</span></a></div></div>')
    $(".profile-info").parent().append(html);
})