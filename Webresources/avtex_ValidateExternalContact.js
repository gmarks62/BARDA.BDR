var parentXrmPage = null;
var parentXrmPageContext = null;
var userId = null;
var entitySetName = "";
var entityName = "";
var entityId = "";

function ValidateExtension(formContext) {
    LoadFormContext(formContext);
    var parentUrl = window.parent.location;
    var parentEntityName = getParameterByName("etn", parentUrl);
    if (parentEntityName == "av_submission") {
        // Technically the immediate parent is SubmissionAssignment, however, it's not a real window but a dialog so it defaults to Submission
        var emailValue = parentXrmPage.getAttribute("emailaddress1").getValue();
        emailValue = emailValue.toUpperCase();
        var emailExtension = emailValue.substring(emailValue.length - 4);
        if (emailExtension != ".GOV" && emailExtension != ".MIL") {
            // Invalid extension - Stop Save
            alert("ERROR: Only a contact with an email address ending in '.gov' or '.mil' can be assigned as an external reviewer.");
            var saveType = null;
            if (formContext.getEventArgs() != null) {
                saveType = formContext.getEventArgs().getSaveMode();
                if (saveType == 1 || saveType == 2 || saveType == 59 || saveType == 70) {
                    // Save - Save_Close - Save_New - AutoSave
                    formContext.getEventArgs().preventDefault();
                }
            }
        }
    }
}

function filterOrganization(formContext) {
    LoadFormContext(formContext);
    var fetchXml = "<fetch version=\"1.0\" output-format=\"xml-platform\" mapping=\"logical\" distinct=\"false\">" +
	"  <entity name=\"account\">" +
	"    <attribute name=\"name\" />" +
	"    <order attribute=\"name\" descending=\"false\" />" +
	"    <filter type=\"and\">" +
	"      <filter type=\"or\">" +
	"        <condition attribute=\"name\" operator=\"eq\" value=\"DOD/Other\" />" +
	"        <condition attribute=\"name\" operator=\"eq\" value=\"Other USG\" />" +
	"        <condition attribute=\"name\" operator=\"eq\" value=\"DOD/DARPA\" />" +
	"        <condition attribute=\"name\" operator=\"eq\" value=\"DOD/DHA\" />" +
	"        <condition attribute=\"name\" operator=\"eq\" value=\"DOD/DTRA\" />" +
	"        <condition attribute=\"name\" operator=\"eq\" value=\"DOD/JPEO-CBRND\" />" +
	"        <condition attribute=\"name\" operator=\"eq\" value=\"HHS/APRA-H\" />" +
	"        <condition attribute=\"name\" operator=\"eq\" value=\"HHS/ASPR\" />" +
	"        <condition attribute=\"name\" operator=\"eq\" value=\"HHS/CDC\" />" +
	"        <condition attribute=\"name\" operator=\"eq\" value=\"HHS/FDA\" />" +
	"        <condition attribute=\"name\" operator=\"eq\" value=\"HHS/NIH\" />" +
	"        <condition attribute=\"name\" operator=\"eq\" value=\"HHS/OS\" />" +
	"        <condition attribute=\"name\" operator=\"eq\" value=\"HHS/Other\" />" +
	"        <condition attribute=\"name\" operator=\"eq\" value=\"USDA\" />" +
	"      </filter>" +
	"    </filter>" +
	"  </entity>" +
	"</fetch>";
    parentXrmPage.getControl("parentcustomerid").addPreSearch(function () { parentXrmPage.getControl("parentcustomerid").addCustomFilter(fetchXml); });
// 9020 Hide field Is Contract Partner
    parentXrmPage.getControl("avtex_iscontractpartner").setVisible(false);
}

function getParameterByName(name, url) {
    name = name.replace(/[\[\]]/g, '\\$&');
    var regex = new RegExp('[?&]' + name + '(=([^&#]*)|&|#|$)');
    // If Regex succesds it will return an array
    var results = regex.exec(url);
    if (!results) {
        return null;
    }

    if (!results[2]) {
        return '';
    }
    var decodedValue = decodeURIComponent(results[2].replace(/\+/g, ' '));
    return decodedValue;
}

function removeCurlyBrackets(stringToClean) {
    if (stringToClean != null && stringToClean != "") {
        return stringToClean.replace("{", "").replace("}", "");
    }
}

function getClientUrl() {
    //Get the organization URL
    return parentXrmPageContext.getClientUrl();
}

function LoadFormContext(formContext) {
    if (parentXrmPage == null) {
        // For 9.0 and webresources
        if (typeof formContext != "undefined") {
            if (typeof formContext.getFormContext != "undefined") {
                parentXrmPage = formContext.getFormContext();
            } else {
                parentXrmPage = formContext;
            }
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
