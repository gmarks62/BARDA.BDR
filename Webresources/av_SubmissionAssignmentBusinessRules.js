// 9.0 conversion
var parentXrmPage = null;
var parentXrmPageContext = null;
var userId = null;
var entitySetName = "";
var entityName = "";
var entityId = "";

function enforceUserSelection(formContext) {
    LoadFormContext(formContext);
    var assignmentType = parentXrmPage.getAttribute("av_assignmenttypeid").getValue();
    if (assignmentType != null) {
        if (assignmentType[0].name == "Unassign") {
            parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("none");
            parentXrmPage.getControl("av_assignedtouserid").setVisible(false);
        } else {
            parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
            parentXrmPage.getControl("av_assignedtouserid").setVisible(true);
        }
        switch (assignmentType[0].name) {
            case "Sub-assignment":
                // set visible
                parentXrmPage.getControl("av_submissionreviewtypeid").setVisible(true);
                parentXrmPage.getAttribute("av_submissionreviewtypeid").setRequiredLevel("required");
                // set filter
                entityName = parentXrmPage.data.entity.getEntityName();
                entityId = removeCurlyBrackets(parentXrmPage.data.entity.getId());
                entitySetName = FetchEntitySetName(entityName);
                var submissionRecord = FetchRecord("av_submission", parentXrmPage.getAttribute("av_submissionid").getValue()[0].id, ["_av_submissiontypeid_value"]);
                var fetchXml = "";
                fetchXml += "<filter type='and'>";
                fetchXml += "<condition attribute='av_submissiontypeid' operator='in'>";
                fetchXml += "<value>{" + submissionRecord["_av_submissiontypeid_value"] + "}</value>";
                fetchXml += "</condition>";
                fetchXml += "</filter>";
                parentXrmPage.getControl("av_submissionreviewtypeid").addPreSearch(function () { parentXrmPage.getControl("av_submissionreviewtypeid").addCustomFilter(fetchXml); });
                // User not needed
                parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("none");
                parentXrmPage.getControl("av_assignedtouserid").setVisible(false);
                // Contact needed
                parentXrmPage.getAttribute("av_contactid").setRequiredLevel("required");
                parentXrmPage.getControl("av_contactid").setVisible(true);
                parentXrmPage.getAttribute("av_assignedtouserid").setValue(null);
                break;
            case "TEP Chair":
            case "Program Officer":
                userId = removeCurlyBrackets(userId);
                var submissionRecord = FetchRecord("av_submission", parentXrmPage.getAttribute("av_submissionid").getValue()[0].id, ["_avtex_programbranchchiefuserid_value"]);
                var branchChief = submissionRecord["_avtex_programbranchchiefuserid_value"];
                if (branchChief != null) {
                    if (branchChief.toLowerCase() == userId.toLowerCase()) {
                        parentXrmPage.ui.clearFormNotification("noChief");
                        // Reviewer needed
                        parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
                        parentXrmPage.getControl("av_assignedtouserid").setVisible(true);
                        // Contact not needed
                        parentXrmPage.getAttribute("av_contactid").setRequiredLevel("none");
                        parentXrmPage.getControl("av_contactid").setVisible(false);
                        parentXrmPage.getAttribute("av_contactid").setValue(null);
                        //
                        parentXrmPage.getControl("av_submissionreviewtypeid").setVisible(false);
                        parentXrmPage.getAttribute("av_submissionreviewtypeid").setRequiredLevel("none");
                    } else {
                        // User not needed
                        parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
                        parentXrmPage.getControl("av_assignedtouserid").setVisible(false);
                        parentXrmPage.getAttribute("av_assignedtouserid").setValue(null);
                        parentXrmPage.ui.setFormNotification("Operation not allowed - Only available to Program Branch Chief", "WARNING", "noChief");
                    }
                }
                else {
                    // No Branch Chief
                    parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
                    parentXrmPage.getControl("av_assignedtouserid").setVisible(false);
                    parentXrmPage.getAttribute("av_assignedtouserid").setValue(null);
                    parentXrmPage.ui.setFormNotification("Operation not allowed - Program Branch Chief not defined on Submission", "WARNING", "noChief");
                }
                break;
            case "SME":
                userId = removeCurlyBrackets(userId);
                var submissionRecord = FetchRecord("av_submission", parentXrmPage.getAttribute("av_submissionid").getValue()[0].id, ["_avtex_programbranchchiefuserid_value", "_avtex_programofficerid_value"]);
                var branchChief = submissionRecord["_avtex_programbranchchiefuserid_value"];
                var programOfficer = submissionRecord["_avtex_programofficerid_value"];
                if (programOfficer != null || branchChief != null) {
                    if ((branchChief != null && branchChief.toLowerCase() == userId.toLowerCase()) || (programOfficer != null && programOfficer.toLowerCase() == userId.toLowerCase())) {
                        parentXrmPage.ui.clearFormNotification("noCostReviewer");
                        // Reviewer needed
                        parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
                        parentXrmPage.getControl("av_assignedtouserid").setVisible(true);
                        // Contact not needed
                        parentXrmPage.getAttribute("av_contactid").setRequiredLevel("none");
                        parentXrmPage.getControl("av_contactid").setVisible(false);
                        parentXrmPage.getAttribute("av_contactid").setValue(null);
                        //
                        parentXrmPage.getControl("av_submissionreviewtypeid").setVisible(false);
                        parentXrmPage.getAttribute("av_submissionreviewtypeid").setRequiredLevel("none");
                    } else {
                        // User not needed
                        parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
                        parentXrmPage.getControl("av_assignedtouserid").setVisible(false);
                        parentXrmPage.getAttribute("av_assignedtouserid").setValue(null);
                        parentXrmPage.ui.setFormNotification("Operation not allowed - Only available to Program Branch Chief or Program Officer", "WARNING", "noSME");
                    }
                }
                else {
                    // No Branch Chief
                    parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
                    parentXrmPage.getControl("av_assignedtouserid").setVisible(false);
                    parentXrmPage.getAttribute("av_assignedtouserid").setValue(null);
                    parentXrmPage.ui.setFormNotification("Operation not allowed - Program Branch Chief/Program Officer not defined on Submission", "WARNING", "noSME");
                }
                break;
            case "TEP Reviewer":
            case "Technical Review Observer":
                userId = removeCurlyBrackets(userId);
                var submissionRecord = FetchRecord("av_submission", parentXrmPage.getAttribute("av_submissionid").getValue()[0].id, ["_avtex_tepuserid_value"]);
                var tepChair = submissionRecord["_avtex_tepuserid_value"];
                if (tepChair != null) {
                    if (tepChair.toLowerCase() == userId.toLowerCase()) {
                        parentXrmPage.ui.clearFormNotification("noTep");
                        // Reviewer needed
                        parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
                        parentXrmPage.getControl("av_assignedtouserid").setVisible(true);
                        // Contact not needed
                        parentXrmPage.getAttribute("av_contactid").setRequiredLevel("none");
                        parentXrmPage.getControl("av_contactid").setVisible(false);
                        parentXrmPage.getAttribute("av_contactid").setValue(null);
                        //
                        parentXrmPage.getControl("av_submissionreviewtypeid").setVisible(false);
                        parentXrmPage.getAttribute("av_submissionreviewtypeid").setRequiredLevel("none");
                    } else {
                        // User not needed
                        parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
                        parentXrmPage.getControl("av_assignedtouserid").setVisible(false);
                        parentXrmPage.getAttribute("av_assignedtouserid").setValue(null);
                        parentXrmPage.ui.setFormNotification("Operation not allowed - Only available to TEP Chair", "WARNING", "noTep");
                    }
                }
                else {
                    // No Branch Chief
                    parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
                    parentXrmPage.getControl("av_assignedtouserid").setVisible(false);
                    parentXrmPage.getAttribute("av_assignedtouserid").setValue(null);
                    parentXrmPage.ui.setFormNotification("Operation not allowed - TEP Chair not defined on Submission", "WARNING", "noTep");
                }
                break;
            case "Contracting Officer":
            case "Cost Reviewer":
                userId = removeCurlyBrackets(userId);
                var submissionRecord = FetchRecord("av_submission", parentXrmPage.getAttribute("av_submissionid").getValue()[0].id, ["_avtex_contractingbranchchiefuserid_value"]);
                var branchChief = submissionRecord["_avtex_contractingbranchchiefuserid_value"];
                if (branchChief != null) {
                    if (branchChief.toLowerCase() == userId.toLowerCase()) {
                        parentXrmPage.ui.clearFormNotification("noCChief");
                        // Reviewer needed
                        parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
                        parentXrmPage.getControl("av_assignedtouserid").setVisible(true);
                        // Contact not needed
                        parentXrmPage.getAttribute("av_contactid").setRequiredLevel("none");
                        parentXrmPage.getControl("av_contactid").setVisible(false);
                        parentXrmPage.getAttribute("av_contactid").setValue(null);
                        //
                        parentXrmPage.getControl("av_submissionreviewtypeid").setVisible(false);
                        parentXrmPage.getAttribute("av_submissionreviewtypeid").setRequiredLevel("none");
                    } else {
                        // User not needed
                        parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
                        parentXrmPage.getControl("av_assignedtouserid").setVisible(false);
                        parentXrmPage.getAttribute("av_assignedtouserid").setValue(null);
                        parentXrmPage.ui.setFormNotification("Operation not allowed - Only available to Contracting Branch Chief", "WARNING", "noCChief");
                    }
                }
                else {
                    // No Branch Chief
                    parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
                    parentXrmPage.getControl("av_assignedtouserid").setVisible(false);
                    parentXrmPage.getAttribute("av_assignedtouserid").setValue(null);
                    parentXrmPage.ui.setFormNotification("Operation not allowed - Contracting Branch Chief not defined on Submission", "WARNING", "noCChief");
                }
                break;
            case "Sub-Cost Reviewer":
                userId = removeCurlyBrackets(userId);
                var submissionRecord = FetchRecord("av_submission", parentXrmPage.getAttribute("av_submissionid").getValue()[0].id, ["_avtex_costreviewer_value", "_avtex_programbranchchiefuserid_value", "_avtex_tepuserid_value"]);
                var costReviewer = submissionRecord["_avtex_costreviewer_value"];
                var branchChief = submissionRecord["_avtex_programbranchchiefuserid_value"];
                // 1977 Expand users allowed to assigole to TEP Chair (avtex_tepuserid)
                var tepChairUser = submissionRecord["_avtex_tepuserid_value"];
                //
                if (costReviewer != null || branchChief != null || tepChairUser != null) {
                    if ((costReviewer != null && costReviewer.toLowerCase() == userId.toLowerCase()) ||
                        (branchChief != null && branchChief.toLowerCase() == userId.toLowerCase()) ||
                        (tepChairUser != null && tepChairUser.toLowerCase() == userId.toLowerCase())
                    ) {
                        parentXrmPage.ui.clearFormNotification("noCostReviewer");
                        // Reviewer needed
                        parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
                        parentXrmPage.getControl("av_assignedtouserid").setVisible(true);
                        // Contact not needed
                        parentXrmPage.getAttribute("av_contactid").setRequiredLevel("none");
                        parentXrmPage.getControl("av_contactid").setVisible(false);
                        parentXrmPage.getAttribute("av_contactid").setValue(null);
                        //
                        parentXrmPage.getControl("av_submissionreviewtypeid").setVisible(false);
                        parentXrmPage.getAttribute("av_submissionreviewtypeid").setRequiredLevel("none");
                    } else {
                        // User not needed
                        parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
                        parentXrmPage.getControl("av_assignedtouserid").setVisible(false);
                        parentXrmPage.getAttribute("av_assignedtouserid").setValue(null);
                        parentXrmPage.ui.setFormNotification("Operation not allowed - Only available to Cost Reviewer, Program Branch Chief or TEP Chair", "WARNING", "noCostReviewer");
                    }
                }
                else {
                    // No Branch Chief - Cost Reviewer - TEP Chair
                    parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
                    parentXrmPage.getControl("av_assignedtouserid").setVisible(false);
                    parentXrmPage.getAttribute("av_assignedtouserid").setValue(null);
                    parentXrmPage.ui.setFormNotification("Operation not allowed - Cost Reviewer/Program Branch Chief/TEP Chair not defined on Submission", "WARNING", "noCostReviewer");
                }
                break;
            case "Contract Specialist":
                userId = removeCurlyBrackets(userId);
                var submissionRecord = FetchRecord("av_submission", parentXrmPage.getAttribute("av_submissionid").getValue()[0].id, ["_avtex_contractingbranchchiefuserid_value", "_avtex_contractingofficeruserid_value"]);
                var contractingbranch = submissionRecord["_avtex_contractingbranchchiefuserid_value"];
                var contractingofficer = submissionRecord["_avtex_contractingofficeruserid_value"];

                //
                if (contractingbranch != null || contractingofficer != null) {
                    if ((contractingbranch != null && contractingbranch.toLowerCase() == userId.toLowerCase()) ||
                        (contractingofficer != null && contractingofficer.toLowerCase() == userId.toLowerCase())
                    ) {
                        parentXrmPage.ui.clearFormNotification("noBrancOrOfficer");
                        // Reviewer needed
                        parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
                        parentXrmPage.getControl("av_assignedtouserid").setVisible(true);
                        // Contact not needed
                        parentXrmPage.getAttribute("av_contactid").setRequiredLevel("none");
                        parentXrmPage.getControl("av_contactid").setVisible(false);
                        parentXrmPage.getAttribute("av_contactid").setValue(null);
                        //
                        parentXrmPage.getControl("av_submissionreviewtypeid").setVisible(false);
                        parentXrmPage.getAttribute("av_submissionreviewtypeid").setRequiredLevel("none");
                    } else {
                        // User not needed
                        parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
                        parentXrmPage.getControl("av_assignedtouserid").setVisible(false);
                        parentXrmPage.getAttribute("av_assignedtouserid").setValue(null);
                        parentXrmPage.ui.setFormNotification("Operation not allowed - Only available to Contracting Branch Chief or Contracting Officer", "WARNING", "noBrancOrOfficer");
                    }
                }
                else {
                    // No Contracting Branch Chief or Contracting Office
                    parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
                    parentXrmPage.getControl("av_assignedtouserid").setVisible(false);
                    parentXrmPage.getAttribute("av_assignedtouserid").setValue(null);
                    parentXrmPage.ui.setFormNotification("Operation not allowed - Contracting Branch Chief or Contracting Office not defined on Submission", "WARNING", "noBrancOrOfficer");
                }
                break;
            default:
                parentXrmPage.getControl("av_submissionreviewtypeid").setVisible(false);
                parentXrmPage.getAttribute("av_submissionreviewtypeid").setRequiredLevel("none");
                // Contact not needed
                parentXrmPage.getAttribute("av_contactid").setRequiredLevel("none");
                parentXrmPage.getControl("av_contactid").setVisible(false);
                break;
        }
    }
}

