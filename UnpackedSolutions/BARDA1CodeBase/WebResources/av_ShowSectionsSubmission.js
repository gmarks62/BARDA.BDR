// 9.0 conversion
var parentXrmPage = null;
var parentXrmPageContext = null;
var userId = null;


function ShowCorrectDataType(formContext) {

    LoadFormContext(formContext);
 

    if (parentXrmPage.getAttribute("av_responsedatatype") != null) {
        // get value of Response Data Type
        var dataType = parentXrmPage.getAttribute("av_responsedatatype").getText();
        
        switch (dataType) {
            case "Boolean":
                parentXrmPage.getControl("av_response").setVisible(true);
                break;
            case "Numeric Range":
                parentXrmPage.getControl("av_numericrange").setVisible(true);
                break;
            case "Plain Number":
                parentXrmPage.getControl("av_plainnumber").setVisible(true);
                break;
            case "Text":
                parentXrmPage.getControl("av_text").setVisible(true);
                break;
            case "Datetime":
                parentXrmPage.getControl("av_datetimeresponse").setVisible(true);
                break;
            case "Date":
                parentXrmPage.getControl("av_dateresponse").setVisible(true);
                break;
            case "Currency":
                parentXrmPage.getControl("av_currencyresponse").setVisible(true);
                break;
            case "Triple Boolean":
                parentXrmPage.getControl("av_triplebooleanresponse").setVisible(true);
                break;
            case "Acceptability":
                parentXrmPage.getControl("av_acceptabilityresponse").setVisible(true);
                break;
            case "Negotiation":
                parentXrmPage.getControl("avtex_negotiationresponse").setVisible(true);
                break;
        }

    }
    else {
        var alertStrings = { confirmButtonLabel: "No", text: "Field 'Response Data Type' is missing from the form." };
        var alertOptions = { height: 120, width: 260 };
        Xrm.Navigation.openAlertDialog(alertStrings, alertOptions).then(function () { });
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