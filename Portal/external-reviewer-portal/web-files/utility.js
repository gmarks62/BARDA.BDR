function getUrlParameter(sParam) {
    var sPageURL = window.location.search.substring(1),
        sURLVariables = sPageURL.split('&'),
        sParameterName,
        i;

    for (i = 0; i < sURLVariables.length; i++) {
        sParameterName = sURLVariables[i].split('=');

        if (sParameterName[0] === sParam) {
            return sParameterName[1] === undefined ? true : decodeURIComponent(sParameterName[1]);
        }
    }
}

function uuidv4_underscore() {
    return 'xxxxxxxx_xxxx_4xxx_yxxx_xxxxxxxxxxxx'
        .replace(/[xy]/g, function (c) {
            const r = Math.random() * 16 | 0,
                v = c == 'x' ? r : (r & 0x3 | 0x8);
            return v.toString(16);
        });
}

function getTodayDate(format) {
    var today = new Date();
    var dd = today.getDate();
    var mm = today.getMonth() + 1;
    var yyyy = today.getFullYear();
    if (format == "mdy") {
        return today.toLocaleDateString();
    }
    else {
        return today.toString("yyyy-MM-dd") + 'T12:00:00.0000000Z';
    }
}

function monthDiff(d1, d2) {
    var months;
    months = (d2.getFullYear() - d1.getFullYear()) * 12;
    months -= d1.getMonth();
    months += d2.getMonth();
    return months <= 0 ? 0 : months;
}

function containCharacters(name) {
    var pattern = /[.~"#%&\*:<>\?\/\\{|}!$^'\]\[]/
    if (name.match(pattern)) {
        return true;
    }
    else {
        return false;
    }
}

function makeRequired(fieldName) {
    try {
        if ($("#" + fieldName) != undefined && $("#" + fieldName).length > 0) {
            $("#" + fieldName).prop("required", true);
            /*  $("#" + fieldName)
                .closest(".control")
                .prev()
                .addClass("required");*/
            var label = $("#" + fieldName + "_label").html();
            label = label.replace("*", "");
            // Create new validator
            var Requiredvalidator = document.createElement("span");
            Requiredvalidator.style.display = "none";
            Requiredvalidator.id = "RequiredFieldValidator" + fieldName;// + "Validator";
            Requiredvalidator.controltovalidate = fieldName;

            Requiredvalidator.errormessage = "<a href='#" +
                fieldName +
                "_label'>" + label +
                " is a required field.</a>";


            Requiredvalidator.initialvalue = "";
            Requiredvalidator.evaluationfunction = function () {
                var value = $("#" + fieldName).val();
                if ($("input[id^='" + fieldName + "']").attr("type") == "radio") {
                    if ($("input[id^='" + fieldName + "']:checked").length == 0) {
                        $("#" + fieldName + "_label").addClass("required-error");
                        return false;
                    } else {
                        $("#" + fieldName + "_label").removeClass("required-error");
                        return true;
                    }
                }
                else {
                    if (value == null || value == "") {
                        $("#" + fieldName + "_label").addClass("required-error");
                        return false;
                    } else {
                        $("#" + fieldName + "_label").removeClass("required-error");
                        return true;
                    }
                }
            };

            $("#" + fieldName)
                .closest(".control")
                .prev()
                .addClass("required");

            //Add the new validator to the page validators array:
            if(Page_Validators.filter((validator) => validator.id == "RequiredFieldValidator" + fieldName).length == 0)
                Page_Validators.push(Requiredvalidator);
        }
    } catch (error) {
        errorHandler(error);
    }
}

function makeNotRequired(fieldName) {
    try {
        if ($("#" + fieldName) != undefined && $("#" + fieldName).length > 0) {
            /* $("#" + fieldName)
               .closest(".control")
               .prev()
               .removeClass("required");*/
            $("#" + fieldName + "_label").removeClass("required-error");
            $("#" + fieldName).prop("required", false);

            for (i = 0; i < Page_Validators.length; i++) {
                if (Page_Validators[i].id == "RequiredFieldValidator" + fieldName) {
                    Page_Validators.splice(i, 1);
                }
            }

            $("#" + fieldName)
                .closest(".control")
                .prev()
                .removeClass("required");
        }
    } catch (error) {
        console.error(error);
    }
}

