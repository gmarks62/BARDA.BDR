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

function removeHeader(formContext){
    LoadFormContext(formContext);
    debugger;
    // Remove header
    parentXrmPage.ui.headerSection.setBodyVisible(false);
    //
}

function filterAssignmentTypes(formContext) {
    LoadFormContext(formContext);
    debugger;
    // 10924 - External users not considered for Rx submissions
     var parentSubmissionRecord = FetchRecord("av_submission", parentXrmPage.getAttribute("av_submissionid").getValue()[0].id, ["_av_submissiontypeid_value"]);
    var parentSubmissionTypeRecord = FetchRecord("av_submissiontype", parentSubmissionRecord["_av_submissiontypeid_value"], ["av_name"]);
    var fetchXml = "";
    if (parentSubmissionTypeRecord["av_name"] == "RFI" || parentSubmissionTypeRecord["av_name"] == "RFP" || parentSubmissionTypeRecord["av_name"] == "RTOR"){
        fetchXml = "<fetch version=\"1.0\" output-format=\"xml-platform\" mapping=\"logical\" distinct=\"false\">\n<entity name=\"av_assignmenttype\">\n<attribute name=\"av_name\" />\n<attribute name=\"createdon\" />\n<attribute name=\"statecode\" />\n<attribute name=\"av_displayorder\" />\n<attribute name=\"av_assignmenttypeid\" />\n<order attribute=\"av_name\" descending=\"false\" />\n<filter type=\"and\">\n<filter type=\"and\">\n<condition attribute=\"av_name\" operator=\"eq\" value=\"External Reviewers not Allowed\" /><\/filter>\n<\/filter>\n<\/entity>\n<\/fetch>";
    } else {
    // end 10924
        fetchXml = "<fetch version=\"1.0\" output-format=\"xml-platform\" mapping=\"logical\" distinct=\"false\">\n<entity name=\"av_assignmenttype\">\n<attribute name=\"av_name\" />\n<attribute name=\"createdon\" />\n<attribute name=\"statecode\" />\n<attribute name=\"av_displayorder\" />\n<attribute name=\"av_assignmenttypeid\" />\n<order attribute=\"av_name\" descending=\"false\" />\n<filter type=\"and\">\n<filter type=\"or\">\n<condition attribute=\"av_name\" operator=\"eq\" value=\"SME\" />\n<condition attribute=\"av_name\" operator=\"eq\" value=\"TEP Reviewer\" />\n<\/filter>\n<\/filter>\n<\/entity>\n<\/fetch>";
    }
    parentXrmPage.getControl("av_assignmenttypeid").addPreSearch(function () { parentXrmPage.getControl("av_assignmenttypeid").addCustomFilter(fetchXml); });
}

function filterContactTypes(formContext) {
    LoadFormContext(formContext);
    debugger;
    var fetchXml = "<fetch version=\"1.0\" output-format=\"xml-platform\" mapping=\"logical\" distinct=\"false\">\n<entity name=\"contact\">\n<attribute name=\"fullname\" />\n<attribute name=\"telephone1\" />\n<attribute name=\"contactid\" />\n<order attribute=\"fullname\" descending=\"false\" />\n<filter type=\"and\">\n<filter type=\"or\">\n<condition attribute=\"emailaddress1\" operator=\"like\" value=\"%.gov\" />\n<condition attribute=\"emailaddress1\" operator=\"like\" value=\"%.mil\" />\n<\/filter>\n<\/filter>\n<\/entity>\n<\/fetch>";
    parentXrmPage.getControl("av_contactid").addPreSearch(function () { parentXrmPage.getControl("av_contactid").addCustomFilter(fetchXml); });
}

function restoreSaving(formContext){
    canSave = true;
    parentXrmPage.ui.clearFormNotification("badDomain");
    parentXrmPage.ui.clearFormNotification("noChief");
    parentXrmPage.ui.clearFormNotification("noSME");
    parentXrmPage.ui.clearFormNotification("noTep");
    parentXrmPage.ui.clearFormNotification("noCOfficer");
    parentXrmPage.ui.clearFormNotification("noCChief");
    parentXrmPage.ui.clearFormNotification("noBrancOrOfficer");
    parentXrmPage.ui.clearFormNotification("dupAssignment");
}

