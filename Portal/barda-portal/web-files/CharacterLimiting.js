function LimitFileInputCharacters(){
    if($("input[name='file']").length > 0)
    {
<<<<<<< HEAD
        var invalidCharacters = ["~", "\"", "#", "%", "&", "*", ":", "<", ">", "?", "/", "\\", "{" ,"|", "}", ","]
=======
        var invalidCharacters = ["(", ")", "!", "@", "\"", "#", "%", "*", ":",  ";", "?", "<", ">", "/", "\\", "|", "$", "+", "[", "]", "'", "=", ",", "&", "^", "~", "{" , "}", "`"]
>>>>>>> 198546576b577c510e5687e7f0ec11d07d5d4b43
        var nomorethanoneinvalidCharacters = ["."];
        $(".margin-addfile > .col-sm-9").prepend("<div><b>WARNING:</b> File names may not include periods or the following special characters " + invalidCharacters.join(' ') + "</div>");
        

        setInterval(() => {
            if($("input[name='file']")[0].files.length > 0)
            {
                var showError = false;
                Array.from($("input[name='file']")[0].files).forEach(file => { 
                    if (invalidCharacters.some(v => file.name.includes(v))) {
                        showError = true;
                    }
                    if (nomorethanoneinvalidCharacters.some(
                        v => ( file.name.match(new RegExp(`\\${v}`, 'g'))||[]).length > 1)) {
                        showError = true;
                    }
                })

                if(showError)
                {
                    if($("#invaidFileCharacterErrors").length == 0)
                    {
                        $(".margin-addfile > .col-sm-9").append("<div id='invaidFileCharacterErrors' style='color:red'>Invalid characters included in the filename!</div>");
                        
                    }
                    $(".addfiles-button, button[title='Add files']").attr("disabled", "disabled");
                }
                else{
                    $("#invaidFileCharacterErrors").remove();
                    $(".addfiles-button, button[title='Add files']").removeAttr("disabled");
                }
            }
            else
            {
                $(".addfiles-button, button[title='Add files']").attr("disabled", "disabled");
                $("#invaidFileCharacterErrors").remove();
            }
                
        }, 500);
    }
}

function LimitFolderInputCharacters(){
    if($("#FolderName").length > 0)
    {
        

<<<<<<< HEAD
        var invalidCharacters = ["~", "\"", "#", "%", "&", "*", ":", "<", ">", "?", "/", "\\", "{" ,"|", "}", ".", ","]
        $("#FolderName").parent().prepend("<div>Please ensure folder name does not include any of the following invalid characters (" + invalidCharacters.join(' ') + ")</div>");
=======
        var invalidCharacters = ["(", ")", "!", "@", "\"", "#", "%", "*", ":",  ";", "?", "<", ">", "/", "\\", "|", "$", "+", "[", "]", "'", "=", ",", "&", "^", "~", "{" , "}", "`", "."]
        $("#FolderName").parent().prepend("<div><div><b>WARNING:</b> Folder names may not include periods or the following special characters " + invalidCharacters.join(' ') + "</div>");
>>>>>>> 198546576b577c510e5687e7f0ec11d07d5d4b43
        var showError = false;

        $("#FolderName").keyup(function(){
            var showError = false;

            if (invalidCharacters.some(v => $(this).val().includes(v))) {
                showError = true;
            }

            if(showError)
                {
                    if($("#invaidFolderCharacterErrors").length == 0)
                    {
                        $("#FolderName").parent().append("<div id='invaidFolderCharacterErrors' style='color:red'>Invalid characters included in the folder name!</div>");
						
                        
                    }
                    setTimeout(function(){
							$("button[title='Create folder']").attr("disabled", "disabled");
						}, 500)
                }
                else{
                    $("#invaidFolderCharacterErrors").remove();
                    $("button[title='Create folder']").removeAttr("disabled");
                }
        })
    }
}

$(document).ready(function () {
    //Limit Files and Folder Characters
    LimitFileInputCharacters();
    LimitFolderInputCharacters();
})