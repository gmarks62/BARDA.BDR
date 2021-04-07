// 9.0 conversion
var parentXrmPage = null;
var parentXrmPageContext = null;
var userId = null;

function ShowRangeLimits(formContext) {
    LoadFormContext(formContext);

    if (parentXrmPage.getAttribute("av_responsedatatype") != null) {
        // get value of Response Data Type
        var dataType = parentXrmPage.getAttribute("av_responsedatatype").getText();
        if (dataType == "Numeric Range") {
            parentXrmPage.getControl("av_rangeminimum").setVisible(true);
            parentXrmPage.getControl("av_rangemaximum").setVisible(true);
            parentXrmPage.getAttribute("av_rangeminimum").setRequiredLevel("required");
            parentXrmPage.getAttribute("av_rangemaximum").setRequiredLevel("required");
        } else {
            parentXrmPage.getControl("av_rangeminimum").setVisible(false);
            parentXrmPage.getControl("av_rangemaximum").setVisible(false);
            parentXrmPage.getAttribute("av_rangeminimum").setRequiredLevel("none");
            parentXrmPage.getAttribute("av_rangemaximum").setRequiredLevel("none");
        }
    }
    else {
        var alertStrings = { confirmButtonLabel: "No", text: "Field 'Response Data Type' is missing from the form." };
        var alertOptions = { height: 120, width: 260 };
        Xrm.Navigation.openAlertDialog(alertStrings, alertOptions).then(function () { });
    }

}

function ValidateRange(formContext) {
    LoadFormContext(formContext);
    var minimum = parentXrmPage.getAttribute("av_rangeminimum").getValue();
    var maximum = parentXrmPage.getAttribute("av_rangemaximum").getValue();
    if (minimum != null && maximum != null) {
        if (minimum > maximum) {
            parentXrmPage.ui.setFormNotification("Minimum limit in range cannot exceed maximum", "WARNING", "RangeWarning");
            // Prevent save if attempted
            if (formContext.getEventArgs() != null) {
                var saveType = formContext.getEventArgs().getSaveMode();
                if (saveType == 1 || saveType == 2 || saveType == 59 || saveType == 70) {
                    // Save - Save_Close - Save_New - AutoSave
                    formContext.getEventArgs().preventDefault();
                }
            }
        }
        else {
            parentXrmPage.ui.clearFormNotification("RangeWarning");
        }
    }
}


function LoadFormContext(formContext) {
    if (parentXrmPage == null) {
        // For 9.0 and webresources
        if (typeof formContext != "undefined") {
            parentXrmPage = formContext.getFormContext();
        } else if (typeof parent.Xrm != "undefined") {
            parentXrmPage = parent.Xrm.Page;
        } else {
            parentXrmPage = window.top.opener.Xrm.Page;
        }
        if (typeof parent.Xrm != "undefined" &&
                    typeof parent.Xrm.Utility != "undefined" &&
                    typeof parent.Xrm.Utility.getGlobalContext != "undefined") {
            // 9.0 +
            parentXrmPageContext = parent.Xrm.Utility.getGlobalContext();
            userId = parentXrmPageContext.userSettings.userId;
        } else if (parentXrmPage.context) {
            //pre 9.0
            parentXrmPageContext = parentXrmPage.context;
            userId = parentXrmPageContext.getUserId();
        }
    }
}