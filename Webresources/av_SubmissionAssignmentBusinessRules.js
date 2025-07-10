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
var isRxSubmission = false; // 10924

function filterAssignmentTypes(formContext) {
    LoadFormContext(formContext);
    // 9303
    var parentSubmissionRecord = FetchRecord("av_submission", parentXrmPage.getAttribute("av_submissionid").getValue()[0].id, ["_av_submissiontypeid_value"]);
    var parentSubmissionTypeRecord = FetchRecord("av_submissiontype", parentSubmissionRecord["_av_submissiontypeid_value"], ["av_name"]);
    // 10924 - Find current user's assignment types
    var currentUserSubmissionAssignmentTypeRecords = FetchRecordsWithFilter("av_workflowstepassignment", "filter=_av_submissionid_value eq '" + parentXrmPage.getAttribute("av_submissionid").getValue()[0].id +
                    "' and _av_assignedtouserid_value eq '" + userId.toLowerCase() + "'",  ["av_name"]);

    var rxFetchXml = "<fetch version=\"1.0\" output-format=\"xml-platform\" mapping=\"logical\" distinct=\"false\">" +
                    "<entity name=\"av_assignmenttype\">" +
                    "<attribute name=\"av_name\" />" +
                    "<attribute name=\"av_displayorder\" />" +
                    "<attribute name=\"av_assignmenttypeid\" />" +
                    "<order attribute=\"av_displayorder\" descending=\"false\" />" +
                    "<filter type=\"or\">";
    var isProgramPOC = currentUserSubmissionAssignmentTypeRecords.find(x=> x.av_name == "Program POC");
    if (typeof isProgramPOC != "undefined"){
        rxFetchXml = rxFetchXml + "<condition attribute=\"av_name\" operator=\"eq\" value=\"Program POC\" />" +
            "<condition attribute=\"av_name\" operator=\"eq\" value=\"SME\" />";
    }
    var isContractSpecialist = currentUserSubmissionAssignmentTypeRecords.find(x=> x.av_name == "Contract Specialist");
    if (typeof isContractSpecialist != "undefined"){
        rxFetchXml = rxFetchXml + "<condition attribute=\"av_name\" operator=\"eq\" value=\"Contract Specialist\" />";
    }
    var isContractingOfficer = currentUserSubmissionAssignmentTypeRecords.find(x=> x.av_name == "Contracting Officer");
    if (typeof isContractingOfficer != "undefined"){
        rxFetchXml = rxFetchXml + "<condition attribute=\"av_name\" operator=\"eq\" value=\"Contracting Officer\" />" +
            "<condition attribute=\"av_name\" operator=\"eq\" value=\"Contract Specialist\" />";
    }
    // add fetchxml closing
    rxFetchXml = rxFetchXml + "</filter>" +
                "</entity>" +
                "</fetch>";
    // end 10924
    switch (parentSubmissionTypeRecord["av_name"]) {
        case "EZ BAA (Full Proposal)":
        case "EZ BAA (Abstract)":
        case "BAA (Market Research Abstract)":
            var fetchXml = "<fetch version=\"1.0\" output-format=\"xml-platform\" mapping=\"logical\" distinct=\"false\">" +
                "<entity name=\"av_assignmenttype\">" +
                "<attribute name=\"av_name\" />" +
                "<attribute name=\"av_displayorder\" />" +
                "<attribute name=\"av_assignmenttypeid\" />" +
                "<order attribute=\"av_displayorder\" descending=\"false\" />" +
                "<filter type=\"and\">" +
                "<condition attribute=\"statecode\" operator=\"eq\" value=\"0\" />" +
                "<condition attribute=\"av_name\" operator=\"ne\" value=\"TEP Chair\" />" +
                "<condition attribute=\"av_name\" operator=\"ne\" value=\"TEP Reviewer\" />" +
                "<condition attribute=\"av_name\" operator=\"ne\" value=\"Technical Review Observer\" />" +
                "</filter>" +
                "</entity>" +
                "</fetch>";
            parentXrmPage.getControl("av_assignmenttypeid").addPreSearch(function () { parentXrmPage.getControl("av_assignmenttypeid").addCustomFilter(fetchXml); });
            break;
        case "RFI":
        case "RFP":
        case "RTOR":
            isRxSubmission = true;
            if (!isUserSystemAdministrator()){
                parentXrmPage.getControl("av_assignmenttypeid").addPreSearch(function () { parentXrmPage.getControl("av_assignmenttypeid").addCustomFilter(rxFetchXml); });
            }
    }
    // end 9303

}