function enforceUserSelection(formContext) {
    LoadFormContext(formContext);
    restoreSaving(formContext);
    // 4684
    var assignmentTypeArray = FetchRecordsWithFilter("av_assignmenttype", "filter=statecode eq 0", ["av_assignmenttypeid","av_name"]);
    // end 4684
    var assignmentType = parentXrmPage.getAttribute("av_assignmenttypeid").getValue();
    if (assignmentType != null) {
        assignmentTypeId = assignmentType[0].id;// 2508
        submissionId = parentXrmPage.getAttribute("av_submissionid").getValue()[0].id; // 2508
        parentXrmPage.getAttribute("av_contactid").setRequiredLevel("required");
        parentXrmPage.getControl("av_contactid").setVisible(true);
     
        assignmentTypeName = assignmentType[0].name;
		
		//7539
		parentXrmPage.getControl("avtex_technicalscoresheetreviewduedate").setVisible(assignmentTypeName == "SME" || assignmentTypeName == "TEP Reviewer");
        //
        // External Reviewer needed
        parentXrmPage.getAttribute("av_contactid").setRequiredLevel("required");
        parentXrmPage.getControl("av_contactid").setVisible(true);

        //
		
        switch (assignmentTypeName) {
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
                        //
                    }
                    else {
                        parentXrmPage.getAttribute("av_contactid").setRequiredLevel("required");
                        parentXrmPage.getControl("av_contactid").setVisible(false);
                        parentXrmPage.getAttribute("av_contactid").setValue(null);
                        // No Branch Chief
                        parentXrmPage.ui.setFormNotification("Operation not allowed - Only available to 'Program Branch Chief/Designee' or 'Program Officer'", "WARNING", "noChief");
                        // 2119
                        canSave = false;
                    }
                }
                else {
                    parentXrmPage.getAttribute("av_contactid").setRequiredLevel("required");
                    parentXrmPage.getControl("av_contactid").setVisible(false);
                    parentXrmPage.getAttribute("av_contactid").setValue(null);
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
                        //
                    }
                    else {
                        // No Program Officer
                        parentXrmPage.getAttribute("av_contactid").setRequiredLevel("required");
                        parentXrmPage.getControl("av_contactid").setVisible(false);
                        parentXrmPage.getAttribute("av_contactid").setValue(null);
                        parentXrmPage.ui.setFormNotification("Operation not allowed - Program Branch Chief/Designee or Program Officer not assigned on Submission", "WARNING", "noChief");
                        // 2119
                        canSave = false;
                    }
                }
                else {
                    parentXrmPage.getAttribute("av_contactid").setRequiredLevel("required");
                    parentXrmPage.getControl("av_contactid").setVisible(false);
                    parentXrmPage.getAttribute("av_contactid").setValue(null);
                    parentXrmPage.ui.setFormNotification("Configuration Error - 'Program Branch Chief/Designee' and 'Program Officer' not defined on 'Assignment Types'", "WARNING", "noChief");
                    canSave = false;
                }
                break;
            case "SME":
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
                    parentXrmPage.getAttribute("av_contactid").setRequiredLevel("required");
                    parentXrmPage.getControl("av_contactid").setVisible(false);
                    parentXrmPage.getAttribute("av_contactid").setValue(null);
                    parentXrmPage.ui.setFormNotification("Configuration Error - 'Program Branch Chief/Designee' and 'Program Officer' not defined on 'Assignment Types'", "WARNING", "noSME");
                    canSave = false;
                } else {
                    if (programOfficer.length > 0 || branchChief.length > 0) {

                        parentXrmPage.ui.clearFormNotification("noSME");
                        //

                    }
                    else {
                        // No SME
                        parentXrmPage.getAttribute("av_contactid").setRequiredLevel("required");
                        parentXrmPage.getControl("av_contactid").setVisible(false);
                        parentXrmPage.getAttribute("av_contactid").setValue(null);
                        parentXrmPage.ui.setFormNotification("Operation not allowed - Program Branch Chief/Designee or Program Officer not assigned on Submission", "WARNING", "noSME");
                        // 2119
                        canSave = false;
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
                       
                    } else {
                        // 
                        parentXrmPage.getAttribute("av_contactid").setRequiredLevel("required");
                        parentXrmPage.getControl("av_contactid").setVisible(false);
                        parentXrmPage.getAttribute("av_contactid").setValue(null);
                        parentXrmPage.ui.setFormNotification("Operation not allowed - Only available to 'TEP Chair', 'Program Officer', 'Program Branch Chief', 'SSEB', or 'SSA'", "WARNING", "noTep");
                        // 2119
                        canSave = false;
                    }
                }
                else {
                    // No TEP Chair , Program Officer, Program Branch Chief, SSEB or SSA
                    parentXrmPage.getAttribute("av_contactid").setRequiredLevel("required");
                    parentXrmPage.getControl("av_contactid").setVisible(false);
                    parentXrmPage.getAttribute("av_contactid").setValue(null);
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
                        //

                    } else {
                        // 
                        parentXrmPage.getAttribute("av_contactid").setRequiredLevel("required");
                        parentXrmPage.getControl("av_contactid").setVisible(false);
                        parentXrmPage.getAttribute("av_contactid").setValue(null);
                        parentXrmPage.ui.setFormNotification("Operation not allowed - Only available to 'TEP Chair' or 'Program Officer'", "WARNING", "noTep");
                        // 2119
                        canSave = false;
                    }
                }
                else {
                    // No TEP Chair neither Program Officer
                    parentXrmPage.getAttribute("av_contactid").setRequiredLevel("required");
                    parentXrmPage.getControl("av_contactid").setVisible(false);
                    parentXrmPage.getAttribute("av_contactid").setValue(null);
                    parentXrmPage.ui.setFormNotification("Configuration Error - 'TEP Chair' and 'Program Officer' not defined on 'Assignment Types'", "WARNING", "noTep");
                    // 2119
                    canSave = false;
                }
                break;
				
            case "Contracting Officer":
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
                        //

                    } else {
                        // 
                        parentXrmPage.getAttribute("av_contactid").setRequiredLevel("required");
                        parentXrmPage.getControl("av_contactid").setVisible(false);
                        parentXrmPage.getAttribute("av_contactid").setValue(null);
						parentXrmPage.ui.setFormNotification("Operation not allowed - Only available to the existing Contracting Officer, Contracting Branch Chief or members of team 'DRIVe - Contracting Officer'", "WARNING", "noCOfficer");//2556
                        // 2119
                        canSave = false;
                    }
                }
                else {
                    // No Contracting Branch Chief
                    parentXrmPage.getAttribute("av_contactid").setRequiredLevel("required");
                    parentXrmPage.getControl("av_contactid").setVisible(false);
                    parentXrmPage.getAttribute("av_contactid").setValue(null);
					parentXrmPage.ui.setFormNotification("Configuration Error - 'Contracting Officer' and 'Contracting Branch Chief' not defined on 'Assignment Types'", "WARNING", "noCOfficer");//2556
                    // 2119
                    canSave = false;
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
                        //


                    }
                    else {
                        // No Branch Chief
                        parentXrmPage.getAttribute("av_contactid").setRequiredLevel("required");
                        parentXrmPage.getControl("av_contactid").setVisible(false);
                        parentXrmPage.getAttribute("av_contactid").setValue(null);
                        parentXrmPage.ui.setFormNotification("Operation not allowed - Only available to 'Contracting Branch Chief'.", "WARNING", "noCChief");
                        // 2119
                        canSave = false;
                    }
                }
                else {
                    // No Contracting Branch Chief
                    parentXrmPage.getAttribute("av_contactid").setRequiredLevel("required");
                    parentXrmPage.getControl("av_contactid").setVisible(false);
                    parentXrmPage.getAttribute("av_contactid").setValue(null);
                    parentXrmPage.ui.setFormNotification("Configuration Error - 'Contracting Branch Chief' not defined on 'Assignment Types'", "WARNING", "noCChief");
                    // 2119
                    canSave = false;
                }
                break;
            case "Contract Specialist":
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
                    parentXrmPage.getAttribute("av_contactid").setRequiredLevel("required");
                    parentXrmPage.getControl("av_contactid").setVisible(false);
                    parentXrmPage.getAttribute("av_contactid").setValue(null);
                    parentXrmPage.ui.setFormNotification("Configuration Error - 'Contracting Branch Chief' and 'Contracting Officer' not defined on 'Assignment Types'", "WARNING", "noBrancOrOfficer");
                    canSave = false;
                } else {
                    if (contractingBranchChief.length > 0 || contractingOfficer.length > 0 || isContractSpecialist) {
                        parentXrmPage.ui.clearFormNotification("noBrancOrOfficer");
                        //

                    } else {
                        // 
                        parentXrmPage.getAttribute("av_contactid").setRequiredLevel("required");
                        parentXrmPage.getControl("av_contactid").setVisible(false);
                        parentXrmPage.getAttribute("av_contactid").setValue(null);
                        parentXrmPage.ui.setFormNotification("Operation not allowed - Only available to Contracting Branch Chief ,Contracting Officer or Contract Specialist", "WARNING", "noBrancOrOfficer");
                        // 2119
                        canSave = false;
                    }
                }

                break;
            default:


                break;
        }
    }
}

