// 9.0 conversion
var parentXrmPage = null;
var parentXrmPageContext = null;
var userId = null;
var entitySetName = "";
var entityName = "";
var entityId = "";
// 2119 - formContext.getEventArgs().preventDefault();
var canSave = true;
// 2508
var assignmentTypeId = null;
var submissionId = null;
var assignmentTypeName = "";

function enforceUserSelection(formContext) {
    LoadFormContext(formContext);
    debugger;
    var assignmentType = parentXrmPage.getAttribute("av_assignmenttypeid").getValue();
    if (assignmentType != null) {
        assignmentTypeId = assignmentType[0].id;// 2508
        submissionId = parentXrmPage.getAttribute("av_submissionid").getValue()[0].id; // 2508
        if (assignmentType[0].name == "Unassign") {
            parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("none");
            parentXrmPage.getControl("av_assignedtouserid").setVisible(false);
        } else {
            parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
            parentXrmPage.getControl("av_assignedtouserid").setVisible(true);
        }
        assignmentTypeName = assignmentType[0].name;
        switch (assignmentTypeName) {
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
                        parentXrmPage.ui.setFormNotification("Operation not allowed - Only available to Program Branch Chief/Designee", "WARNING", "noChief");
                        // 2119
                        canSave = false;
                    }
                }
                else {
                    // No Branch Chief
                    parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
                    parentXrmPage.getControl("av_assignedtouserid").setVisible(false);
                    parentXrmPage.getAttribute("av_assignedtouserid").setValue(null);
                    parentXrmPage.ui.setFormNotification("Operation not allowed - Program Branch Chief/Designee not defined on Submission", "WARNING", "noChief");
                    // 2119
                    canSave = false;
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
                        parentXrmPage.ui.setFormNotification("Operation not allowed - Only available to Program Branch Chief/Designee or Program Officer", "WARNING", "noSME");
                        // 2119
                        canSave = false;
                    }
                }
                else {
                    // No Branch Chief
                    parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
                    parentXrmPage.getControl("av_assignedtouserid").setVisible(false);
                    parentXrmPage.getAttribute("av_assignedtouserid").setValue(null);
                    parentXrmPage.ui.setFormNotification("Operation not allowed - Program Branch Chief/Designee or Program Officer not defined on Submission", "WARNING", "noSME");
                    // 2119
                    canSave = false;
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
                        // 2119
                        canSave = false;
                    }
                }
                else {
                    // No Branch Chief
                    parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
                    parentXrmPage.getControl("av_assignedtouserid").setVisible(false);
                    parentXrmPage.getAttribute("av_assignedtouserid").setValue(null);
                    parentXrmPage.ui.setFormNotification("Operation not allowed - TEP Chair not defined on Submission", "WARNING", "noTep");
                    // 2119
                    canSave = false;
                }
                break;
            case "Contracting Officer":
                userId = removeCurlyBrackets(userId);
                var submissionRecord = FetchRecord("av_submission", parentXrmPage.getAttribute("av_submissionid").getValue()[0].id, ["_avtex_contractingbranchchiefuserid_value"]);
                var branchChief = submissionRecord["_avtex_contractingbranchchiefuserid_value"];
                 // 3350
                 var isDContractingOfficer = false;
                 var associatedTeams = FetchUserTeamMembership(userId);
                 var contractingOfficerTeam = FetchRecordsWithFilter("team", "filter=name eq 'DRIVe - Contracting Officer'", ["teamid"]);
                 if (contractingOfficerTeam.length > 0) {
                     var memberIfPopulated = [];
                     memberIfPopulated = associatedTeams.filter(function (value) { return value == contractingOfficerTeam[0]["teamid"]; });
                     if (memberIfPopulated.length > 0) {
                        isDContractingOfficer = true;
                     }
 
                 }
                 // end 3350
                if (branchChief != null || isDContractingOfficer) {
                    if (isDContractingOfficer || (branchChief.toLowerCase() == userId.toLowerCase())) {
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
                        parentXrmPage.ui.setFormNotification("Operation not allowed - Only available to Contracting Branch Chief or members of team 'DRIVe - Contracting Officer'", "WARNING", "noCChief");
                        // 2119
                        canSave = false;
                    }
                }
                else {
                    // No Branch Chief
                    parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
                    parentXrmPage.getControl("av_assignedtouserid").setVisible(false);
                    parentXrmPage.getAttribute("av_assignedtouserid").setValue(null);
                    parentXrmPage.ui.setFormNotification("Operation not allowed - Contracting Branch Chief not defined on Submission or not a member of team 'DRIVe - Contracting Officer'", "WARNING", "noCChief");
                    // 2119
                    canSave = false;
                }
                break;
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
                        // 2119
                        canSave = false;
                    }
                }
                else {
                    // No Branch Chief
                    parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
                    parentXrmPage.getControl("av_assignedtouserid").setVisible(false);
                    parentXrmPage.getAttribute("av_assignedtouserid").setValue(null);
                    parentXrmPage.ui.setFormNotification("Operation not allowed - Contracting Branch Chief not defined on Submission", "WARNING", "noCChief");
                    // 2119
                    canSave = false;
                }
                break;
            case "Sub-Cost Reviewer":
                userId = removeCurlyBrackets(userId);
                var submissionRecord = FetchRecord("av_submission", parentXrmPage.getAttribute("av_submissionid").getValue()[0].id, ["_avtex_costreviewer_value",
                    "_avtex_programbranchchiefuserid_value", "_avtex_tepuserid_value", "_avtex_contractingofficeruserid_value"]);
                var costReviewer = submissionRecord["_avtex_costreviewer_value"];
                var branchChief = submissionRecord["_avtex_programbranchchiefuserid_value"];
                // 1977 Expand users allowed to assigole to TEP Chair (avtex_tepuserid)
                var tepChairUser = submissionRecord["_avtex_tepuserid_value"];
                // 2119 Contracting Officer
                var contractingOfficer = submissionRecord["_avtex_contractingofficeruserid_value"];
                // 2033 Contract Specialist
                var contractSpecialist = null;
                var specialistRecord = FetchRecordsWithFilter("av_assignmenttype", "filter=av_name eq 'Contract Specialist'",["av_assignmenttypeid"]);
                if (specialistRecord.length > 0) {
                    var specialistId = specialistRecord[0]["av_assignmenttypeid"];
                    var assignedSpecialistRecord = FetchRecordsWithFilter("av_workflowstepassignment",
                        "filter=_av_submissionid_value eq '" + parentXrmPage.getAttribute("av_submissionid").getValue()[0].id + "' and _av_assignedtouserid_value eq '" + userId.toLowerCase() + "' and _av_assignmenttypeid_value eq '" + specialistId + "'",
                        ["av_workflowstepassignmentid"]);
                    if (assignedSpecialistRecord.length > 0) {
                        contractSpecialist = userId.toLowerCase();
                    }
                }
                //
                if (costReviewer != null || branchChief != null || tepChairUser != null || contractingOfficer != null || contractSpecialist!= null) {
                    if ((costReviewer != null && costReviewer.toLowerCase() == userId.toLowerCase()) ||
                        (branchChief != null && branchChief.toLowerCase() == userId.toLowerCase()) ||
                        (contractingOfficer != null && contractingOfficer.toLowerCase() == userId.toLowerCase()) ||
                        (contractSpecialist != null && contractSpecialist.toLowerCase() == userId.toLowerCase()) ||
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
                        parentXrmPage.ui.setFormNotification("Operation not allowed - Only available to Contracting Officer, Contract Specialist, Cost Reviewer, Program Branch Chief or TEP Chair", "WARNING", "noCostReviewer");
                        // 2119
                        canSave = false;
                    }
                }
                else {
                    // No Branch Chief - Cost Reviewer - TEP Chair
                    parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
                    parentXrmPage.getControl("av_assignedtouserid").setVisible(false);
                    parentXrmPage.getAttribute("av_assignedtouserid").setValue(null);
                    parentXrmPage.ui.setFormNotification("Operation not allowed - Cost Reviewer or Program Branch Chief/Designee or TEP Chair not defined on Submission", "WARNING", "noCostReviewer");
                    // 2119
                    canSave = false;
                }
                break;
            case "Contract Specialist":
                userId = removeCurlyBrackets(userId);
                var submissionRecord = FetchRecord("av_submission", parentXrmPage.getAttribute("av_submissionid").getValue()[0].id, ["_avtex_contractingbranchchiefuserid_value", "_avtex_contractingofficeruserid_value"]);
                var contractingbranch = submissionRecord["_avtex_contractingbranchchiefuserid_value"];
                var contractingofficer = submissionRecord["_avtex_contractingofficeruserid_value"];
                // 3349
                var isContractSpecialist = false;
                var associatedTeams = FetchUserTeamMembership(userId);
                var contractSpecialistTeam = FetchRecordsWithFilter("team", "filter=name eq 'DRIVe - Contract Specialist'", ["teamid"]);
                if (contractSpecialistTeam.length > 0) {
                    var memberIfPopulated = [];
                    memberIfPopulated = associatedTeams.filter(function (value) { return value == contractSpecialistTeam[0]["teamid"]; });
                    if (memberIfPopulated.length > 0) {
                        isContractSpecialist = true;
                    }

                }
                // end 3349
                if (contractingbranch != null || contractingofficer != null || isContractSpecialist) {
                    if ((contractingbranch != null && contractingbranch.toLowerCase() == userId.toLowerCase()) ||
                        (contractingofficer != null && contractingofficer.toLowerCase() == userId.toLowerCase()) ||
                        isContractSpecialist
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
                        parentXrmPage.ui.setFormNotification("Operation not allowed - Only available to Contracting Branch Chief ,Contracting Officer or Contract Specialist", "WARNING", "noBrancOrOfficer");
                        // 2119
                        canSave = false;
                    }
                }
                else {
                    // No Contracting Branch Chief or Contracting Office
                    parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
                    parentXrmPage.getControl("av_assignedtouserid").setVisible(false);
                    parentXrmPage.getAttribute("av_assignedtouserid").setValue(null);
                    parentXrmPage.ui.setFormNotification("Operation not allowed - Contracting Branch Chief or Contracting Office not defined on Submission", "WARNING", "noBrancOrOfficer");
                    // 2119
                    canSave = false;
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

function CheckIfCanSave(formContext) {
    LoadFormContext(formContext);
    debugger;
    var saveType = null;
    if (formContext.getEventArgs() != null) {
        saveType = formContext.getEventArgs().getSaveMode();
        // 2508
        if (canSave) {
            var existingSubmissionAssignment = FetchRecordsWithFilter("av_workflowstepassignment", "filter=_av_assignmenttypeid_value eq '" +
                assignmentTypeId + "' and _av_submissionid_value eq '" +
                submissionId + "' and _av_assignedtouserid_value eq '" +
                parentXrmPage.getAttribute("av_assignedtouserid").getValue()[0].id + "'", ["av_workflowstepassignmentid"]);
            if (existingSubmissionAssignment.length > 0) {
                canSave = false;
                parentXrmPage.ui.setFormNotification("User has already been selected for this assignment type.", "WARNING", "dupAssignment");
            }
            // Clear previous assignments for selected roles (those with presence in the Submission entity)
            const typesThatNeedClearance = [
                { key: "Program Officer" },
                { key: "TEP Chair" },
                { key: "Contracting Officer" },
                { key: "SSA" },
                { key: "Cost Reviewer" },
                { key: "SSEB" },
                { key: "Program Branch Chief/Designee" },
                { key: "Contracting Branch Chief" }
            ];
            if (typesThatNeedClearance.find(function (value) { return value.key == assignmentTypeName })) {
                var submissionAssignmentToDelete = FetchRecordsWithFilter("av_workflowstepassignment", "filter=_av_assignmenttypeid_value eq '" +
                    assignmentTypeId + "' and _av_submissionid_value eq '" + submissionId + "' and _av_assignedtouserid_value ne '" +
                    parentXrmPage.getAttribute("av_assignedtouserid").getValue()[0].id + "'", ["av_workflowstepassignmentid"]);
                for (var i = 0; i < submissionAssignmentToDelete.length; i++) {
                    DeleteRecordById("av_workflowstepassignment", submissionAssignmentToDelete[i]["av_workflowstepassignmentid"]);
                }
            }
            //
        }
        // END 2508 (Note: If any of the roles present in the submission record changes, the submission plugin should clear the corresponding assignment)
        if (!canSave) {
            // Prevent save if CANCEL selected
            if (saveType == 1 || saveType == 2 || saveType == 59 || saveType == 70) {
                // Save - Save_Close - Save_New - AutoSave
                formContext.getEventArgs().preventDefault();
            }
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

function FetchRecordsWithFilter(entityName, filter, fieldArray) {
    var selectFilter = "";
    if (fieldArray != null && fieldArray.length > 0) {
        for (var i = 0; i < fieldArray.length; i++) {
            selectFilter += fieldArray[i] + ",";
        }
        selectFilter = "?$select=" + selectFilter.substring(0, selectFilter.length - 1);
    }
    if (filter != null && filter != "") {
        if (selectFilter != "") {
            selectFilter = selectFilter + "&$" + filter;
        } else {
            selectFilter = selectFilter + "?$" + filter;
        }
    }
    var fetchedRecord = null;
    var req = new XMLHttpRequest();
    req.open("GET", getClientUrl() + "/api/data/v9.1/" + FetchEntitySetName(entityName) + selectFilter, false);
    req.setRequestHeader("OData-MaxVersion", "4.0");
    req.setRequestHeader("OData-Version", "4.0");
    req.setRequestHeader("Accept", "application/json");
    req.setRequestHeader("Content-Type", "application/json; charset=utf-8");
    req.setRequestHeader("Prefer", "odata.include-annotations=\"OData.Community.Display.V1.FormattedValue\"");
    req.onreadystatechange = function () {
        if (this.readyState === 4) {
            req.onreadystatechange = null;
            if (this.status === 200) {
                fetchedRecord = JSON.parse(this.response).value;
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


function DeleteRecordById(entityName, entityId) {
    var fetchedRecord = null;
    var req = new XMLHttpRequest();
    req.open("DELETE", getClientUrl() + "/api/data/v9.2/" + FetchEntitySetName(entityName) + "(" + removeCurlyBrackets(entityId) + ")", false);
    req.setRequestHeader("OData-MaxVersion", "4.0");
    req.setRequestHeader("OData-Version", "4.0");
    req.setRequestHeader("Accept", "application/json");
    req.setRequestHeader("Content-Type", "application/json; charset=utf-8");
    req.setRequestHeader("Prefer", "odata.include-annotations=\"OData.Community.Display.V1.FormattedValue\"");
    req.onreadystatechange = function () {
        if (this.readyState === 4) {
            req.onreadystatechange = null;
            if (this.status === 204) {
                console.log("Successful delete");
            }
            else {
                var responseError = JSON.parse(this.response);
                if (typeof responseError.error != "undefined") {
                    //
                    var compositeMessage = responseError.error["message"];
                    var alertStrings = { text: compositeMessage, title: "Error" };
                    var alertOptions = { height: 120, width: 260 };
                    parent.Xrm.Navigation.openAlertDialog(alertStrings, alertOptions).then(
                        function (success) {
                            console.log("Error Alert dialog closed");
                        },
                        function (error) {
                            console.log(error.message);
                        }
                    );
                    //
                    console.log(responseError.error["message"]);
                }
            }
        }
    };
    req.send();
}

function FetchUserTeamMembership(userId) {
    var userTeamMembership = [];
    var req = new XMLHttpRequest();
    var url = getClientUrl() + "/api/data/v9.2/teammemberships?$select=teamid&$filter=systemuserid eq " + userId;

    req.open("GET", url, false);
    req.setRequestHeader("OData-MaxVersion", "4.0");
    req.setRequestHeader("OData-Version", "4.0");
    req.setRequestHeader("Accept", "application/json");
    req.setRequestHeader("Content-Type", "application/json; charset=utf-8");
    req.setRequestHeader("Prefer", "odata.include-annotations=\"OData.Community.Display.V1.FormattedValue\"");
    req.onreadystatechange = function () {
        if (this.readyState === 4) {
            req.onreadystatechange = null;
            if (this.status === 200) {
                var results = JSON.parse(this.response).value;
                for (var i = 0; i < results.length; i++) {
                    userTeamMembership.push(results[i]["teamid"]);
                }
            }
            else {
                console.log(this.statusText);
            }
        }
    };
    req.send();

    return userTeamMembership;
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