function enforceUserSelection(formContext) {
    LoadFormContext(formContext);
    debugger;
    // 4684
    var assignmentTypeArray = FetchRecordsWithFilter("av_assignmenttype", "filter=statecode eq 0", ["av_assignmenttypeid","av_name"]);
    // end 4684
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
		
		//7539
		parentXrmPage.getControl("avtex_technicalscoresheetreviewduedate").setVisible(assignmentTypeName == "SME" || assignmentTypeName == "TEP Reviewer");
		parentXrmPage.getControl("avtex_businessdaysbeforeduedateforreminder").setVisible(assignmentTypeName == "SME" || assignmentTypeName == "TEP Reviewer");	
		
        switch (assignmentTypeName) {
            case "Sub-assignment":
                // set visible
                parentXrmPage.getControl("av_submissionreviewtypeid").setVisible(true);
                parentXrmPage.getAttribute("av_submissionreviewtypeid").setRequiredLevel("required");
                // set filter
                entityId = removeCurlyBrackets(parentXrmPage.data.entity.getId());
                entityName = parentXrmPage.data.entity.getEntityName();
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
                userId = removeCurlyBrackets(userId);
                var branchChiefArray = assignmentTypeArray.find(function (value) { return value.av_name == "Program Branch Chief/Designee"; }); // 4684
                var branchChief = FetchRecordsWithFilter("av_workflowstepassignment",
                    "filter=_av_submissionid_value eq '" + parentXrmPage.getAttribute("av_submissionid").getValue()[0].id +
                    "' and _av_assignedtouserid_value eq '" + userId.toLowerCase() + "' and _av_assignmenttypeid_value eq '" +
                    branchChiefArray.av_assignmenttypeid + "'",
                    ["av_workflowstepassignmentid"]); // 4684
                var programOfficerArray = assignmentTypeArray.find(function (value) { return value.av_name == "Program Officer"; }); // 4684
                var programOfficer = FetchRecordsWithFilter("av_workflowstepassignment",
                    "filter=_av_submissionid_value eq '" + parentXrmPage.getAttribute("av_submissionid").getValue()[0].id +
                    "' and _av_assignedtouserid_value eq '" + userId.toLowerCase() + "' and _av_assignmenttypeid_value eq '" +
                    programOfficerArray.av_assignmenttypeid + "'",
                    ["av_workflowstepassignmentid"]); // 4684
                if (typeof branchChiefArray != "undefined" || typeof programOfficerArray!= "undefined") {
                    if (branchChief.length > 0 || programOfficer.length > 0) {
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
                    }
                    else {
                        // No Branch Chief
                        parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
                        parentXrmPage.getControl("av_assignedtouserid").setVisible(false);
                        parentXrmPage.getAttribute("av_assignedtouserid").setValue(null);
                        parentXrmPage.ui.setFormNotification("Operation not allowed - Only available to 'Program Branch Chief/Designee' or 'Program Officer'", "WARNING", "noChief");
                        // 2119
                        canSave = false;
                    }
                }
                else {
                    parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
                    parentXrmPage.getControl("av_assignedtouserid").setVisible(false);
                    parentXrmPage.getAttribute("av_assignedtouserid").setValue(null);
                    parentXrmPage.ui.setFormNotification("Configuration Error - 'Program Branch Chief/Designee' and 'Program Officer' not defined on 'Assignment Types'", "WARNING", "noChief");
                    canSave = false;
                }
                break;
            case "Program Officer":
                userId = removeCurlyBrackets(userId);
                var branchChiefArray = assignmentTypeArray.find(function (value) { return value.av_name == "Program Branch Chief/Designee"; }); // 4684
                var programOfficerArray = assignmentTypeArray.find(function (value) { return value.av_name == "Program Officer"; }); // 8687
                var branchChief = FetchRecordsWithFilter("av_workflowstepassignment",
                    "filter=_av_submissionid_value eq '" + parentXrmPage.getAttribute("av_submissionid").getValue()[0].id +
                    "' and _av_assignedtouserid_value eq '" + userId.toLowerCase() + "' and _av_assignmenttypeid_value eq '" +
                    branchChiefArray.av_assignmenttypeid + "'",
                    ["av_workflowstepassignmentid"]); // 4684
                var programOfficer = FetchRecordsWithFilter("av_workflowstepassignment",
                    "filter=_av_submissionid_value eq '" + parentXrmPage.getAttribute("av_submissionid").getValue()[0].id +
                    "' and _av_assignedtouserid_value eq '" + userId.toLowerCase() + "' and _av_assignmenttypeid_value eq '" +
                    programOfficerArray.av_assignmenttypeid + "'",
                    ["av_workflowstepassignmentid"]); // 8687
                if (typeof branchChiefArray != "undefined" && typeof programOfficerArray != "undefined") {
                    if (branchChief.length > 0 || programOfficer.length > 0) {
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
                    }
                    else {
                        // No Branch Chief
                        parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
                        parentXrmPage.getControl("av_assignedtouserid").setVisible(false);
                        parentXrmPage.getAttribute("av_assignedtouserid").setValue(null);
                        parentXrmPage.ui.setFormNotification("Operation not allowed - Program Branch Chief/Designee or Program Officer not assigned on Submission", "WARNING", "noChief");
                        // 2119
                        canSave = false;
                    }
                }
                else {
                    parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
                    parentXrmPage.getControl("av_assignedtouserid").setVisible(false);
                    parentXrmPage.getAttribute("av_assignedtouserid").setValue(null);
                    parentXrmPage.ui.setFormNotification("Configuration Error - 'Program Branch Chief/Designee' and 'Program Officer' not defined on 'Assignment Types'", "WARNING", "noChief");
                    canSave = false;
                }
                break;
            case "SME":
                if (!isRxSubmission){
                    userId = removeCurlyBrackets(userId);
                    var branchChiefArray = assignmentTypeArray.find(function (value) { return value.av_name == "Program Branch Chief/Designee"; }); // 4684
                    var programOfficerArray = assignmentTypeArray.find(function (value) { return value.av_name == "Program Officer"; }); // 4684
                    var branchChief = FetchRecordsWithFilter("av_workflowstepassignment",
                        "filter=_av_submissionid_value eq '" + parentXrmPage.getAttribute("av_submissionid").getValue()[0].id +
                        "' and _av_assignedtouserid_value eq '" + userId.toLowerCase() + "' and _av_assignmenttypeid_value eq '" +
                        branchChiefArray.av_assignmenttypeid + "'",
                        ["av_workflowstepassignmentid"]); // 4684
                    var programOfficer = FetchRecordsWithFilter("av_workflowstepassignment",
                        "filter=_av_submissionid_value eq '" + parentXrmPage.getAttribute("av_submissionid").getValue()[0].id +
                        "' and _av_assignedtouserid_value eq '" + userId.toLowerCase() + "' and _av_assignmenttypeid_value eq '" +
                        programOfficerArray.av_assignmenttypeid + "'",
                        ["av_workflowstepassignmentid"]); // 4684
                    if (typeof branchChiefArray == "undefined" && typeof programOfficerArray == "undefined") {
                        parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
                        parentXrmPage.getControl("av_assignedtouserid").setVisible(false);
                        parentXrmPage.getAttribute("av_assignedtouserid").setValue(null);
                        parentXrmPage.ui.setFormNotification("Configuration Error - 'Program Branch Chief/Designee' and 'Program Officer' not defined on 'Assignment Types'", "WARNING", "noSME");
                        canSave = false;
                    } else {
                        if (programOfficer.length > 0 || branchChief.length > 0) {

                            parentXrmPage.ui.clearFormNotification("noSME");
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

                        }
                        else {
                            // No Branch Chief or Officer
                            parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
                            parentXrmPage.getControl("av_assignedtouserid").setVisible(false);
                            parentXrmPage.getAttribute("av_assignedtouserid").setValue(null);
                            parentXrmPage.ui.setFormNotification("Operation not allowed - Program Branch Chief/Designee or Program Officer not assigned on Submission", "WARNING", "noSME");
                            // 2119
                            canSave = false;
                        }
                    }
                }
                break;
				
            case "TEP Reviewer":
                userId = removeCurlyBrackets(userId);
                // 9041
                var branchChiefArray = assignmentTypeArray.find(function (value) { return value.av_name == "Program Branch Chief/Designee"; });
                var branchChief = FetchRecordsWithFilter("av_workflowstepassignment",
                    "filter=_av_submissionid_value eq '" + parentXrmPage.getAttribute("av_submissionid").getValue()[0].id +
                    "' and _av_assignedtouserid_value eq '" + userId.toLowerCase() + "' and _av_assignmenttypeid_value eq '" +
                    branchChiefArray.av_assignmenttypeid + "'",
                    ["av_workflowstepassignmentid"]);
                var ssebArray = assignmentTypeArray.find(function (value) { return value.av_name == "SSEB"; });
                var sseb = FetchRecordsWithFilter("av_workflowstepassignment",
                    "filter=_av_submissionid_value eq '" + parentXrmPage.getAttribute("av_submissionid").getValue()[0].id +
                    "' and _av_assignedtouserid_value eq '" + userId.toLowerCase() + "' and _av_assignmenttypeid_value eq '" +
                    ssebArray.av_assignmenttypeid + "'",
                    ["av_workflowstepassignmentid"]);
                var ssaArray = assignmentTypeArray.find(function (value) { return value.av_name == "SSA"; });
                var ssa = FetchRecordsWithFilter("av_workflowstepassignment",
                    "filter=_av_submissionid_value eq '" + parentXrmPage.getAttribute("av_submissionid").getValue()[0].id +
                    "' and _av_assignedtouserid_value eq '" + userId.toLowerCase() + "' and _av_assignmenttypeid_value eq '" +
                    ssaArray.av_assignmenttypeid + "'",
                    ["av_workflowstepassignmentid"]);
                // end 9041
                var tepChairArray = assignmentTypeArray.find(function (value) { return value.av_name == "TEP Chair"; }); // 4684
                var tepChair = FetchRecordsWithFilter("av_workflowstepassignment",
                    "filter=_av_submissionid_value eq '" + parentXrmPage.getAttribute("av_submissionid").getValue()[0].id +
                    "' and _av_assignedtouserid_value eq '" + userId.toLowerCase() + "' and _av_assignmenttypeid_value eq '" +
                    tepChairArray.av_assignmenttypeid + "'",
                    ["av_workflowstepassignmentid"]); // 4684
                var programOfficerArray = assignmentTypeArray.find(function (value) { return value.av_name == "Program Officer"; }); // 4684
                var programOfficer = FetchRecordsWithFilter("av_workflowstepassignment",
                    "filter=_av_submissionid_value eq '" + parentXrmPage.getAttribute("av_submissionid").getValue()[0].id +
                    "' and _av_assignedtouserid_value eq '" + userId.toLowerCase() + "' and _av_assignmenttypeid_value eq '" +
                    programOfficerArray.av_assignmenttypeid + "'",
                    ["av_workflowstepassignmentid"]); // 4684
                if (typeof tepChairArray != "undefined" || typeof programOfficerArray != "undefined" || typeof branchChiefArray != "undefined" || typeof ssebArray != "undefined" || typeof ssaArray != "undefined") {
                    if (tepChair.length > 0 || programOfficer.length > 0 || branchChief.length >0 || sseb.length > 0 || ssa.length > 0) {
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
                        parentXrmPage.ui.setFormNotification("Operation not allowed - Only available to 'TEP Chair', 'Program Officer', 'Program Branch Chief', 'SSEB', or 'SSA'", "WARNING", "noTep");
                        // 2119
                        canSave = false;
                    }
                }
                else {
                    // No TEP Chair , Program Officer, Program Branch Chief, SSEB or SSA
                    parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
                    parentXrmPage.getControl("av_assignedtouserid").setVisible(false);
                    parentXrmPage.getAttribute("av_assignedtouserid").setValue(null);
                    parentXrmPage.ui.setFormNotification("Configuration Error - 'TEP Chair', 'Program Officer', 'Program Branch Chief', 'SSEB', or 'SSA' not defined on 'Assignment Types'", "WARNING", "noTep");
                    // 2119
                    canSave = false;
                }
                break;
            case "Technical Review Observer":
                userId = removeCurlyBrackets(userId);
                var tepChairArray = assignmentTypeArray.find(function (value) { return value.av_name == "TEP Chair"; }); // 4684
                var tepChair = FetchRecordsWithFilter("av_workflowstepassignment",
                    "filter=_av_submissionid_value eq '" + parentXrmPage.getAttribute("av_submissionid").getValue()[0].id +
                    "' and _av_assignedtouserid_value eq '" + userId.toLowerCase() + "' and _av_assignmenttypeid_value eq '" +
                    tepChairArray.av_assignmenttypeid + "'",
                    ["av_workflowstepassignmentid"]); // 4684
                var programOfficerArray = assignmentTypeArray.find(function (value) { return value.av_name == "Program Officer"; }); // 4684
                var programOfficer = FetchRecordsWithFilter("av_workflowstepassignment",
                    "filter=_av_submissionid_value eq '" + parentXrmPage.getAttribute("av_submissionid").getValue()[0].id +
                    "' and _av_assignedtouserid_value eq '" + userId.toLowerCase() + "' and _av_assignmenttypeid_value eq '" +
                    programOfficerArray.av_assignmenttypeid + "'",
                    ["av_workflowstepassignmentid"]); // 4684
                if (typeof tepChairArray != "undefined" || typeof programOfficerArray != "undefined") {
                    if (tepChair.length > 0 || programOfficer.length > 0) {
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
                        parentXrmPage.ui.setFormNotification("Operation not allowed - Only available to 'TEP Chair' or 'Program Officer'", "WARNING", "noTep");
                        // 2119
                        canSave = false;
                    }
                }
                else {
                    // No TEP Chair neither Program Officer
                    parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
                    parentXrmPage.getControl("av_assignedtouserid").setVisible(false);
                    parentXrmPage.getAttribute("av_assignedtouserid").setValue(null);
                    parentXrmPage.ui.setFormNotification("Configuration Error - 'TEP Chair' and 'Program Officer' not defined on 'Assignment Types'", "WARNING", "noTep");
                    // 2119
                    canSave = false;
                }
                break;
				
            case "Contracting Officer":
                if (!isRxSubmission){
                    userId = removeCurlyBrackets(userId);
                    //2556
                    var contractingOfficerArray = assignmentTypeArray.find(function (value) { return value.av_name == "Contracting Officer"; });
                    var contractingOfficer = FetchRecordsWithFilter("av_workflowstepassignment",
                        "filter=_av_submissionid_value eq '" + parentXrmPage.getAttribute("av_submissionid").getValue()[0].id +
                        "' and _av_assignedtouserid_value eq '" + userId.toLowerCase() + "' and _av_assignmenttypeid_value eq '" +
                        contractingOfficerArray.av_assignmenttypeid + "'",
                        ["av_workflowstepassignmentid"]); 				
                    //2556
                    
                    var contractingBranchArray = assignmentTypeArray.find(function (value) { return value.av_name == "Contracting Branch Chief"; }); // 4684				
                    var contractingBranchChief = FetchRecordsWithFilter("av_workflowstepassignment",
                        "filter=_av_submissionid_value eq '" + parentXrmPage.getAttribute("av_submissionid").getValue()[0].id +
                        "' and _av_assignedtouserid_value eq '" + userId.toLowerCase() + "' and _av_assignmenttypeid_value eq '" +
                        contractingBranchArray.av_assignmenttypeid + "'",
                        ["av_workflowstepassignmentid"]); // 4684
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
                    if (typeof contractingOfficerArray != "undefined" || typeof contractingBranchArray != "undefined") {//2556
                        if (isDContractingOfficer || contractingOfficer.length > 0 || contractingBranchChief.length > 0) {//2556
                            //parentXrmPage.ui.clearFormNotification("noCChief");//2556
                            parentXrmPage.ui.clearFormNotification("noCOfficer");//2556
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
                            //parentXrmPage.ui.setFormNotification("Operation not allowed - Only available to Contracting Branch Chief or members of team 'DRIVe - Contracting Officer'", "WARNING", "noCChief");//2556
                            parentXrmPage.ui.setFormNotification("Operation not allowed - Only available to the existing Contracting Officer, Contracting Branch Chief or members of team 'DRIVe - Contracting Officer'", "WARNING", "noCOfficer");//2556
                            // 2119
                            canSave = false;
                        }
                    }
                    else {
                        // No Contracting Branch Chief
                        parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
                        parentXrmPage.getControl("av_assignedtouserid").setVisible(false);
                        parentXrmPage.getAttribute("av_assignedtouserid").setValue(null);
                        //parentXrmPage.ui.setFormNotification("Configuration Error - 'Contracting Branch Chief' not defined on 'Assignment Types'", "WARNING", "noCChief");//2556
                        parentXrmPage.ui.setFormNotification("Configuration Error - 'Contracting Officer' and 'Contracting Branch Chief' not defined on 'Assignment Types'", "WARNING", "noCOfficer");//2556
                        // 2119
                        canSave = false;
                    }
                }
                break;
            case "Cost Reviewer":
                userId = removeCurlyBrackets(userId);
                var contractingBranchArray = assignmentTypeArray.find(function (value) { return value.av_name == "Contracting Branch Chief"; }); // 4684
                var contractingBranchChief = FetchRecordsWithFilter("av_workflowstepassignment",
                    "filter=_av_submissionid_value eq '" + parentXrmPage.getAttribute("av_submissionid").getValue()[0].id +
                    "' and _av_assignedtouserid_value eq '" + userId.toLowerCase() + "' and _av_assignmenttypeid_value eq '" +
                    contractingBranchArray.av_assignmenttypeid + "'",
                    ["av_workflowstepassignmentid"]); // 4684
                if (typeof contractingBranchArray != "undefined") {
                    if (contractingBranchChief.length > 0) {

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

                    }
                    else {
                        // No Branch Chief
                        parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
                        parentXrmPage.getControl("av_assignedtouserid").setVisible(false);
                        parentXrmPage.getAttribute("av_assignedtouserid").setValue(null);
                        parentXrmPage.ui.setFormNotification("Operation not allowed - Only available to 'Contracting Branch Chief'.", "WARNING", "noCChief");
                        // 2119
                        canSave = false;
                    }
                }
                else {
                    // No Contracting Branch Chief
                    parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
                    parentXrmPage.getControl("av_assignedtouserid").setVisible(false);
                    parentXrmPage.getAttribute("av_assignedtouserid").setValue(null);
                    parentXrmPage.ui.setFormNotification("Configuration Error - 'Contracting Branch Chief' not defined on 'Assignment Types'", "WARNING", "noCChief");
                    // 2119
                    canSave = false;
                }
                break;
            //case "Sub-Cost Reviewer":
            //    userId = removeCurlyBrackets(userId);
            //    var submissionRecord = FetchRecord("av_submission", parentXrmPage.getAttribute("av_submissionid").getValue()[0].id, ["_avtex_costreviewer_value",
            //        "_avtex_programbranchchiefuserid_value", "_avtex_tepuserid_value", "_avtex_contractingofficeruserid_value"]);
            //    var costReviewer = submissionRecord["_avtex_costreviewer_value"];
            //    var branchChief = submissionRecord["_avtex_programbranchchiefuserid_value"];
            //    // 1977 Expand users allowed to assigole to TEP Chair (avtex_tepuserid)
            //    var tepChairUser = submissionRecord["_avtex_tepuserid_value"];
            //    // 2119 Contracting Officer
            //    var contractingOfficer = submissionRecord["_avtex_contractingofficeruserid_value"];
            //    // 2033 Contract Specialist
            //    var contractSpecialist = null;
            //    var specialistRecord = FetchRecordsWithFilter("av_assignmenttype", "filter=av_name eq 'Contract Specialist'",["av_assignmenttypeid"]);
            //    if (specialistRecord.length > 0) {
            //        var specialistId = specialistRecord[0]["av_assignmenttypeid"];
            //        var assignedSpecialistRecord = FetchRecordsWithFilter("av_workflowstepassignment",
            //            "filter=_av_submissionid_value eq '" + parentXrmPage.getAttribute("av_submissionid").getValue()[0].id + "' and _av_assignedtouserid_value eq '" + userId.toLowerCase() + "' and _av_assignmenttypeid_value eq '" + specialistId + "'",
            //            ["av_workflowstepassignmentid"]);
            //        if (assignedSpecialistRecord.length > 0) {
            //            contractSpecialist = userId.toLowerCase();
            //        }
            //    }
            //    //
            //    if (costReviewer != null || branchChief != null || tepChairUser != null || contractingOfficer != null || contractSpecialist!= null) {
            //        if ((costReviewer != null && costReviewer.toLowerCase() == userId.toLowerCase()) ||
            //            (branchChief != null && branchChief.toLowerCase() == userId.toLowerCase()) ||
            //            (contractingOfficer != null && contractingOfficer.toLowerCase() == userId.toLowerCase()) ||
            //            (contractSpecialist != null && contractSpecialist.toLowerCase() == userId.toLowerCase()) ||
            //            (tepChairUser != null && tepChairUser.toLowerCase() == userId.toLowerCase())
            //        ) {
            //            parentXrmPage.ui.clearFormNotification("noCostReviewer");
            //            // Reviewer needed
            //            parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
            //            parentXrmPage.getControl("av_assignedtouserid").setVisible(true);
            //            // Contact not needed
            //            parentXrmPage.getAttribute("av_contactid").setRequiredLevel("none");
            //            parentXrmPage.getControl("av_contactid").setVisible(false);
            //            parentXrmPage.getAttribute("av_contactid").setValue(null);
            //            //
            //            parentXrmPage.getControl("av_submissionreviewtypeid").setVisible(false);
            //            parentXrmPage.getAttribute("av_submissionreviewtypeid").setRequiredLevel("none");
            //        } else {
            //            // User not needed
            //            parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
            //            parentXrmPage.getControl("av_assignedtouserid").setVisible(false);
            //            parentXrmPage.getAttribute("av_assignedtouserid").setValue(null);
            //            parentXrmPage.ui.setFormNotification("Operation not allowed - Only available to Contracting Officer, Contract Specialist, Cost Reviewer, Program Branch Chief or TEP Chair", "WARNING", "noCostReviewer");
            //            // 2119
            //            canSave = false;
            //        }
            //    }
            //    else {
            //        // No Branch Chief - Cost Reviewer - TEP Chair
            //        parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
            //        parentXrmPage.getControl("av_assignedtouserid").setVisible(false);
            //        parentXrmPage.getAttribute("av_assignedtouserid").setValue(null);
            //        parentXrmPage.ui.setFormNotification("Operation not allowed - Cost Reviewer or Program Branch Chief/Designee or TEP Chair not defined on Submission", "WARNING", "noCostReviewer");
            //        // 2119
            //        canSave = false;
            //    }
            //    break;
            case "Contract Specialist":
                if (!isRxSubmission){
                    userId = removeCurlyBrackets(userId);
                    var contractingBranchArray = assignmentTypeArray.find(function (value) { return value.av_name == "Contracting Branch Chief"; }); // 4684
                    var contractingBranchChief = FetchRecordsWithFilter("av_workflowstepassignment",
                        "filter=_av_submissionid_value eq '" + parentXrmPage.getAttribute("av_submissionid").getValue()[0].id +
                        "' and _av_assignedtouserid_value eq '" + userId.toLowerCase() + "' and _av_assignmenttypeid_value eq '" +
                        contractingBranchArray.av_assignmenttypeid + "'",
                        ["av_workflowstepassignmentid"]); // 4684
                    var contractingOfficerArray = assignmentTypeArray.find(function (value) { return value.av_name == "Contracting Officer"; }); // 4684
                    var contractingOfficer = FetchRecordsWithFilter("av_workflowstepassignment",
                        "filter=_av_submissionid_value eq '" + parentXrmPage.getAttribute("av_submissionid").getValue()[0].id +
                        "' and _av_assignedtouserid_value eq '" + userId.toLowerCase() + "' and _av_assignmenttypeid_value eq '" +
                        contractingOfficerArray.av_assignmenttypeid + "'",
                        ["av_workflowstepassignmentid"]); // 4684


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
                    if (typeof contractingBranchArray == "undefined" && typeof contractingOfficerArray == "undefined") {
                        parentXrmPage.getAttribute("av_assignedtouserid").setRequiredLevel("required");
                        parentXrmPage.getControl("av_assignedtouserid").setVisible(false);
                        parentXrmPage.getAttribute("av_assignedtouserid").setValue(null);
                        parentXrmPage.ui.setFormNotification("Configuration Error - 'Contracting Branch Chief' and 'Contracting Officer' not defined on 'Assignment Types'", "WARNING", "noBrancOrOfficer");
                        canSave = false;
                    } else {
                        if (contractingBranchChief.length > 0 || contractingOfficer.length > 0 || isContractSpecialist) {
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
			//4257 - commenting out per user story
            //if (typesThatNeedClearance.find(function (value) { return value.key == assignmentTypeName })) {
            //    var submissionAssignmentToDelete = FetchRecordsWithFilter("av_workflowstepassignment", "filter=_av_assignmenttypeid_value eq '" +
            //        assignmentTypeId + "' and _av_submissionid_value eq '" + submissionId + "' and _av_assignedtouserid_value ne '" +
            //        parentXrmPage.getAttribute("av_assignedtouserid").getValue()[0].id + "'", ["av_workflowstepassignmentid"]);					
            //    for (var i = 0; i < submissionAssignmentToDelete.length; i++) {
            //        DeleteRecordById("av_workflowstepassignment", submissionAssignmentToDelete[i]["av_workflowstepassignmentid"]);
            //    }
            //}
			//4257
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

function isUserSystemAdministrator () {
  var hasRole = false;
  var roles = Xrm.Utility.getGlobalContext().userSettings.roles;
  roles.forEach(x => {
    if (x.name === "System Administrator") { 
      hasRole = true;
      return;
    }
  });
  return hasRole;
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