function CheckIfCanSave(formContext) {
    LoadFormContext(formContext);
    parentXrmPage.ui.clearFormNotification("badDomain");
    var saveType = null;
    if (formContext.getEventArgs() != null) {
        saveType = formContext.getEventArgs().getSaveMode();
        // 2508
        if (canSave) {
            var existingSubmissionAssignment = FetchRecordsWithFilter("av_workflowstepassignment", "filter=_av_assignmenttypeid_value eq '" +
                assignmentTypeId + "' and _av_submissionid_value eq '" +
                submissionId + "' and _av_contactid_value eq '" +
                parentXrmPage.getAttribute("av_contactid").getValue()[0].id + "'", ["av_workflowstepassignmentid"]);
            if (existingSubmissionAssignment.length > 0) {
                canSave = false;
                parentXrmPage.ui.setFormNotification("Contact has already been selected for this assignment type.", "WARNING", "dupAssignment");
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
        //  9484 - Validate email extension - Contacts saved in cache may bypass the filter
        if (canSave) {
            var selectedContactId = parentXrmPage.getAttribute("av_contactid").getValue()[0].id;
            var selectedContactRecord = FetchRecord("contact", selectedContactId, ["emailaddress1"]);
            var selectedDomain = selectedContactRecord["emailaddress1"].toLowerCase();
            if (selectedDomain.indexOf(".gov") == -1 && selectedDomain.indexOf(".mil") == -1) {
                canSave = false;
                parentXrmPage.ui.setFormNotification("Contact email domain not allowed.", "WARNING", "badDomain");
            } 
        }

        // END  9484
        if (!canSave) {
            // Prevent save if CANCEL selected
            if (saveType == 1 || saveType == 2 || saveType == 59 || saveType == 70) {
                // Save - Save_Close - Save_New - AutoSave
                formContext.getEventArgs().preventDefault();
            }
        }
    }
}

function checkIfAuthorized(formContext) {
    LoadFormContext(formContext);
    var saveType = null;
    if (formContext.getEventArgs() != null) {
        saveType = formContext.getEventArgs().getSaveMode();
        if (parentXrmPage.getAttribute("avtex_isauthorizedfederalemployeebadgedcontract") != null){
            var authorization = parentXrmPage.getAttribute("avtex_isauthorizedfederalemployeebadgedcontract").getValue();
            if (!authorization){
                if (saveType == 1 || saveType == 2 || saveType == 59 || saveType == 70) {
                    // Save - Save_Close - Save_New - AutoSave
                    formContext.getEventArgs().preventDefault();
                    alert("Assignment cannot be saved until authorization is confirmed for external user.");
                }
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