function LimitFileInputCharacters(){
    if($("input[name='file']").length > 0)
    {
        var invalidCharacters = ["(", ")", "!", "@", "\"", "#", "%", "*", ":",  ";", "?", "<", ">", "/", "\\", "|", "$", "+", "[", "]", "'", "=", ",", "&", "^", "~", "{" , "}", "`"]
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
        

        var invalidCharacters = ["(", ")", "!", "@", "\"", "#", "%", "*", ":",  ";", "?", "<", ">", "/", "\\", "|", "$", "+", "[", "]", "'", "=", ",", "&", "^", "~", "{" , "}", "`", "."]
        $("#FolderName").parent().prepend("<div><div><b>WARNING:</b> Folder names may not include periods or the following special characters " + invalidCharacters.join(' ') + "</div>");
        var showError = false;

        $("#FolderName").keyup(function(){
            var showError = false;

            //If invalid character is included
            if (invalidCharacters.some(v => $(this).val().includes(v))) {
                showError = true;
            }

            //If ends with space
            if($(this).val().endsWith(' '))
            {
                showError = true;
            }

            if(showError)
                {
                    if($("#invaidFolderCharacterErrors").length == 0 && $(this).val() != "")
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

function limitTitleField(event) {
    // Get the current value of the textbox
    let input = event.target.value;

    // Remove double spaces
    input = input.replace(/\s{2,}/g, ' ');

    // Limit to 90 characters
    if (input.length > 90) {
        input = input.substring(0, 90);
    }

    // Update the textbox value
    event.target.value = input;
}

$(document).ready(function () {
    //Limit Files and Folder Characters
    LimitFileInputCharacters();
    LimitFolderInputCharacters();

    if($("#avtex_name").length > 0)
    {
        $("#avtex_name").on("input", limitTitleField);
        $("#avtex_name").on("focusout", function(event){
            let input = event.target.value;

            // Trim trailing spaces
            input = input.trim();

            // Update the textbox value
            event.target.value = input;
        });
    }
})