function FetchRecord(entityName, entityId, fieldArray) {
    var selectFilter = "";
    if (fieldArray != null && fieldArray.length > 0) {
        for (var i = 0; i < fieldArray.length; i++) {
            selectFilter += fieldArray[i] + ",";
        }
        selectFilter = "?$select=" + selectFilter.substring(0, selectFilter.length - 1);
    }
    var fetchedRecord = null;
    var req = new XMLHttpRequest();
    req.open("GET", getClientUrl() + "/api/data/v9.1/" + FetchEntitySetName(entityName) + "(" + removeCurlyBrackets(entityId) + ")" + selectFilter, false);
    req.setRequestHeader("OData-MaxVersion", "4.0");
    req.setRequestHeader("OData-Version", "4.0");
    req.setRequestHeader("Accept", "application/json");
    req.setRequestHeader("Content-Type", "application/json; charset=utf-8");
    req.setRequestHeader("Prefer", "odata.include-annotations=\"OData.Community.Display.V1.FormattedValue\"");
    req.onreadystatechange = function () {
        if (this.readyState === 4) {
            req.onreadystatechange = null;
            if (this.status === 200) {
                fetchedRecord = JSON.parse(this.response);
            }
            else {
                console.log(this.statusText);
            }
        }
    };
    req.send();
    return fetchedRecord;
}

function FetchEntitySetName(entityName) {
    var req = new XMLHttpRequest();
    req.open("GET", getClientUrl() + "/api/data/v9.1/EntityDefinitions(LogicalName='" + entityName + "')?$select=EntitySetName", false);
    req.setRequestHeader("OData-MaxVersion", "4.0");
    req.setRequestHeader("OData-Version", "4.0");
    req.setRequestHeader("Accept", "application/json");
    req.setRequestHeader("Content-Type", "application/json; charset=utf-8");
    req.setRequestHeader("Prefer", "odata.include-annotations=\"OData.Community.Display.V1.FormattedValue\"");
    req.onreadystatechange = function () {
        if (this.readyState === 4) {
            req.onreadystatechange = null;
            if (this.status === 200) {
                var result = JSON.parse(this.response);
                entitySetName = result["EntitySetName"];
            }
            else {
                console.log(this.statusText);
            }
        }
    };
    req.send();
    return entitySetName;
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
