using Microsoft.Crm.Sdk.Messages;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Linq;

namespace COIAssessment
{
    public class COIAssessmentPlugin : IPlugin
    {
        #region Secure/Unsecure Configuration Setup
        private string _secureConfig = null;
        private string _unsecureConfig = null;

        public COIAssessmentPlugin(string unsecureConfig, string secureConfig)
        {
            _secureConfig = secureConfig;
            _unsecureConfig = unsecureConfig;
        }
        #endregion

        const string coiEntityName = "av_coiassessment";
        const string keypersonnelEntityName = "avtex_keypersonnel";
        const string keypersonnelCOIEntityName = "avtex_keypersonnelcoi";

        public void Execute(IServiceProvider serviceProvider)
        {
            ITracingService tracer = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
            IPluginExecutionContext context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
            IOrganizationServiceFactory factory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            IOrganizationService service = factory.CreateOrganizationService(context.UserId);

            try
            {
                tracer.Trace("Executing {2} stage {0} as user {1}", context.Stage, context.UserId, context.MessageName);
                Entity entity = (Entity)context.InputParameters["Target"];
                List<Entity> SmeList = new List<Entity>();
                var smeReviewStatus = "";
                var cofedStatus = "";
                var overallStatusValue = 0;
                int reviewerType = 0;
                string reviewerName = "";

                if (context.Stage == (int)PluginStages.PreOperation && (context.MessageName == "Create" || context.MessageName == "Update"))
                {

                    tracer.Trace("PRE");
                    // When the change is made by the reviewer
                    if (entity.Contains("av_status") && entity["av_status"] != null)
                    {
                        tracer.Trace("Reviewer status change - STARTED");
                        smeReviewStatus = GetOptionSetValueLabel("av_coiassessment", "av_status", entity.GetAttributeValue<OptionSetValue>("av_status").Value, service);
                        // Synch with overall status
                        switch (smeReviewStatus)
                        {
                            case "No COI":
                                overallStatusValue = GetOptionSetValueValue("av_coiassessment", "avtex_overallstatus", "No Conflict", service);
                                break;
                            case "Potential COI":
                                overallStatusValue = GetOptionSetValueValue("av_coiassessment", "avtex_overallstatus", "Possible Conflict Of Interest", service);
                                break;
                                //case "Verified COI":
                                //    overallStatusValue = GetOptionSetValueValue("av_coiassessment", "avtex_overallstatus", "Verified Conflict Of Interest", service);
                                //    break;
                        }
                        if (overallStatusValue != 0)
                        {
                            entity["avtex_overallstatus"] = new OptionSetValue() { Value = overallStatusValue };
                            tracer.Trace("Reviewer status change - ENDED");
                        }

                    }
                    // When he change is made by CO-FED
                    if (entity.Contains("avtex_coicofedstatus") && entity["avtex_coicofedstatus"] != null)
                    {
                        tracer.Trace("COFED status change - STARTED");
                        cofedStatus = GetOptionSetValueLabel("av_coiassessment", "avtex_coicofedstatus", entity.GetAttributeValue<OptionSetValue>("avtex_coicofedstatus").Value, service);
                        // Synch with overall status
                        switch (cofedStatus)
                        {
                            case "No COI":
                                overallStatusValue = GetOptionSetValueValue("av_coiassessment", "avtex_overallstatus", "No Conflict", service);
                                break;
                            case "Waived COI":
                                overallStatusValue = GetOptionSetValueValue("av_coiassessment", "avtex_overallstatus", "Override Conflict", service);
                                break;
                            case "Verified COI":
                                overallStatusValue = GetOptionSetValueValue("av_coiassessment", "avtex_overallstatus", "Verified Conflict Of Interest", service);
                                break;
                        }
                        if (overallStatusValue != 0)
                        {
                            entity["avtex_overallstatus"] = new OptionSetValue() { Value = overallStatusValue };
                            tracer.Trace("COFED status change - ENDED");
                        }

                    }
                    // 2405 - Need to DUPLICATE fields for Viewing before Submission is accessible
                    if (context.MessageName == "Create")
                    {
                        if (entity.Contains("av_submissionid") && entity["av_submissionid"] != null)
                        {
                            Entity submission = service.Retrieve(entity.GetAttributeValue<EntityReference>("av_submissionid").LogicalName,
                                entity.GetAttributeValue<EntityReference>("av_submissionid").Id,
                                new ColumnSet(new string[] { "avtex_organizationid", "avtex_submissionid", "avtex_submittedon" }));
                            if (submission.Contains("avtex_organizationid"))
                            {
                                Entity account = service.Retrieve("account", submission.GetAttributeValue<EntityReference>("avtex_organizationid").Id, new ColumnSet(new string[] { "name" }));
                                entity["avtex_organization"] = account.GetAttributeValue<string>("name");
                            }
                            if (submission.Contains("avtex_submissionid"))
                            {
                                entity["avtex_submissionuniqueid"] = submission.GetAttributeValue<string>("avtex_submissionid");
                            }
                            if (submission.Contains("avtex_submittedon"))
                            {
                                entity["avtex_submitteddate"] = submission.GetAttributeValue<DateTime>("avtex_submittedon");
                            }
                        }
                    }
                    // END 2405
                    // 9118
                    if (context.MessageName == "Update")
                    {
                        if (smeReviewStatus != "" && smeReviewStatus == "No Conflict") // as per Matt - Teams 10/10/24
                        {
                            entity["avtex_datesigned"] = DateTime.UtcNow;
                            entity["avtex_signature"] = new EntityReference() { LogicalName = "systemuser", Id = context.InitiatingUserId };
                        }
                        // end 9118

                    }

                    //4687
                    if (context.MessageName == "Create")
                    {
                        tracer.Trace("Begin COI Assessment - Clone COI");
                        if (entity.Contains("av_submissionid") && entity["av_submissionid"] != null)
                        {
                            tracer.Trace("Getting Submission Record");

                            Entity submission = service.Retrieve(entity.GetAttributeValue<EntityReference>("av_submissionid").LogicalName,
                                entity.GetAttributeValue<EntityReference>("av_submissionid").Id,
                                new ColumnSet(new string[] { "avtex_solicitationtype", "avtex_proposaltype", "avtex_whitepaper" }));

                            string solicitationType = null;
                            string proposalType = null;

                            tracer.Trace("Getting solicitation type");
                            if (submission.Contains("avtex_solicitationtype") && submission["avtex_solicitationtype"] != null)
                            {
                                solicitationType = GetOptionSetValueLabel("av_submission", "avtex_solicitationtype", submission.GetAttributeValue<OptionSetValue>("avtex_solicitationtype").Value, service);
                                tracer.Trace("Solicitation Type: {0}", solicitationType);
                            }

                            tracer.Trace("Getting proposal type");
                            if (submission.Contains("avtex_proposaltype") && submission["avtex_proposaltype"] != null)
                            {
                                proposalType = GetOptionSetValueLabel("av_submission", "avtex_proposaltype", submission.GetAttributeValue<OptionSetValue>("avtex_proposaltype").Value, service);
                                tracer.Trace("Proposal Type: {0}", proposalType);
                            }

                            tracer.Trace("Checking white paper");
                            if (submission.Contains("avtex_whitepaper") && submission["avtex_whitepaper"] != null)
                            {
                                tracer.Trace("Submission has a whitepaper");
                                if (solicitationType == "EZ-BAA" && proposalType == "Full Proposal")
                                {
                                    tracer.Trace("Submission solicitation and proposal types match");


                                    FilterExpression filter = new FilterExpression();

                                    string[] COIColumns = { "av_status", "av_notes", "avtex_overallstatus", "avtex_coicofedstatus", "avtex_reasonforoverridestatus", "statecode", "statuscode" };

                                    filter.FilterOperator = LogicalOperator.And;
                                    if (entity.Contains("av_userid"))
                                    {
                                        EntityReference user = (EntityReference)entity["av_userid"];
                                        filter.AddCondition("av_userid", ConditionOperator.Equal, user.Id);
                                    }
                                    else if (entity.Contains("av_contactid"))
                                    {
                                        EntityReference contact = (EntityReference)entity["av_contactid"];
                                        filter.AddCondition("av_contactid", ConditionOperator.Equal, contact.Id);
                                    }
                                    filter.AddCondition("av_submissionid", ConditionOperator.Equal, submission.Id);

                                    tracer.Trace("Looking for old COI Assessments");
                                    List<Entity> oldCOIRecords = FetchMultipleRecords("av_coiassessment", filter, new ColumnSet(COIColumns), service);

                                    if (oldCOIRecords.Count > 0)
                                    {
                                        tracer.Trace("Old COI Assesment matches found");
                                        if (oldCOIRecords[0].Contains("av_status") == true && oldCOIRecords[0]["av_status"] != null)
                                        {
                                            entity["av_status"] = new OptionSetValue(oldCOIRecords[0].GetAttributeValue<OptionSetValue>("av_status").Value);
                                            entity["av_notes"] = oldCOIRecords[0].GetAttributeValue<string>("av_notes");
                                            entity["avtex_overallstatus"] = new OptionSetValue(oldCOIRecords[0].GetAttributeValue<OptionSetValue>("avtex_overallstatus").Value);
                                            if (oldCOIRecords[0].Contains("avtex_coicofedstatus") == true && oldCOIRecords[0]["avtex_coicofedstatus"] != null)
                                            {
                                                entity["avtex_coicofedstatus"] = new OptionSetValue(oldCOIRecords[0].GetAttributeValue<OptionSetValue>("avtex_coicofedstatus").Value);
                                            }
                                            entity["avtex_reasonforoverridestatus"] = oldCOIRecords[0].GetAttributeValue<string>("avtex_reasonforoverridestatus");
                                            entity["statecode"] = new OptionSetValue(oldCOIRecords[0].GetAttributeValue<OptionSetValue>("statecode").Value); //Status
                                            entity["statuscode"] = new OptionSetValue(oldCOIRecords[0].GetAttributeValue<OptionSetValue>("statuscode").Value); //Status reason

                                            tracer.Trace("Transferred Old COI Assesment fields to this COI Assesment record");
                                        }
                                    }
                                    else
                                    {
                                        tracer.Trace("No old COI Assesment matches found");
                                    }
                                }
                            }
                        }
                        tracer.Trace("End COI Assessment - Clone COI");
                    }
                    //END 4687
                }

                if (context.Stage == (int)PluginStages.PostOperation && (context.MessageName == "Create" || context.MessageName == "Update"))
                {
                    tracer.Trace("POST");
                    EntityReference user = new EntityReference();
                    EntityReference contactObject = new EntityReference();
                    Entity preimage = new Entity();
                    if (context.MessageName == "Update")
                    {
                        preimage = (from x in context.PreEntityImages
                                    select x.Value).FirstOrDefault();
                    }
                    // Populate user object
                    if (entity.Contains("av_userid") && entity["av_userid"] != null)
                    {
                        user = (EntityReference)entity["av_userid"];
                    }
                    else if (preimage.Contains("av_userid") && preimage["av_userid"] != null)
                    {
                        user = (EntityReference)preimage["av_userid"];
                    }
                    // Populate contact object
                    if (entity.Contains("av_contactid") && entity["av_contactid"] != null)
                    {
                        contactObject = (EntityReference)entity["av_contactid"];
                    }
                    else if (preimage.Contains("av_contactid") && preimage["av_contactid"] != null)
                    {
                        contactObject = (EntityReference)preimage["av_contactid"];
                    }
                    if (user.Id != Guid.Empty)
                    {
                        tracer.Trace("Processing User: {0}", user.Id);
                        reviewerName = service.Retrieve("systemuser", user.Id, new ColumnSet(new string[] { "fullname" })).GetAttributeValue<string>("fullname");
                    }
                    if (contactObject.Id != Guid.Empty)
                    {
                        tracer.Trace("Processing contact: {0}", contactObject.Id);
                        reviewerName = service.Retrieve("contact", contactObject.Id, new ColumnSet(new string[] { "fullname" })).GetAttributeValue<string>("fullname");
                        reviewerType = GetOptionSetValueValue("av_workflowstepassignment", "avtex_reviewertype", "External", service);
                    }
                    //


                    if (user.Id != Guid.Empty)
                    {
                        tracer.Trace("Internal Reviewer");

                        var parentSubmission = new EntityReference();

                        if (context.MessageName == "Update")
                        {
                            tracer.Trace("This should run under sys admin role");

                            //   
                            if (!entity.Contains("av_submissionid") || entity.GetAttributeValue<EntityReference>("av_submissionid") == null)
                            {
                                parentSubmission = preimage.GetAttributeValue<EntityReference>("av_submissionid");
                            }
                            else
                            {
                                parentSubmission = entity.GetAttributeValue<EntityReference>("av_submissionid");
                            }
                            // Verify user access
                            // 5261 - Refactor CO Verification
                            var isAuthorizedUser = false;
                            FilterExpression filterCOfficer = new FilterExpression();
                            filterCOfficer.AddCondition("statecode", ConditionOperator.Equal, 0);
                            filterCOfficer.AddCondition("av_name", ConditionOperator.Equal, "Contracting Officer");
                            var contractingOfficerType = FetchMultipleRecords("av_assignmenttype", filterCOfficer, new ColumnSet(false), service).FirstOrDefault();
                            if (contractingOfficerType != null)
                            {


                                if (user.Id != Guid.Empty && context.UserId == user.Id)
                                {
                                    isAuthorizedUser = true; // each user is authorized to edit its own record
                                }
                                // Verify that calling user is a Contracting Officer
                                FilterExpression filterVerifyCOfficer = new FilterExpression();
                                filterVerifyCOfficer.AddCondition("av_assignmenttypeid", ConditionOperator.Equal, contractingOfficerType.Id);
                                filterVerifyCOfficer.AddCondition("av_assignedtouserid", ConditionOperator.Equal, context.UserId);
                                var userAsContractingOfficer = FetchMultipleRecords("av_workflowstepassignment", filterVerifyCOfficer, new ColumnSet(false), service).FirstOrDefault();
                                if (userAsContractingOfficer != null)
                                {
                                    isAuthorizedUser = true;// calling user is a Contracting Officer
                                }
                            }
                            // end 5261

                            // 1661 - Since we need to share a BAA Technical Review with a user who has no read privileges on them, we need to open the door
                            // to a sys admin user - See registration for Update/Post step in this plugin
                            if (!isAuthorizedUser)
                            {
                                // get system Administrator role
                                FilterExpression filterSysAdmin = new FilterExpression();
                                filterSysAdmin.AddCondition("name", ConditionOperator.Equal, "System Administrator");
                                var roleName = FetchMultipleRecords("role", filterSysAdmin, new ColumnSet(false), service).FirstOrDefault();
                                if (roleName != null)
                                {
                                    FilterExpression filterImpersonator = new FilterExpression();
                                    filterImpersonator.AddCondition("roleid", ConditionOperator.Equal, roleName.Id);
                                    filterImpersonator.AddCondition("systemuserid", ConditionOperator.Equal, context.UserId);
                                    var hasSysAdmin = FetchMultipleRecords("systemuserroles", filterImpersonator, new ColumnSet(false), service).FirstOrDefault();
                                    if (hasSysAdmin != null)
                                    {
                                        isAuthorizedUser = true;
                                    }
                                }
                            }

                            // end 1661
                            if (!isAuthorizedUser)
                            {
                                throw new Exception("COI Assessment can only be modified by the reviewer / Contracting Officer or a system administrator.");
                            }
                        }
                        else
                        {
                            parentSubmission = entity.GetAttributeValue<EntityReference>("av_submissionid");
                            //if (entity.Contains("av_userid") && entity["av_userid"] != null)
                            //{
                            //    user = (EntityReference)entity["av_userid"];
                            //}
                        }
                        // 3349 / 3350 Handle cases when the SubmissionAssignment has not yet been created
                        if (user.Id != Guid.Empty && context.MessageName == "Update" && entity.Contains("avtex_overallstatus") && entity["avtex_overallstatus"] != null)
                        {
                            smeReviewStatus = GetOptionSetValueLabel("av_coiassessment", "avtex_overallstatus", entity.GetAttributeValue<OptionSetValue>("avtex_overallstatus").Value, service);
                            if (smeReviewStatus == "No Conflict" || smeReviewStatus == "Override Conflict")
                            {
                                tracer.Trace("No SubmissionAssignment Check");
                                FilterExpression filterAssignment = new FilterExpression();
                                filterAssignment.AddCondition("av_assignedtouserid", ConditionOperator.Equal, user.Id);
                                filterAssignment.AddCondition("av_submissionid", ConditionOperator.Equal, parentSubmission.Id);
                                filterAssignment.AddCondition("statecode", ConditionOperator.Equal, 0);
                                var noSubmissionAssignment = FetchMultipleRecords("av_workflowstepassignment", filterAssignment, new ColumnSet(false), service).FirstOrDefault();
                                if (noSubmissionAssignment == null)
                                {
                                    FilterExpression filterAbstractAssignment = new FilterExpression();
                                    filterAbstractAssignment.AddCondition("ownerid", ConditionOperator.Equal, user.Id);
                                    filterAbstractAssignment.AddCondition("regardingobjectid", ConditionOperator.Equal, parentSubmission.Id);
                                    var abstractAssignmentRecord = FetchMultipleRecords("avtex_abstractassignment", filterAbstractAssignment, new ColumnSet(new string[] { "subject" }), service).FirstOrDefault();
                                    if (abstractAssignmentRecord != null)
                                    {
                                        string assignmentTypeName = "";
                                        if (abstractAssignmentRecord.GetAttributeValue<string>("subject").IndexOf("Contract Specialist") >= 0)
                                        {
                                            assignmentTypeName = "Contract Specialist";
                                        }
                                        else if (abstractAssignmentRecord.GetAttributeValue<string>("subject").IndexOf("Contracting Officer") >= 0)
                                        {
                                            assignmentTypeName = "Contracting Officer";
                                        }
                                        if (!string.IsNullOrEmpty(assignmentTypeName))
                                        {
                                            // Find submission assignment type
                                            FilterExpression filterAssType = new FilterExpression();
                                            filterAssType.AddCondition("av_name", ConditionOperator.Equal, assignmentTypeName);
                                            filterAssType.AddCondition("statecode", ConditionOperator.Equal, 0);
                                            var driveAssignmentType = FetchMultipleRecords("av_assignmenttype", filterAssType, new ColumnSet(false), service).FirstOrDefault();
                                            if (driveAssignmentType != null)
                                            {
                                                // Create Submission Assignment
                                                tracer.Trace("About to create Submission Assinment from COI");
                                                Entity newDriveSubmissionAssignment = new Entity("av_workflowstepassignment");
                                                newDriveSubmissionAssignment["av_submissionid"] = new EntityReference()
                                                {
                                                    LogicalName = "av_submission",
                                                    Id = parentSubmission.Id
                                                };
                                                newDriveSubmissionAssignment["av_name"] = assignmentTypeName;
                                                newDriveSubmissionAssignment["av_assignedtouserid"] = new EntityReference()
                                                {
                                                    LogicalName = "systemuser",
                                                    Id = user.Id
                                                };
                                                newDriveSubmissionAssignment["av_assignmenttypeid"] = new EntityReference()
                                                {
                                                    LogicalName = "av_assignmenttype",
                                                    Id = driveAssignmentType.Id
                                                };
                                                service.Create(newDriveSubmissionAssignment);
                                                tracer.Trace("SubmissionAssignment type {0} created", assignmentTypeName);
                                            }


                                        }

                                    }

                                }

                            }
                        }
                        // end 3349/3350
                        //Task730 - if (entity.Contains("av_status")) 
                        if (entity.Contains("avtex_overallstatus") && entity["avtex_overallstatus"] != null)
                        {
                            tracer.Trace("avtex_overallstatus");
                            //Task730 - smeReviewStatus = GetOptionSetValueLabel("av_coiassessment", "av_status", entity.GetAttributeValue<OptionSetValue>("av_status").Value, service);
                            smeReviewStatus = GetOptionSetValueLabel("av_coiassessment", "avtex_overallstatus", entity.GetAttributeValue<OptionSetValue>("avtex_overallstatus").Value, service);
                            tracer.Trace("Overall Status: {0}", smeReviewStatus);
                            //Task730 - if (smeReviewStatus == "No COI" || smeReviewStatus == "Potential COI")


                            var contact = new EntityReference();
                            if (entity.Contains("av_contactid") && entity["av_contactid"] != null)
                            {
                                contact = (EntityReference)entity["av_contactid"];
                            }
                            else if (preimage.Contains("av_contactid") && preimage["av_contactid"] != null)
                            {
                                contact = (EntityReference)preimage["av_contactid"];
                            }
                            //
                            if (smeReviewStatus == "No Conflict" || smeReviewStatus == "Possible Conflict Of Interest")
                            {
                                tracer.Trace("SME Review Routine");
                                // Find all SME Reviews
                                // If assigned to a User
                                if (user.Id != Guid.Empty)
                                {
                                    FilterExpression filterByUser = new FilterExpression();
                                    filterByUser.AddCondition("statecode", ConditionOperator.Equal, 0);
                                    filterByUser.AddCondition("av_userid", ConditionOperator.Equal, user.Id);
                                    filterByUser.AddCondition("av_submissionid", ConditionOperator.Equal, parentSubmission.Id);
                                    SmeList = FetchMultipleRecords("av_submissionreview", filterByUser, new ColumnSet(false), service);
                                }
                                else if (contact.Id != Guid.Empty)
                                {
                                    // If assigned to a contact
                                    FilterExpression filterByContact = new FilterExpression();
                                    filterByContact.AddCondition("statecode", ConditionOperator.Equal, 0);
                                    filterByContact.AddCondition("av_contactid", ConditionOperator.Equal, contact.Id);
                                    filterByContact.AddCondition("av_submissionid", ConditionOperator.Equal, parentSubmission.Id);
                                    SmeList = FetchMultipleRecords("av_submissionreview", filterByContact, new ColumnSet(false), service);
                                }
                                EntityReference smeStatus = new EntityReference("av_submissionreviewstatus");
                                FilterExpression filterSmeStatus = new FilterExpression();
                                filterSmeStatus.AddCondition("statecode", ConditionOperator.Equal, 0);
                                //Task730 - if (smeReviewStatus == "No COI")
                                if (smeReviewStatus == "No Conflict")
                                {
                                    filterSmeStatus.AddCondition("av_name", ConditionOperator.Equal, "In Progress");
                                }
                                //Task730 - else if (smeReviewStatus == "Potential COI")
                                else if (smeReviewStatus == "Possible Conflict Of Interest")
                                {
                                    filterSmeStatus.AddCondition("av_name", ConditionOperator.Equal, "Pending COI");
                                }
                                var newSmeReviewStatus = FetchMultipleRecords("av_submissionreviewstatus", filterSmeStatus, new ColumnSet(false), service).FirstOrDefault();
                                if (newSmeReviewStatus != null)
                                {
                                    smeStatus.Id = newSmeReviewStatus.Id;
                                    foreach (var singleSmeReview in SmeList)
                                    {
                                        Entity changedSmeReview = new Entity("av_submissionreview");
                                        changedSmeReview.Id = singleSmeReview.Id;
                                        changedSmeReview["av_submissionreviewstatusid"] = smeStatus;
                                        service.Update(changedSmeReview);
                                        tracer.Trace("SME Review Updated");
                                    }
                                }
                            }
                            // Traverse Submission assignments for associated user to current COI Assessment  
                            if (user.Id != Guid.Empty)
                            {
                                if (smeReviewStatus == "No Conflict" || smeReviewStatus == "Override Conflict")
                                {
                                    tracer.Trace("Cleared COI");
                                    // get Reviewer connectionrole
                                    FilterExpression filterConnectionRole = new FilterExpression();
                                    filterConnectionRole.AddCondition("name", ConditionOperator.Equal, "Reviewer");
                                    var reviewerConnectionRole = FetchMultipleRecords("connectionrole", filterConnectionRole, new ColumnSet(false), service).FirstOrDefault();
                                    // Get "TEP Reviewer" lookup value
                                    FilterExpression filterTepReviewerOnly = new FilterExpression();
                                    filterTepReviewerOnly.AddCondition("statecode", ConditionOperator.Equal, 0);
                                    filterTepReviewerOnly.AddCondition("av_name", ConditionOperator.Equal, "TEP Reviewer");
                                    var tepReviewerOnly = FetchMultipleRecords("av_assignmenttype", filterTepReviewerOnly, new ColumnSet(false), service).FirstOrDefault();

                                    // get all reviewer roles
                                    FilterExpression filterTEPReviewer = new FilterExpression();
                                    filterTEPReviewer.AddCondition("statecode", ConditionOperator.Equal, 0);
                                    // cost reviewers should have access as per #824, pbc,sseb, ssa #1614//  "Technical Review Observer" for #1702
                                    // 6373 added 3rd line for missing roles
                                    filterTEPReviewer.AddCondition("av_name", ConditionOperator.In, new string[] { "TEP Reviewer", "TEP Chair", "Cost Reviewer",
                                    "Sub-Cost Reviewer", "Program Branch Chief/Designee", "SSEB", "SSA", 
                                    "Contracting Officer", "Contracting Branch Chief", "Program Officer", "Contract Specialist", "SME"}); // 11153 remove--> "Technical Review Observer"
                                    //
                                    FilterExpression filterForConnections = new FilterExpression();
                                    filterForConnections.AddCondition("statecode", ConditionOperator.Equal, 0);
                                    filterForConnections.AddCondition("av_name", ConditionOperator.In, new string[] { "TEP Reviewer", "TEP Chair", "Cost Reviewer",
                                    "Sub-Cost Reviewer", "Program Branch Chief/Designee", "SSEB", "SSA",
                                    "Contracting Officer", "Contracting Branch Chief", "Program Officer", "Contract Specialist", "SME", "Technical Review Observer"}); // 11787 Make sure "Technical Review Observer" has access only
                                    //
                                    var tepReviewerId = FetchMultipleRecords("av_assignmenttype", filterTEPReviewer, new ColumnSet(false), service); // recordset for BAA Tech Review document creation
                                    var rolesForTechDocConnection = FetchMultipleRecords("av_assignmenttype", filterForConnections, new ColumnSet(false), service);
                                    //
                                    if (tepReviewerId.Count() > 0)
                                    {
                                        //tracer.Trace("TEP Reviewer");
                                        FilterExpression filterAssignment = new FilterExpression();
                                        filterAssignment.AddCondition("av_assignedtouserid", ConditionOperator.Equal, user.Id);
                                        filterAssignment.AddCondition("av_submissionid", ConditionOperator.Equal, parentSubmission.Id);
                                        Guid[] reviewerIds = new Guid[tepReviewerId.Count()];
                                        for (var i = 0; i < tepReviewerId.Count(); i++)
                                        {
                                            reviewerIds[i] = tepReviewerId[i].Id;
                                        }

                                        filterAssignment.AddCondition(new ConditionExpression("av_assignmenttypeid", ConditionOperator.In, reviewerIds));
                                        filterAssignment.AddCondition("statecode", ConditionOperator.Equal, 0);
                                        var tepAssignment = FetchMultipleRecords("av_workflowstepassignment", filterAssignment, new ColumnSet(new string[] { "av_assignmenttypeid" }), service).FirstOrDefault();
                                        if (tepAssignment != null)
                                        {
                                            tracer.Trace("TEP Reviewer or TEP Chair Submission Assignment found or Technical Review Observer");
                                            // Create TEP Review record if it doesn't exist already
                                            FilterExpression filterExisting = new FilterExpression();
                                            filterExisting.AddCondition("statecode", ConditionOperator.Equal, 0);
                                            filterExisting.AddCondition("avtex_submissionid", ConditionOperator.Equal, parentSubmission.Id);
                                            filterExisting.AddCondition("ownerid", ConditionOperator.Equal, user.Id);
                                            var existingTEPReview = FetchMultipleRecords("avtex_baatechnicalreview", filterExisting, new ColumnSet(false), service).FirstOrDefault();
                                            if (existingTEPReview == null && tepAssignment.GetAttributeValue<EntityReference>("av_assignmenttypeid").Id == tepReviewerOnly.Id)
                                            {
                                                // 04/24/24
                                                Entity submissionEntity = service.Retrieve(parentSubmission.LogicalName, parentSubmission.Id, new ColumnSet(new string[] { "av_name" }));
                                                CreateBAATechnicalReview(submissionEntity, user.Id, reviewerName, service, tracer);
                                            }
                                            // END TEP REVIEW creation
                                          
                                        }
                                    }
                                    if (rolesForTechDocConnection.Count() > 0)
                                    {
                                        // loop thru Technical Proposals to create connection if it doesn't exist
                                        FilterExpression filterTechProposal = new FilterExpression();
                                        filterTechProposal.AddCondition("avtex_submissionid", ConditionOperator.Equal, parentSubmission.Id);
                                        filterTechProposal.AddCondition("statecode", ConditionOperator.Equal, 0);
                                        var technicalProposals = FetchMultipleRecords("avtex_technicaldocument", filterTechProposal, new ColumnSet(false), service);
                                        tracer.Trace("About to create TEP Connections");
                                        foreach (var singleProposal in technicalProposals)
                                        {
                                            // first check if the connection already exist
                                            var alreadyConnected = false;
                                            FilterExpression filterConnection = new FilterExpression();
                                            filterConnection.AddCondition("record1id", ConditionOperator.Equal, singleProposal.Id);
                                            filterConnection.AddCondition("record2id", ConditionOperator.Equal, user.Id);
                                            if (reviewerConnectionRole != null)
                                            {
                                                filterConnection.AddCondition("record2roleid", ConditionOperator.Equal, reviewerConnectionRole.Id);
                                            }
                                            var oldConnection = FetchMultipleRecords("connection", filterConnection, new ColumnSet(false), service).FirstOrDefault();
                                            if (oldConnection != null)
                                            {
                                                alreadyConnected = true;
                                            }
                                            if (!alreadyConnected)
                                            //
                                            {
                                                Entity newConnection = new Entity("connection");
                                                newConnection["record1id"] = new EntityReference() { LogicalName = singleProposal.LogicalName, Id = singleProposal.Id };
                                                newConnection["record2id"] = user;
                                                if (reviewerConnectionRole != null)
                                                {
                                                    newConnection["record2roleid"] = new EntityReference() { LogicalName = reviewerConnectionRole.LogicalName, Id = reviewerConnectionRole.Id };
                                                }
                                                service.Create(newConnection);
                                            }
                                        }
                                    }
                                    // Contracting Officer Processing
                                    // Get "TEP Chair" lookup value
                                    FilterExpression filterTEPChair = new FilterExpression();
                                    filterTEPChair.AddCondition("statecode", ConditionOperator.Equal, 0);
                                    filterTEPChair.AddCondition("av_name", ConditionOperator.In, new string[] { "Contracting Officer", "Cost Reviewer", "Sub-Cost Reviewer",
                                "Contracting Branch Chief", "Contract Specialist"});
                                    var tepChairId = FetchMultipleRecords("av_assignmenttype", filterTEPChair, new ColumnSet(false), service);
                                    //
                                    if (tepChairId.Count() > 0)
                                    {
                                        tracer.Trace("Contracting Officer");
                                        FilterExpression filterAssignment = new FilterExpression();
                                        filterAssignment.AddCondition("av_assignedtouserid", ConditionOperator.Equal, user.Id);
                                        filterAssignment.AddCondition("av_submissionid", ConditionOperator.Equal, parentSubmission.Id);
                                        Guid[] costReviewerIds = new Guid[tepChairId.Count()];
                                        for (var i = 0; i < tepChairId.Count(); i++)
                                        {
                                            costReviewerIds[i] = tepChairId[i].Id;
                                        }

                                        filterAssignment.AddCondition(new ConditionExpression("av_assignmenttypeid", ConditionOperator.In, costReviewerIds));
                                        filterAssignment.AddCondition("statecode", ConditionOperator.Equal, 0);
                                        var tepAssignment = FetchMultipleRecords("av_workflowstepassignment", filterAssignment, new ColumnSet(false), service).FirstOrDefault();
                                        if (tepAssignment != null)
                                        {
                                            tracer.Trace("Contracting Officer/Sub-Cost Reviewer Submission Assignment found");
                                            // create TEP Review record if it doesn't exist already
                                            // loop thru Technical Proposals to create connection if it doesn't exist
                                            FilterExpression filterTechProposal = new FilterExpression();
                                            filterTechProposal.AddCondition("avtex_submissionid", ConditionOperator.Equal, parentSubmission.Id);
                                            filterTechProposal.AddCondition("statecode", ConditionOperator.Equal, 0);
                                            var costProposals = FetchMultipleRecords("avtex_costproposal", filterTechProposal, new ColumnSet(false), service);
                                            tracer.Trace("About to create Contracting Officer Connections");
                                            foreach (var singleCostProposal in costProposals)
                                            {
                                                // first check if the connection already exist
                                                var alreadyConnectedChair = false;
                                                FilterExpression filterChairConnection = new FilterExpression();
                                                filterChairConnection.AddCondition("record1id", ConditionOperator.Equal, singleCostProposal.Id);
                                                filterChairConnection.AddCondition("record2id", ConditionOperator.Equal, user.Id);
                                                if (reviewerConnectionRole != null)
                                                {
                                                    filterChairConnection.AddCondition("record2roleid", ConditionOperator.Equal, reviewerConnectionRole.Id);
                                                }
                                                var oldChairConnection = FetchMultipleRecords("connection", filterChairConnection, new ColumnSet(false), service).FirstOrDefault();
                                                if (oldChairConnection != null)
                                                {
                                                    alreadyConnectedChair = true;
                                                }
                                                if (!alreadyConnectedChair)
                                                //
                                                {
                                                    Entity newChairConnection = new Entity("connection");
                                                    newChairConnection["record1id"] = new EntityReference() { LogicalName = singleCostProposal.LogicalName, Id = singleCostProposal.Id };
                                                    newChairConnection["record2id"] = user;
                                                    if (reviewerConnectionRole != null)
                                                    {
                                                        newChairConnection["record2roleid"] = new EntityReference() { LogicalName = reviewerConnectionRole.LogicalName, Id = reviewerConnectionRole.Id };
                                                    }
                                                    service.Create(newChairConnection);
                                                }
                                            }
                                        }
                                    }
                                    // end Contracting Officer
                                    // 2290
                                    List<RoleProcessPair> roleList = new List<RoleProcessPair>();
                                    roleList.Add(new RoleProcessPair()
                                    {
                                        SubmissionType = "EZ BAA (Abstract)",
                                        EntityName = "avtex_abstracttechnicalreview",
                                        Suffix = "Abstract Review"
                                    });
                                    roleList.Add(new RoleProcessPair()
                                    {
                                        SubmissionType = "EZ BAA (Full Proposal)",
                                        EntityName = "avtex_fullproposaltechnicalreview",
                                        Suffix = "Full Proposal Review"
                                    });

                                    // 2274
                                    // 5261 Removed deprecated persona
                                    Entity associatedSubmission = service.Retrieve(parentSubmission.LogicalName, parentSubmission.Id, new ColumnSet(new string[] { "av_name", "av_submissiontypeid" }));
                                    Entity parentSubmissionType = service.Retrieve("av_submissiontype", associatedSubmission.GetAttributeValue<EntityReference>("av_submissiontypeid").Id, new ColumnSet(new string[] { "av_name" }));
                                    var roleIndex = roleList.FindIndex(x => x.SubmissionType == parentSubmissionType.GetAttributeValue<string>("av_name"));
                                    if (roleIndex != -1)
                                    {
                                        // find roles 
                                        FilterExpression filterRoleAbstract = new FilterExpression();
                                        filterRoleAbstract.AddCondition("statecode", ConditionOperator.Equal, 0);
                                        filterRoleAbstract.AddCondition("av_name", ConditionOperator.In, new string[] { "Program Branch Chief/Designee", "Program Officer", "SME" });
                                        List<Entity> roleAbstractList = FetchMultipleRecords("av_assignmenttype", filterRoleAbstract, new ColumnSet(false), service);
                                        // Loop thru submission assignments
                                        foreach (var singleAssignmentType in roleAbstractList)
                                        {
                                            FilterExpression filterAbstractAssignment = new FilterExpression();
                                            filterAbstractAssignment.AddCondition("av_assignedtouserid", ConditionOperator.Equal, user.Id);
                                            filterAbstractAssignment.AddCondition("av_submissionid", ConditionOperator.Equal, parentSubmission.Id);
                                            Guid[] abstractreviewerIds = new Guid[roleAbstractList.Count];
                                            for (var i = 0; i < roleAbstractList.Count; i++)
                                            {
                                                abstractreviewerIds[i] = roleAbstractList[i].Id;
                                            }
                                            filterAbstractAssignment.AddCondition(new ConditionExpression("av_assignmenttypeid", ConditionOperator.In, abstractreviewerIds));
                                            filterAbstractAssignment.AddCondition("statecode", ConditionOperator.Equal, 0);
                                            var absAssignment = FetchMultipleRecords("av_workflowstepassignment", filterAbstractAssignment, new ColumnSet(new string[] { "av_assignmenttypeid", "av_name" }), service).FirstOrDefault();

                                            if (absAssignment != null)
                                            {
                                                tracer.Trace("Processing submission assignment type: {0}", absAssignment["av_name"]);
                                                // Create Abstract Review record if it doesn't exist already
                                                FilterExpression filterExisting = new FilterExpression();
                                                filterExisting.AddCondition("statecode", ConditionOperator.Equal, 0);
                                                filterExisting.AddCondition("avtex_submissionid", ConditionOperator.Equal, parentSubmission.Id);
                                                filterExisting.AddCondition("ownerid", ConditionOperator.Equal, user.Id);
                                                var existingAbstractReview = FetchMultipleRecords(roleList[roleIndex].EntityName, filterExisting, new ColumnSet(false), service).FirstOrDefault();
                                                if (existingAbstractReview == null)
                                                {
                                                    tracer.Trace("New Review needed");
                                                    var submissionName = associatedSubmission.GetAttributeValue<string>("av_name");
                                                    Entity newAbstractreview = new Entity(roleList[roleIndex].EntityName);
                                                    newAbstractreview["avtex_submissionid"] = associatedSubmission.ToEntityReference();
                                                    newAbstractreview["avtex_name"] = string.Format("{0} - {1}", roleList[roleIndex].Suffix, submissionName);
                                                    newAbstractreview["ownerid"] = new EntityReference() { LogicalName = "systemuser", Id = user.Id };
                                                    newAbstractreview["avtex_reviewername"] = reviewerName;
                                                    Guid newAbstractReviewId = service.Create(newAbstractreview);
                                                    tracer.Trace("New TechReview created ({0})", newAbstractReviewId);

                                                }
                                                // END REVIEW creation
                                            }
                                        }
                                        // Ensure that PGBCH/Designee has read-only access to all abstract tech reviews
                                        FilterExpression filterPbd = new FilterExpression();
                                        filterPbd.AddCondition("statecode", ConditionOperator.Equal, 0);
                                        filterPbd.AddCondition("av_name", ConditionOperator.Equal, "Program Branch Chief/Designee");
                                        Entity rolePbd = FetchMultipleRecords("av_assignmenttype", filterPbd, new ColumnSet(false), service).FirstOrDefault();
                                        if (rolePbd != null)
                                        {
                                            FilterExpression filterAbstractAssignmentPbd = new FilterExpression();
                                            filterAbstractAssignmentPbd.AddCondition("av_assignedtouserid", ConditionOperator.Equal, user.Id);
                                            filterAbstractAssignmentPbd.AddCondition("av_submissionid", ConditionOperator.Equal, parentSubmission.Id);
                                            filterAbstractAssignmentPbd.AddCondition("av_assignmenttypeid", ConditionOperator.Equal, rolePbd.Id);
                                            filterAbstractAssignmentPbd.AddCondition("statecode", ConditionOperator.Equal, 0);
                                            var absAssignmentPbd = FetchMultipleRecords("av_workflowstepassignment", filterAbstractAssignmentPbd, new ColumnSet(new string[] { "av_assignmenttypeid", "av_name" }), service).FirstOrDefault();
                                            if (absAssignmentPbd != null)
                                            {
                                                //
                                                FilterExpression filterAllAbstract = new FilterExpression();
                                                filterAllAbstract.AddCondition("avtex_submissionid", ConditionOperator.Equal, parentSubmission.Id);
                                                filterAllAbstract.AddCondition("statecode", ConditionOperator.Equal, 0);
                                                List<Entity> abstractList = FetchMultipleRecords("avtex_abstracttechnicalreview", filterAllAbstract, new ColumnSet(false), service);
                                                foreach (var singleAbstract in abstractList)
                                                {
                                                    tracer.Trace("Connecting abstract {0} at {1}", singleAbstract.Id, DateTime.Now);
                                                    PrincipalAccess userAccess = new PrincipalAccess();
                                                    userAccess.Principal = new EntityReference() { LogicalName = "systemuser", Id = user.Id };
                                                    userAccess.AccessMask = AccessRights.ReadAccess;
                                                    GrantAccessRequest accessRequest = new GrantAccessRequest();
                                                    accessRequest.PrincipalAccess = userAccess;
                                                    accessRequest.Target = new EntityReference() { LogicalName = "avtex_abstracttechnicalreview", Id = singleAbstract.Id };
                                                    service.Execute(accessRequest);
                                                }
                                            }
                                        }
                                    }
                                    // end 2274
                                }
                            }
                            // 1661
                            if (user.Id != Guid.Empty && context.MessageName == "Update")
                            {
                                if (smeReviewStatus == "No Conflict" || smeReviewStatus == "Override Conflict")
                                {
                                    // check assignment type
                                    // get all reviewer roles
                                    FilterExpression filterNonTech = new FilterExpression();
                                    filterNonTech.AddCondition("statecode", ConditionOperator.Equal, 0);
                                    // As per 2282 - Removed "Technical Review Observer", "TEP Reviewer"
                                    filterNonTech.AddCondition("av_name", ConditionOperator.In,
                                        new string[] { "Program Branch Chief/Designee", "SSEB", "SSA", "TEP Chair", "Contracting Officer", "Program Officer",
                                        "Contracting Branch Chief", "SSEB", "SSA" });//Technical Review Observer 1702// 2120 added TEP Chair
                                    var nonTechReviewers = FetchMultipleRecords("av_assignmenttype", filterNonTech, new ColumnSet(false), service);
                                    // match existing submission assignments
                                    if (nonTechReviewers.Count() > 0)
                                    {
                                        tracer.Trace("Non technical Reviewer");
                                        FilterExpression filterAssignment = new FilterExpression();
                                        filterAssignment.AddCondition("av_assignedtouserid", ConditionOperator.Equal, user.Id);
                                        filterAssignment.AddCondition("av_submissionid", ConditionOperator.Equal, parentSubmission.Id);
                                        Guid[] nonTechAssignmentTypes = new Guid[nonTechReviewers.Count()];
                                        for (var i = 0; i < nonTechReviewers.Count(); i++)
                                        {
                                            nonTechAssignmentTypes[i] = nonTechReviewers[i].Id;
                                        }

                                        filterAssignment.AddCondition(new ConditionExpression("av_assignmenttypeid", ConditionOperator.In, nonTechAssignmentTypes));
                                        filterAssignment.AddCondition("statecode", ConditionOperator.Equal, 0);
                                        var nonTechAssignment = FetchMultipleRecords("av_workflowstepassignment", filterAssignment, new ColumnSet(new string[] { "av_assignmenttypeid" }), service).FirstOrDefault();
                                        if (nonTechAssignment != null)
                                        {
                                            // traverse existing BAATechnical Reviews & share
                                            tracer.Trace("About to share BAA tech reviews");
                                            ShareBAATechnicalReviews(parentSubmission.Id, new EntityReference() { LogicalName = "systemuser", Id = user.Id }, service, tracer);// 1661
                                        }
                                    }
                                    // 1814 & 1562 - Finally share submission with user since COI cleared
                                    // Share submission record
                                    PrincipalAccess userAccess = new PrincipalAccess();
                                    userAccess.Principal = new EntityReference() { LogicalName = "systemuser", Id = user.Id };
                                    userAccess.AccessMask = AccessRights.ReadAccess | AccessRights.WriteAccess | AccessRights.AppendAccess | AccessRights.AppendToAccess;
                                    GrantAccessRequest accessRequest = new GrantAccessRequest();
                                    accessRequest.PrincipalAccess = userAccess;
                                    accessRequest.Target = parentSubmission;
                                    service.Execute(accessRequest);
                                    tracer.Trace("Submission was shared with {0} after COI cleared", user.Id);
                                    // 5290 
                                    EntityReference associatedSubmissionTypeReference = service.Retrieve("av_submission", parentSubmission.Id,
                                        new ColumnSet(new string[] { "av_submissiontypeid" })).GetAttributeValue<EntityReference>("av_submissiontypeid");
                                    string associatedSubmissionTypeName = service.Retrieve("av_submissiontype", associatedSubmissionTypeReference.Id,
                                        new ColumnSet(new string[] { "av_name" })).GetAttributeValue<string>("av_name");
                                    ConditionExpression techRoles = new ConditionExpression();
                                    if (associatedSubmissionTypeName == "BAA (Market Research Abstract)")
                                    {
                                        techRoles = new ConditionExpression("av_name", ConditionOperator.In,
                                            new string[] { "SME", "Program Officer", "Program Branch Chief/Designee" });
                                    }
                                    else
                                    {
                                        techRoles = new ConditionExpression("av_name", ConditionOperator.In,
                                            new string[] { "TEP Reviewer" });// 11153 remove--> "Technical Review Observer"
                                    }
                                    // end 5290
                                    // 2486
                                    FilterExpression filterTechReviewers = new FilterExpression();
                                    filterTechReviewers.AddCondition("statecode", ConditionOperator.Equal, 0);
                                    filterTechReviewers.AddCondition(techRoles);

                                    var techReviewers = FetchMultipleRecords("av_assignmenttype", filterTechReviewers, new ColumnSet(false), service);
                                    // 
                                    if (techReviewers.Count() > 0)
                                    {
                                        tracer.Trace("Technical Reviewer roles found: {0}", techReviewers.Count());
                                        FilterExpression filterTechAssignment = new FilterExpression();
                                        filterTechAssignment.AddCondition("av_assignedtouserid", ConditionOperator.Equal, user.Id);
                                        filterTechAssignment.AddCondition("av_submissionid", ConditionOperator.Equal, parentSubmission.Id);
                                        Guid[] techAssignmentTypes = new Guid[nonTechReviewers.Count()];
                                        for (var i = 0; i < techReviewers.Count(); i++)
                                        {
                                            techAssignmentTypes[i] = techReviewers[i].Id;
                                        }
                                        filterTechAssignment.AddCondition(new ConditionExpression("av_assignmenttypeid", ConditionOperator.In, techAssignmentTypes));
                                        filterTechAssignment.AddCondition("statecode", ConditionOperator.Equal, 0);
                                        var singleTechAssignment = FetchMultipleRecords("av_workflowstepassignment", filterTechAssignment, new ColumnSet(false), service).FirstOrDefault();
                                        if (singleTechAssignment != null)
                                        {
                                            // Create BAATechnical Review
                                            Entity parentSubmissionRecord = service.Retrieve(parentSubmission.LogicalName, parentSubmission.Id, new ColumnSet(new string[] { "av_name" }));
                                            tracer.Trace("About to create BAA Tech Review from COIAssessment plugin");// 04/23/24
                                            CreateBAATechnicalReview(parentSubmissionRecord, user.Id, reviewerName, service, tracer);
                                            tracer.Trace("BAA Tech Review created for {0} from COI plugin", user.Id);
                                        }
                                    }
                                    // 10317
                                    // If the user whose COI cleared is SSA, Program Branch Chief, Program Officer, TEP Chair or Contracting Branch Chief
                                    // ensure it can delete any Submission Assignment for current Submission
                                    // 10666
                                    FilterExpression filterAllowedDeletions = new FilterExpression();
                                    filterAllowedDeletions.AddCondition("statecode", ConditionOperator.Equal, 0);
                                    filterAllowedDeletions.AddCondition("av_name", ConditionOperator.In,
                                        new string[] { "Technical Review Observer", "SME", "TEP Reviewer", "Program Officer", "Contract Specialist", "Contracting Officer", "TEP Chair" });
                                    var assignmentTypesOkToDelete = FetchMultipleRecords("av_assignmenttype", filterAllowedDeletions, new ColumnSet(false), service);
                                    Guid[] allowedDeletionList = new Guid[assignmentTypesOkToDelete.Count()];
                                    for (var i = 0; i < assignmentTypesOkToDelete.Count(); i++)
                                    {
                                        allowedDeletionList[i] = assignmentTypesOkToDelete[i].Id;
                                    }

                                    // end 10666
                                    FilterExpression filterLeadership = new FilterExpression();
                                    filterLeadership.AddCondition("statecode", ConditionOperator.Equal, 0);
                                    filterLeadership.AddCondition("av_name", ConditionOperator.In,
                                        new string[] { "Program Branch Chief/Designee", "SSA", "TEP Chair", "Program Officer", "Contracting Branch Chief" });
                                    var leadershipRoles = FetchMultipleRecords("av_assignmenttype", filterLeadership, new ColumnSet(false), service);
                                    // match existing submission assignments
                                    if (leadershipRoles.Count() > 0)
                                    {
                                        tracer.Trace("Checking if the current reviewer belongs to leadership");
                                        FilterExpression filterAssignedLeader = new FilterExpression();
                                        filterAssignedLeader.AddCondition("av_assignedtouserid", ConditionOperator.Equal, user.Id);
                                        filterAssignedLeader.AddCondition("av_submissionid", ConditionOperator.Equal, parentSubmission.Id);
                                        Guid[] leadershipAssignmentTypes = new Guid[leadershipRoles.Count()];
                                        for (var i = 0; i < leadershipRoles.Count(); i++)
                                        {
                                            leadershipAssignmentTypes[i] = leadershipRoles[i].Id;
                                        }

                                        filterAssignedLeader.AddCondition(new ConditionExpression("av_assignmenttypeid", ConditionOperator.In, leadershipAssignmentTypes));
                                        filterAssignedLeader.AddCondition("statecode", ConditionOperator.Equal, 0);
                                        var leadershipAssignment = FetchMultipleRecords("av_workflowstepassignment", filterAssignedLeader, new ColumnSet(new string[] { "av_assignmenttypeid" }), service).FirstOrDefault();
                                        if (leadershipAssignment != null)
                                        {
                                            // traverse existing Submission Assignments and enable deletion
                                            tracer.Trace("About to Enable Deletion for Leadership");
                                            EnableLeadershipDeletionSubmissionAssignment(parentSubmission.Id, new EntityReference() { LogicalName = "systemuser", Id = user.Id }, allowedDeletionList, service, tracer);
                                        }
                                    }

                                    // End 10317
                                }
                            }
                        }
                    }
                    if (contactObject.Id != Guid.Empty)
                    {
                        tracer.Trace("External Reviewer");
                        var isAuthorizedUser = false;
                        var parentSubmission = new EntityReference();
                        if (context.MessageName == "Update")
                        {
                            tracer.Trace("This should run under sys admin role");
                            //preimage = (from x in context.PreEntityImages
                            //            select x.Value).FirstOrDefault();
                            //   
                            if (!entity.Contains("av_submissionid") || entity.GetAttributeValue<EntityReference>("av_submissionid") == null)
                            {
                                parentSubmission = preimage.GetAttributeValue<EntityReference>("av_submissionid");
                            }
                            else
                            {
                                parentSubmission = entity.GetAttributeValue<EntityReference>("av_submissionid");
                            }
                            // 1661 - Since we need to share a BAA Technical Review with a user who has no read privileges on them, we need to open the door
                            // to a sys admin user - See registration for Update/Post step in this plugin
                            if (!isAuthorizedUser)
                            {
                                // get system Administrator role
                                FilterExpression filterSysAdmin = new FilterExpression();
                                filterSysAdmin.AddCondition("name", ConditionOperator.Equal, "System Administrator");
                                var roleName = FetchMultipleRecords("role", filterSysAdmin, new ColumnSet(false), service).FirstOrDefault();
                                if (roleName != null)
                                {
                                    FilterExpression filterImpersonator = new FilterExpression();
                                    filterImpersonator.AddCondition("roleid", ConditionOperator.Equal, roleName.Id);
                                    filterImpersonator.AddCondition("systemuserid", ConditionOperator.Equal, context.UserId);
                                    var hasSysAdmin = FetchMultipleRecords("systemuserroles", filterImpersonator, new ColumnSet(false), service).FirstOrDefault();
                                    if (hasSysAdmin != null)
                                    {
                                        isAuthorizedUser = true;
                                    }
                                }
                            }

                            // end 1661
                            if (!isAuthorizedUser)
                            {
                                throw new Exception("COI Assessment for External Reviewers can only be edited by a Contracting Officer or a system administrator.");
                            }
                        }
                        else
                        {
                            parentSubmission = entity.GetAttributeValue<EntityReference>("av_submissionid");
                        }

                        //Task730 - if (entity.Contains("av_status")) 
                        if (entity.Contains("avtex_overallstatus") && entity["avtex_overallstatus"] != null)
                        {
                            tracer.Trace("EXTERNAL - avtex_overallstatus");
                            //Task730 - smeReviewStatus = GetOptionSetValueLabel("av_coiassessment", "av_status", entity.GetAttributeValue<OptionSetValue>("av_status").Value, service);
                            smeReviewStatus = GetOptionSetValueLabel("av_coiassessment", "avtex_overallstatus", entity.GetAttributeValue<OptionSetValue>("avtex_overallstatus").Value, service);
                            tracer.Trace("EXTERNAL - Overall Status: {0}", smeReviewStatus);
                            //Task730 - if (smeReviewStatus == "No COI" || smeReviewStatus == "Potential COI")


                            var contact = new EntityReference();
                            if (entity.Contains("av_contactid") && entity["av_contactid"] != null)
                            {
                                contact = (EntityReference)entity["av_contactid"];
                            }
                            else if (preimage.Contains("av_contactid") && preimage["av_contactid"] != null)
                            {
                                contact = (EntityReference)preimage["av_contactid"];
                            }
                            //
                            if (smeReviewStatus == "No Conflict" || smeReviewStatus == "Possible Conflict Of Interest")
                            {
                                tracer.Trace("EXTERNAL - SME Review Routine");
                                // Find all SME Reviews
                                if (contact.Id != Guid.Empty)
                                {
                                    // If assigned to a contact
                                    FilterExpression filterByContact = new FilterExpression();
                                    filterByContact.AddCondition("statecode", ConditionOperator.Equal, 0);
                                    filterByContact.AddCondition("av_contactid", ConditionOperator.Equal, contact.Id);
                                    filterByContact.AddCondition("av_submissionid", ConditionOperator.Equal, parentSubmission.Id);
                                    SmeList = FetchMultipleRecords("av_submissionreview", filterByContact, new ColumnSet(false), service);
                                }
                                EntityReference smeStatus = new EntityReference("av_submissionreviewstatus");
                                FilterExpression filterSmeStatus = new FilterExpression();
                                filterSmeStatus.AddCondition("statecode", ConditionOperator.Equal, 0);
                                //Task730 - if (smeReviewStatus == "No COI")
                                if (smeReviewStatus == "No Conflict")
                                {
                                    filterSmeStatus.AddCondition("av_name", ConditionOperator.Equal, "In Progress");
                                }
                                //Task730 - else if (smeReviewStatus == "Potential COI")
                                else if (smeReviewStatus == "Possible Conflict Of Interest")
                                {
                                    filterSmeStatus.AddCondition("av_name", ConditionOperator.Equal, "Pending COI");
                                }
                                var newSmeReviewStatus = FetchMultipleRecords("av_submissionreviewstatus", filterSmeStatus, new ColumnSet(false), service).FirstOrDefault();
                                if (newSmeReviewStatus != null)
                                {
                                    smeStatus.Id = newSmeReviewStatus.Id;
                                    foreach (var singleSmeReview in SmeList)
                                    {
                                        Entity changedSmeReview = new Entity("av_submissionreview");
                                        changedSmeReview.Id = singleSmeReview.Id;
                                        changedSmeReview["av_submissionreviewstatusid"] = smeStatus;
                                        service.Update(changedSmeReview);
                                        tracer.Trace("EXTERNAL - SME Review Updated");
                                    }
                                }
                            }
                            // Traverse Submission assignments for associated user to current COI Assessment  
                            if (smeReviewStatus == "No Conflict" || smeReviewStatus == "Override Conflict")
                            {
                                tracer.Trace("EXTERNAL - Cleared COI");
                                // get Reviewer connectionrole
                                FilterExpression filterConnectionRole = new FilterExpression();
                                filterConnectionRole.AddCondition("name", ConditionOperator.Equal, "Reviewer");
                                var reviewerConnectionRole = FetchMultipleRecords("connectionrole", filterConnectionRole, new ColumnSet(false), service).FirstOrDefault();
                                // Get "TEP Reviewer" lookup value
                                FilterExpression filterTepReviewerOnly = new FilterExpression();
                                filterTepReviewerOnly.AddCondition("statecode", ConditionOperator.Equal, 0);
                                filterTepReviewerOnly.AddCondition("av_name", ConditionOperator.Equal, "TEP Reviewer");
                                var tepReviewerOnly = FetchMultipleRecords("av_assignmenttype", filterTepReviewerOnly, new ColumnSet(false), service).FirstOrDefault();

                                // get all reviewer roles
                                FilterExpression filterTEPReviewer = new FilterExpression();
                                filterTEPReviewer.AddCondition("statecode", ConditionOperator.Equal, 0);
                                // cost reviewers should have access as per #824, pbc,sseb, ssa #1614//  "Technical Review Observer" for #1702
                                // 6373 added 3rd line for missing roles
                                filterTEPReviewer.AddCondition("av_name", ConditionOperator.In, new string[] { "TEP Reviewer", "TEP Chair", "Cost Reviewer",
                                "Sub-Cost Reviewer", "Program Branch Chief/Designee", "SSEB", "SSA", "Technical Review Observer",
                                "Contracting Officer", "Contracting Branch Chief", "Program Officer", "Contract Specialist", "SME"});
                                var tepReviewerId = FetchMultipleRecords("av_assignmenttype", filterTEPReviewer, new ColumnSet(false), service);
                                //
                                if (tepReviewerId.Count() > 0)
                                {
                                    //tracer.Trace("TEP Reviewer");
                                    FilterExpression filterAssignment = new FilterExpression();
                                    filterAssignment.AddCondition("av_contactid", ConditionOperator.Equal, contactObject.Id);
                                    filterAssignment.AddCondition("av_submissionid", ConditionOperator.Equal, parentSubmission.Id);
                                    Guid[] reviewerIds = new Guid[tepReviewerId.Count()];
                                    for (var i = 0; i < tepReviewerId.Count(); i++)
                                    {
                                        reviewerIds[i] = tepReviewerId[i].Id;
                                    }

                                    filterAssignment.AddCondition(new ConditionExpression("av_assignmenttypeid", ConditionOperator.In, reviewerIds));
                                    filterAssignment.AddCondition("statecode", ConditionOperator.Equal, 0);
                                    var tepAssignment = FetchMultipleRecords("av_workflowstepassignment", filterAssignment, new ColumnSet(new string[] { "av_assignmenttypeid" }), service).FirstOrDefault();
                                    if (tepAssignment != null)
                                    {
                                        tracer.Trace("EXTERNAL - TEP Reviewer found - SubmissionAssignmentID = {0}", tepAssignment.Id);
                                        tracer.Trace("Parent Submission Id: {0}", parentSubmission.Id);
                                        // Create TEP Review record if it doesn't exist already
                                        FilterExpression filterExisting = new FilterExpression();
                                        filterExisting.AddCondition("statecode", ConditionOperator.Equal, 0);
                                        filterExisting.AddCondition("avtex_submissionid", ConditionOperator.Equal, parentSubmission.Id);
                                        filterExisting.AddCondition("avtex_contactreadonlyid", ConditionOperator.Equal, contactObject.Id);
                                        var existingTEPReview = FetchMultipleRecords("avtex_baatechnicalreview", filterExisting, new ColumnSet(false), service).FirstOrDefault();
                                        tracer.Trace("Comparing with assignmenttype: {0}", tepReviewerOnly.Id);
                                        if (existingTEPReview == null && tepAssignment.GetAttributeValue<EntityReference>("av_assignmenttypeid").Id == tepReviewerOnly.Id)
                                        {
                                            // 04/24/24
                                            Entity submissionEntity = service.Retrieve(parentSubmission.LogicalName, parentSubmission.Id, new ColumnSet(new string[] { "av_name" }));
                                            CreateBAATechnicalReviewExternal(submissionEntity, contactObject.Id, reviewerType, reviewerName, service, tracer);
                                            tracer.Trace("BAATechnicalReview for EXTERNAL was created");
                                        }
                                        else
                                        {
                                            tracer.Trace("No technical roles");
                                        }
                                        // END TEP REVIEW creation

                                    }
                                }
                                ////////////////////////////////////////////////
                                // 2290
                                List<RoleProcessPair> roleList = new List<RoleProcessPair>();
                                roleList.Add(new RoleProcessPair()
                                {
                                    SubmissionType = "EZ BAA (Abstract)",
                                    EntityName = "avtex_abstracttechnicalreview",
                                    Suffix = "Abstract Review"
                                });
                                roleList.Add(new RoleProcessPair()
                                {
                                    SubmissionType = "EZ BAA (Full Proposal)",
                                    EntityName = "avtex_fullproposaltechnicalreview",
                                    Suffix = "Full Proposal Review"
                                });

                                // 2274
                                // 5261 Removed deprecated persona
                                Entity associatedSubmission = service.Retrieve(parentSubmission.LogicalName, parentSubmission.Id, new ColumnSet(new string[] { "av_name", "av_submissiontypeid" }));
                                Entity parentSubmissionType = service.Retrieve("av_submissiontype", associatedSubmission.GetAttributeValue<EntityReference>("av_submissiontypeid").Id, new ColumnSet(new string[] { "av_name" }));
                                var roleIndex = roleList.FindIndex(x => x.SubmissionType == parentSubmissionType.GetAttributeValue<string>("av_name"));
                                string submissionName = associatedSubmission.GetAttributeValue<string>("av_name");
                                if (roleIndex != -1)
                                {
                                    tracer.Trace("Processing submission type: {0}", parentSubmissionType.GetAttributeValue<string>("av_name"));
                                    // find roles 
                                    FilterExpression filterRoleAbstract = new FilterExpression();
                                    filterRoleAbstract.AddCondition("statecode", ConditionOperator.Equal, 0);
                                    filterRoleAbstract.AddCondition("av_name", ConditionOperator.In, new string[] { "SME" });
                                    List<Entity> roleAbstractList = FetchMultipleRecords("av_assignmenttype", filterRoleAbstract, new ColumnSet(false), service);
                                    // Loop thru submission assignments
                                    foreach (var singleAssignmentType in roleAbstractList)
                                    {
                                        tracer.Trace("AssignmentType {0}", singleAssignmentType.Id);
                                        FilterExpression filterAbstractAssignment = new FilterExpression();
                                        filterAbstractAssignment.AddCondition("av_contactid", ConditionOperator.Equal, contactObject.Id);
                                        filterAbstractAssignment.AddCondition("av_submissionid", ConditionOperator.Equal, parentSubmission.Id);
                                        filterAbstractAssignment.AddCondition(new ConditionExpression("av_assignmenttypeid", ConditionOperator.Equal, singleAssignmentType.Id));
                                        filterAbstractAssignment.AddCondition("statecode", ConditionOperator.Equal, 0);
                                        var absAssignment = FetchMultipleRecords("av_workflowstepassignment", filterAbstractAssignment, new ColumnSet(new string[] { "av_assignmenttypeid", "av_name" }), service).FirstOrDefault();
                                        tracer.Trace("Passed fetch");
                                        if (absAssignment != null)
                                        {
                                            //tracer.Trace("EXTERNAL - Processing submission assignment type: {0}", absAssignment["av_name"]);
                                            // Create Abstract Review record if it doesn't exist already
                                            FilterExpression filterExisting = new FilterExpression();
                                            filterExisting.AddCondition("statecode", ConditionOperator.Equal, 0);
                                            filterExisting.AddCondition("avtex_submissionid", ConditionOperator.Equal, parentSubmission.Id);
                                            if (roleList[roleIndex].SubmissionType == "EZ BAA (Abstract)")
                                            {
                                                filterExisting.AddCondition("avtex_externalreviewerreadonlyid", ConditionOperator.Equal, contactObject.Id);
                                            }
                                            else if (roleList[roleIndex].SubmissionType == "EZ BAA (Full Proposal)")
                                            {
                                                filterExisting.AddCondition("avtex_contactreadonlyid", ConditionOperator.Equal, contactObject.Id);
                                            }
                                            var existingAbstractReview = FetchMultipleRecords(roleList[roleIndex].EntityName, filterExisting, new ColumnSet(false), service).FirstOrDefault();
                                            if (existingAbstractReview == null)
                                            {
                                                tracer.Trace("EXTERNAL - New Review needed - type {0}", roleList[roleIndex].SubmissionType);

                                                tracer.Trace("Submission name: {0}", submissionName);
                                                Entity newAbstractreview = new Entity(roleList[roleIndex].EntityName);
                                                newAbstractreview["avtex_submissionid"] = new EntityReference() { LogicalName = "av_submission", Id = parentSubmission.Id };
                                                newAbstractreview["avtex_name"] = string.Format("{0} - {1}", roleList[roleIndex].Suffix, submissionName);
                                                if (roleList[roleIndex].SubmissionType == "EZ BAA (Abstract)")
                                                {
                                                    newAbstractreview["avtex_externalreviewerreadonlyid"] = new EntityReference() { LogicalName = "contact", Id = contactObject.Id };
                                                    newAbstractreview["avtex_portalcontact"] = new EntityReference() { LogicalName = "contact", Id = contactObject.Id };
                                                }
                                                else if (roleList[roleIndex].SubmissionType == "EZ BAA (Full Proposal)")
                                                {
                                                    newAbstractreview["avtex_contactreadonlyid"] = new EntityReference() { LogicalName = "contact", Id = contactObject.Id };
                                                    newAbstractreview["avtex_portalcontact"] = new EntityReference() { LogicalName = "contact", Id = contactObject.Id };
                                                }
                                                newAbstractreview["avtex_reviewertype"] = new OptionSetValue(reviewerType);
                                                newAbstractreview["avtex_reviewername"] = reviewerName;
                                                Guid newAbstractReviewId = service.Create(newAbstractreview);
                                                tracer.Trace($"New EXTERNAL TechReview created ({newAbstractReviewId}) - Message: {context.MessageName}" );

                                            }
                                            // END REVIEW creation
                                        }
                                        else
                                        {
                                            tracer.Trace("No match");
                                        }
                                    }
                                }
                                // end 2274
                                // 8987
                                // Populate tweener to provide portal access
                                FilterExpression filterExternalReviewerTweener = new FilterExpression();
                                filterExternalReviewerTweener.AddCondition("avtex_portalcontactid", ConditionOperator.Equal, contactObject.Id);
                                filterExternalReviewerTweener.AddCondition("avtex_submissionid", ConditionOperator.Equal, parentSubmission.Id);
                                var externalContactTweenerObject = FetchMultipleRecords("avtex_externalreviewertosubmission", filterExternalReviewerTweener, new ColumnSet(false), service).FirstOrDefault();
                                if (externalContactTweenerObject == null)
                                {
                                    var externalContactEntity = service.Retrieve("contact", contactObject.Id, new ColumnSet(new string[] { "parentcustomerid" }));

                                    Entity externalTweener = new Entity("avtex_externalreviewertosubmission");
                                    externalTweener["avtex_portalcontactid"] = new EntityReference() { LogicalName = "contact", Id = contactObject.Id };
                                    externalTweener["avtex_submissionid"] = new EntityReference() { LogicalName = "av_submission", Id = parentSubmission.Id };
                                    if (externalContactEntity.Contains("parentcustomerid") && ((EntityReference)externalContactEntity["parentcustomerid"]).LogicalName == "account")
                                    {
                                        externalTweener["avtex_organizationid"] = new EntityReference() { LogicalName = "account", Id = externalContactEntity.GetAttributeValue<EntityReference>("parentcustomerid").Id };
                                    }
                                    externalTweener["avtex_name"] = submissionName;
                                    externalTweener["avtex_assignedon"] = DateTime.UtcNow;
                                    Guid newTweenerRecordId = service.Create(externalTweener);
                                    tracer.Trace("New tweener ID: {0}", newTweenerRecordId);
                                }
                                // Add 'External Reviewer' web role
                                // First find PowerPageComponent
                                FilterExpression filterPageComponent = new FilterExpression();
                                filterPageComponent.AddCondition("name", ConditionOperator.Equal, "External Reviewer");
                                var pageComponentRecord = FetchMultipleRecords("powerpagecomponent", filterPageComponent, new ColumnSet(false), service).FirstOrDefault();
                                // Check if webrole has not been already assigned
                                FilterExpression filterWebRole = new FilterExpression();
                                filterWebRole.AddCondition("contactid", ConditionOperator.Equal, contactObject.Id);
                                filterWebRole.AddCondition("powerpagecomponentid", ConditionOperator.Equal, pageComponentRecord.Id);
                                var webRoleTweenerObject = FetchMultipleRecords("powerpagecomponent_mspp_webrole_contact", filterWebRole, new ColumnSet(false), service).FirstOrDefault();
                                //
                                if (pageComponentRecord != null && webRoleTweenerObject == null)
                                {
                                    EntityReferenceCollection relatedEntities = new EntityReferenceCollection();

                                    relatedEntities.Add(new EntityReference() { LogicalName = "contact", Id = contactObject.Id });

                                    AssociateRequest associateRoleRequest = new AssociateRequest();
                                    associateRoleRequest.RelatedEntities = relatedEntities;
                                    associateRoleRequest.Target = new EntityReference() { LogicalName = "powerpagecomponent", Id = pageComponentRecord.Id };
                                    associateRoleRequest.Relationship = new Relationship("powerpagecomponent_mspp_webrole_contact");
                                    service.Execute(associateRoleRequest);
                                    tracer.Trace("Webrole added to contact");
                                }
                                else
                                {
                                    if (pageComponentRecord == null)
                                    {
                                        tracer.Trace("ERROR: PowerpageComponent 'External Reviewer' is missing.");
                                    }
                                    else if (webRoleTweenerObject != null)
                                    {
                                        tracer.Trace("WebRole already assigned");
                                    }
                                }
                                // end 8987
                            }
                            // 1661
                            if (context.MessageName == "Update")
                            {
                                if (smeReviewStatus == "No Conflict" || smeReviewStatus == "Override Conflict")
                                {
                                    tracer.Trace("1661");
                                    // 5290 
                                    EntityReference associatedSubmissionTypeReference = service.Retrieve("av_submission", parentSubmission.Id,
                                        new ColumnSet(new string[] { "av_submissiontypeid" })).GetAttributeValue<EntityReference>("av_submissiontypeid");
                                    string associatedSubmissionTypeName = service.Retrieve("av_submissiontype", associatedSubmissionTypeReference.Id,
                                        new ColumnSet(new string[] { "av_name" })).GetAttributeValue<string>("av_name");
                                    ConditionExpression techRoles = new ConditionExpression();
                                    if (associatedSubmissionTypeName == "BAA (Market Research Abstract)")
                                    {
                                        techRoles = new ConditionExpression("av_name", ConditionOperator.In,
                                            new string[] { "SME" });
                                    }
                                    else
                                    {
                                        techRoles = new ConditionExpression("av_name", ConditionOperator.In,
                                            new string[] { "TEP Reviewer" });
                                    }
                                    // end 5290
                                    // 2486
                                    FilterExpression filterTechReviewers = new FilterExpression();
                                    filterTechReviewers.AddCondition("statecode", ConditionOperator.Equal, 0);
                                    filterTechReviewers.AddCondition(techRoles);

                                    var techReviewers = FetchMultipleRecords("av_assignmenttype", filterTechReviewers, new ColumnSet(false), service);
                                    // 
                                    if (techReviewers.Count() > 0)
                                    {
                                        tracer.Trace("EXTERNAL Technical Reviewer roles found: {0}", techReviewers.Count());
                                        FilterExpression filterTechAssignment = new FilterExpression();
                                        filterTechAssignment.AddCondition("av_contactid", ConditionOperator.Equal, contactObject.Id);
                                        filterTechAssignment.AddCondition("av_submissionid", ConditionOperator.Equal, parentSubmission.Id);
                                        Guid[] techAssignmentTypes = new Guid[techReviewers.Count()];
                                        for (var i = 0; i < techReviewers.Count(); i++)
                                        {
                                            techAssignmentTypes[i] = techReviewers[i].Id;
                                        }
                                        filterTechAssignment.AddCondition(new ConditionExpression("av_assignmenttypeid", ConditionOperator.In, techAssignmentTypes));
                                        filterTechAssignment.AddCondition("statecode", ConditionOperator.Equal, 0);
                                        var singleTechAssignment = FetchMultipleRecords("av_workflowstepassignment", filterTechAssignment, new ColumnSet(false), service).FirstOrDefault();
                                        if (singleTechAssignment != null)
                                        {
                                            // Create BAATechnical Review
                                            Entity parentSubmissionRecord = service.Retrieve(parentSubmission.LogicalName, parentSubmission.Id, new ColumnSet(new string[] { "av_name" }));
                                            tracer.Trace("About to create BAA Tech Review from COIAssessment plugin");// 04/23/24
                                            CreateBAATechnicalReviewExternal(parentSubmissionRecord, contactObject.Id, reviewerType, reviewerName, service, tracer);
                                            tracer.Trace("BAA Tech Review created for external contact {0} from COI plugin", contactObject.Id);
                                        }
                                    }
                                }
                            }
                        }
                    }
                }

                // Create Key PersonnelCOI (from Nune)
                if (context.Stage == (int)PluginStages.PostOperation && (context.MessageName == "Create"))
                {
                    if (entity.Contains("av_submissionid") && entity["av_submissionid"] != null)
                    {
                        Guid submissionId = entity.GetAttributeValue<EntityReference>("av_submissionid").Id;
                        tracer.Trace("SUBMISSION GUID is " + submissionId.ToString());
                        QueryExpression query = new QueryExpression(keypersonnelEntityName);
                        query.NoLock = true;
                        query.ColumnSet = new ColumnSet("avtex_keypersonnelid", "avtex_name");
                        query.Criteria.AddCondition("statecode", ConditionOperator.Equal, 0);
                        query.Criteria.AddCondition("avtex_submission", ConditionOperator.Equal, submissionId);
                        EntityCollection kpRecords = service.RetrieveMultiple(query);
                        tracer.Trace("COUNT Key Personnel Records " + kpRecords.Entities.Count.ToString());
                        foreach (Entity record in kpRecords.Entities)
                        {
                            tracer.Trace("CREATE KP COI " + record.ToString());
                            createKPCOI(record.Id, context.PrimaryEntityId, service);
                        }
                    }
                    else
                    {
                        tracer.Trace("SUBMISSIONID IS NULL");
                    }
                }

            }
            catch (Exception e)
            {
                throw new InvalidPluginExecutionException(e.Message);
            }
        }

        private void EnableLeadershipDeletionSubmissionAssignment(Guid submissionId, EntityReference userReference, Guid[] allowedDeletionList, IOrganizationService service, ITracingService tracer)
        {
            FilterExpression filterSubmissionAssignment = new FilterExpression();
            filterSubmissionAssignment.AddCondition("statecode", ConditionOperator.Equal, 0);
            filterSubmissionAssignment.AddCondition("av_submissionid", ConditionOperator.Equal, submissionId);
            // 10666
            filterSubmissionAssignment.AddCondition(new ConditionExpression("av_assignmenttypeid", ConditionOperator.In, allowedDeletionList));
            // end 10666
            var submissionAssignmentList = FetchMultipleRecords("av_workflowstepassignment", filterSubmissionAssignment, new ColumnSet(false), service);
            foreach(var singleAssignment in submissionAssignmentList)
            {
                tracer.Trace("About to enable deletion submission assignment with ID {0}", singleAssignment.Id);
                PrincipalAccess userAccess = new PrincipalAccess();
                userAccess.Principal = userReference;
                userAccess.AccessMask = AccessRights.DeleteAccess;
                GrantAccessRequest accessRequest = new GrantAccessRequest();
                accessRequest.PrincipalAccess = userAccess;
                accessRequest.Target = new EntityReference() { LogicalName = "av_workflowstepassignment", Id = singleAssignment.Id };
                service.Execute(accessRequest);
            }

        }

        private void createKPCOI(Guid KP, Guid COI, IOrganizationService service)
        {
            Entity kpCOI = new Entity(keypersonnelCOIEntityName);
            kpCOI["avtex_coiassessment"] = new EntityReference(coiEntityName, COI);
            kpCOI["avtex_keypersonnel"] = new EntityReference(keypersonnelEntityName, KP);
            service.Create(kpCOI);
        }
        #region helpers

        public List<Entity> FetchMultipleRecords(string entityName, FilterExpression filter, ColumnSet columnset, IOrganizationService crmService)
        {
            List<Entity> fetchedRecords = new List<Entity>();
            if (!string.IsNullOrEmpty(entityName))
            {
                RetrieveMultipleRequest retrieveRequest = new RetrieveMultipleRequest();
                QueryExpression query = new QueryExpression();
                query.EntityName = entityName;
                query.ColumnSet = columnset;
                query.Criteria = filter;
                query.NoLock = true;
                retrieveRequest.Query = query;
                RetrieveMultipleResponse retrieveResponse = (RetrieveMultipleResponse)crmService.Execute(retrieveRequest);
                fetchedRecords = retrieveResponse.EntityCollection.Entities.ToList();
            }
            //
            return fetchedRecords;
        }

        public static string GetOptionSetValueLabel(string entityName, string attributeName, int optionsetvalue, IOrganizationService crmService)
        {
            string fetchedLabel = String.Empty;
            RetrieveAttributeRequest attributeRequest = new RetrieveAttributeRequest()
            {
                EntityLogicalName = entityName,
                LogicalName = attributeName,
                RetrieveAsIfPublished = true
            };
            RetrieveAttributeResponse response = (RetrieveAttributeResponse)crmService.Execute(attributeRequest);
            AttributeMetadata metadata = (AttributeMetadata)response.AttributeMetadata;
            string optionsetType = metadata.GetType().Name.ToLowerInvariant();
            Microsoft.Xrm.Sdk.Label metadataLabel = null;
            switch (optionsetType)
            {
                case "picklistattributemetadata":
                    PicklistAttributeMetadata picklistAttributes = (PicklistAttributeMetadata)metadata;
                    metadataLabel = (from l in picklistAttributes.OptionSet.Options
                                     where l.Value == optionsetvalue
                                     select l.Label).FirstOrDefault();
                    break;
                case "statusattributemetadata":
                    StatusAttributeMetadata statusAttributes = (StatusAttributeMetadata)metadata;
                    metadataLabel = (from l in statusAttributes.OptionSet.Options
                                     where l.Value == optionsetvalue
                                     select l.Label).FirstOrDefault();
                    break;
                case "stateattributemetadata":
                    StateAttributeMetadata stateAttributes = (StateAttributeMetadata)metadata;
                    metadataLabel = (from l in stateAttributes.OptionSet.Options
                                     where l.Value == optionsetvalue
                                     select l.Label).FirstOrDefault();
                    break;
            }
            if (metadataLabel != null)
            {
                fetchedLabel = metadataLabel.UserLocalizedLabel.Label;
            }

            return fetchedLabel;
        }

        public static int GetOptionSetValueValue(string entityName, string attributeName, string optionsetvaluelabel, IOrganizationService crmService)
        {
            int fetchedValue = 0;
            RetrieveAttributeRequest attributeRequest = new RetrieveAttributeRequest()
            {
                EntityLogicalName = entityName,
                LogicalName = attributeName,
                RetrieveAsIfPublished = true
            };
            RetrieveAttributeResponse response = (RetrieveAttributeResponse)crmService.Execute(attributeRequest);
            AttributeMetadata metadata = (AttributeMetadata)response.AttributeMetadata;
            string optionsetType = metadata.GetType().Name.ToLowerInvariant();
            int? metadataValue = 0;
            switch (optionsetType)
            {
                case "picklistattributemetadata":

                    PicklistAttributeMetadata picklistAttributes = (PicklistAttributeMetadata)metadata;
                    metadataValue = (from l in picklistAttributes.OptionSet.Options
                                     where l.Label.UserLocalizedLabel.Label.ToLowerInvariant() == optionsetvaluelabel.ToLowerInvariant()
                                     select l.Value).FirstOrDefault();
                    break;
                case "statusattributemetadata":
                    StatusAttributeMetadata statusAttributes = (StatusAttributeMetadata)metadata;
                    metadataValue = (from l in statusAttributes.OptionSet.Options
                                     where l.Label.UserLocalizedLabel.Label.ToLowerInvariant() == optionsetvaluelabel.ToLowerInvariant()
                                     select l.Value).FirstOrDefault();
                    break;
                case "stateattributemetadata":
                    StateAttributeMetadata stateAttributes = (StateAttributeMetadata)metadata;
                    metadataValue = (from l in stateAttributes.OptionSet.Options
                                     where l.Label.UserLocalizedLabel.Label.ToLowerInvariant() == optionsetvaluelabel.ToLowerInvariant()
                                     select l.Value).FirstOrDefault();
                    break;
                case "entitynameattributemetadata":
                    EntityNameAttributeMetadata entityNameAttributes = (EntityNameAttributeMetadata)metadata;
                    metadataValue = (from l in entityNameAttributes.OptionSet.Options
                                     where l.Label.UserLocalizedLabel.Label.ToLowerInvariant() == optionsetvaluelabel.ToLowerInvariant()
                                     select l.Value).FirstOrDefault();
                    break;
            }


            if (metadataValue != null)
            {
                fetchedValue = metadataValue.Value;
            }

            return fetchedValue;
        }

        private void ShareBAATechnicalReviews(Guid submissionId, EntityReference userReference, IOrganizationService service, ITracingService tracer)
        {
            // Fetch all associated BAATechnicalReviews
            FilterExpression filterBAA = new FilterExpression();
            filterBAA.AddCondition("avtex_submissionid", ConditionOperator.Equal, submissionId);
            var associatedBAAs = FetchMultipleRecords("avtex_baatechnicalreview", filterBAA, new ColumnSet(false), service);
            foreach (var singleBAA in associatedBAAs)
            {
                tracer.Trace("About to share with {0}", userReference.Id);
                PrincipalAccess userAccess = new PrincipalAccess();
                userAccess.Principal = userReference;
                userAccess.AccessMask = AccessRights.ReadAccess;
                GrantAccessRequest accessRequest = new GrantAccessRequest();
                accessRequest.PrincipalAccess = userAccess;
                accessRequest.Target = new EntityReference() { LogicalName = "avtex_baatechnicalreview", Id = singleBAA.Id };
                service.Execute(accessRequest);
                tracer.Trace("Share successful");
            }
        }
        // 2120 Spreadsheet - Create & share BAA Tech Review
        public void CreateBAATechnicalReview(Entity submissionRecord, Guid userId, string reviewerName, IOrganizationService service, ITracingService tracer)
        {
            tracer.Trace("Entering CreateBAATechnicalReview");// 04/23/24
            Guid BaaReviewId;
            // Create BAA Tech Review record if it doesn't exist already
            FilterExpression filterExisting = new FilterExpression();
            filterExisting.AddCondition("statecode", ConditionOperator.Equal, 0);
            filterExisting.AddCondition("avtex_submissionid", ConditionOperator.Equal, submissionRecord.Id);
            filterExisting.AddCondition("ownerid", ConditionOperator.Equal, userId);
            var existingTEPReview = FetchMultipleRecords("avtex_baatechnicalreview", filterExisting, new ColumnSet(false), service).FirstOrDefault();
            if (existingTEPReview == null)
            {
                tracer.Trace("New BAATechReview needed");
                var submissionName = submissionRecord.GetAttributeValue<string>("av_name");
                Entity newBaaTechReview = new Entity("avtex_baatechnicalreview");
                newBaaTechReview["avtex_submissionid"] = submissionRecord.ToEntityReference();
                newBaaTechReview["avtex_name"] = string.Format("Technical Review - {0}", submissionName);
                newBaaTechReview["ownerid"] = new EntityReference() { LogicalName = "systemuser", Id = userId };
                newBaaTechReview["avtex_reviewername"] = reviewerName;
                BaaReviewId = service.Create(newBaaTechReview);
                tracer.Trace("New BAATechReview created ({0})", BaaReviewId);
            }
            else
            {
                tracer.Trace("BAA Tech Review with id {0} was found", existingTEPReview.Id);// 04/23/24
                BaaReviewId = existingTEPReview.Id;
            }
            // Share based on spreadsheet 2120
            FilterExpression filterTEPChair = new FilterExpression();
            filterTEPChair.AddCondition("statecode", ConditionOperator.Equal, 0);
            filterTEPChair.AddCondition("av_name", ConditionOperator.In, new string[] { "Contracting Officer", "TEP Chair", "Program Branch Chief/Designee", "Program Officer",
                    "Contracting Branch Chief", "SSEB", "SSA"});
            var tepChairId = FetchMultipleRecords("av_assignmenttype", filterTEPChair, new ColumnSet(false), service);
            //
            if (tepChairId.Count() > 0)
            {
                tracer.Trace("Will share BAA Tech Review with {0} individuals", tepChairId.Count());
                FilterExpression filterAssignment = new FilterExpression();
                //filterAssignment.AddCondition("av_assignedtouserid", ConditionOperator.Equal, user.Id);
                filterAssignment.AddCondition("av_submissionid", ConditionOperator.Equal, submissionRecord.Id);
                Guid[] costReviewerIds = new Guid[tepChairId.Count()];
                for (var i = 0; i < tepChairId.Count(); i++)
                {
                    costReviewerIds[i] = tepChairId[i].Id;
                }

                filterAssignment.AddCondition(new ConditionExpression("av_assignmenttypeid", ConditionOperator.In, costReviewerIds));
                filterAssignment.AddCondition("statecode", ConditionOperator.Equal, 0);
                List<Entity> assignmentList = FetchMultipleRecords("av_workflowstepassignment", filterAssignment, new ColumnSet(new string[] { "av_assignedtouserid" }), service);
                foreach (var singleAssignment in assignmentList)
                {
                    // Only share if COI cleared
                    if (VerifyIfClearedUser(submissionRecord.Id, singleAssignment.GetAttributeValue<EntityReference>("av_assignedtouserid").Id, service, tracer))
                    {
                        PrincipalAccess userAccess = new PrincipalAccess();
                        userAccess.Principal = singleAssignment.GetAttributeValue<EntityReference>("av_assignedtouserid");
                        userAccess.AccessMask = AccessRights.ReadAccess;
                        GrantAccessRequest accessRequest = new GrantAccessRequest();
                        accessRequest.PrincipalAccess = userAccess;
                        accessRequest.Target = new EntityReference() { LogicalName = "avtex_baatechnicalreview", Id = BaaReviewId };
                        service.Execute(accessRequest);
                        tracer.Trace("Share new BAA Tech with {0} successful", singleAssignment.GetAttributeValue<EntityReference>("av_assignedtouserid").Id);
                    }
                }
            }

        }

        // 8970
        public void CreateBAATechnicalReviewExternal(Entity submissionRecord, Guid contactId, int reviewerType, string reviewerName, IOrganizationService service, ITracingService tracer)
        {
            tracer.Trace("Entering CreateBAATechnicalReview");// 04/23/24
            Guid BaaReviewId;
            // Create BAA Tech Review record if it doesn't exist already
            FilterExpression filterExisting = new FilterExpression();
            filterExisting.AddCondition("statecode", ConditionOperator.Equal, 0);
            filterExisting.AddCondition("avtex_submissionid", ConditionOperator.Equal, submissionRecord.Id);
            filterExisting.AddCondition("avtex_contactreadonlyid", ConditionOperator.Equal, contactId);
            var existingTEPReview = FetchMultipleRecords("avtex_baatechnicalreview", filterExisting, new ColumnSet(false), service).FirstOrDefault();
            if (existingTEPReview == null)
            {
                tracer.Trace("New BAATechReview needed");
                var submissionName = submissionRecord.GetAttributeValue<string>("av_name");
                Entity newBaaTechReview = new Entity("avtex_baatechnicalreview");
                newBaaTechReview["avtex_submissionid"] = submissionRecord.ToEntityReference();
                newBaaTechReview["avtex_name"] = string.Format("Technical Review - {0}", submissionName);
                newBaaTechReview["avtex_contactreadonlyid"] = new EntityReference() { LogicalName = "contact", Id = contactId };
                newBaaTechReview["avtex_contacteditid"] = new EntityReference() { LogicalName = "contact", Id = contactId };
                newBaaTechReview["avtex_reviewertype"] = new OptionSetValue(reviewerType);
                newBaaTechReview["avtex_reviewername"] = reviewerName;
                BaaReviewId = service.Create(newBaaTechReview);
                tracer.Trace("New BAATechReview created ({0})", BaaReviewId);
            }
            else
            {
                tracer.Trace("BAA Tech Review with id {0} was found", existingTEPReview.Id);// 04/23/24
                BaaReviewId = existingTEPReview.Id;
            }
            // Share based on spreadsheet 2120
            FilterExpression filterTEPChair = new FilterExpression();
            filterTEPChair.AddCondition("statecode", ConditionOperator.Equal, 0);
            filterTEPChair.AddCondition("av_name", ConditionOperator.In, new string[] { "Contracting Officer", "TEP Chair", "Program Branch Chief/Designee", "Program Officer",
                    "Contracting Branch Chief", "SSEB", "SSA"});
            var tepChairId = FetchMultipleRecords("av_assignmenttype", filterTEPChair, new ColumnSet(false), service);
            //
            if (tepChairId.Count() > 0)
            {
                tracer.Trace("Will share BAA Tech Review with {0} individuals", tepChairId.Count());
                FilterExpression filterAssignment = new FilterExpression();
                //
                filterAssignment.AddCondition("av_submissionid", ConditionOperator.Equal, submissionRecord.Id);
                Guid[] costReviewerIds = new Guid[tepChairId.Count()];
                for (var i = 0; i < tepChairId.Count(); i++)
                {
                    costReviewerIds[i] = tepChairId[i].Id;
                }

                filterAssignment.AddCondition(new ConditionExpression("av_assignmenttypeid", ConditionOperator.In, costReviewerIds));
                filterAssignment.AddCondition("statecode", ConditionOperator.Equal, 0);
                List<Entity> assignmentList = FetchMultipleRecords("av_workflowstepassignment", filterAssignment, new ColumnSet(new string[] { "av_assignedtouserid" }), service);
                foreach (var singleAssignment in assignmentList)
                {
                    // Only share if COI cleared
                    if (VerifyIfClearedUser(submissionRecord.Id, singleAssignment.GetAttributeValue<EntityReference>("av_assignedtouserid").Id, service, tracer))
                    {
                        PrincipalAccess userAccess = new PrincipalAccess();
                        userAccess.Principal = singleAssignment.GetAttributeValue<EntityReference>("av_assignedtouserid");
                        userAccess.AccessMask = AccessRights.ReadAccess;
                        GrantAccessRequest accessRequest = new GrantAccessRequest();
                        accessRequest.PrincipalAccess = userAccess;
                        accessRequest.Target = new EntityReference() { LogicalName = "avtex_baatechnicalreview", Id = BaaReviewId };
                        service.Execute(accessRequest);
                        tracer.Trace("Share new BAA Tech with {0} successful", singleAssignment.GetAttributeValue<EntityReference>("av_assignedtouserid").Id);
                    }
                }
            }

        }
        // end 8970
        public bool VerifyIfClearedUser(Guid submissionId, Guid userId, IOrganizationService service, ITracingService tracer)
        {
            bool isClear = false;
            // First check if current user is excluded from COI
            bool isExcluded = CheckIfExcluded(new EntityReference() { LogicalName = "systemuser", Id = userId }, submissionId, tracer, service);
            if (isExcluded)
            {
                return true;
            }
            // Check if user does have a COI or needs to create one
            //
            FilterExpression filterCOI = new FilterExpression();
            filterCOI.AddCondition("statecode", ConditionOperator.Equal, 0);
            filterCOI.AddCondition("av_submissionid", ConditionOperator.Equal, submissionId);
            filterCOI.AddCondition("av_userid", ConditionOperator.Equal, userId);
            var associatedCOI = FetchMultipleRecords("av_coiassessment", filterCOI, new ColumnSet(new string[] { "avtex_overallstatus" }), service).FirstOrDefault();
            if (associatedCOI == null)
            {
                //throw new InvalidPluginExecutionException("Cannot update disposition until a COI Assessment record is created for current user.");
            }
            else
            {
                if (associatedCOI.Contains("avtex_overallstatus"))
                {
                    var coiStatus = GetOptionSetValueLabel("av_coiassessment", "avtex_overallstatus", associatedCOI.GetAttributeValue<OptionSetValue>("avtex_overallstatus").Value, service);
                    if (coiStatus != "No Conflict" && coiStatus != "Override Conflict")
                    {
                        //throw new InvalidPluginExecutionException("Cannot update disposition until COI clears.");
                    }
                    else
                    {
                        isClear = true;
                        tracer.Trace("COI Passed");
                    }
                }
                else
                {
                    throw new InvalidPluginExecutionException("Cannot update disposition until COI clears.");
                }
            }
            return isClear;
        }

        private bool CheckIfExcluded(EntityReference entityReference, Guid entityId, ITracingService tracer, IOrganizationService service)
        {
            // 1624
            Entity entity = service.Retrieve("av_submission", entityId, new ColumnSet(false));
            return CheckIfExcluded(entityReference, entity, tracer, service);
        }

        private bool CheckIfExcluded(EntityReference userReference, Entity submissionEntity, ITracingService tracer, IOrganizationService service)
        {
            // 1624
            bool isExcluded = false;
            List<Guid> shouldExclude = new List<Guid>();
            List<Guid> shouldInclude = new List<Guid>();
            //Guid contractingBranchChief = new Guid();
            // 4507 Direct user lookups from submission have been deprecated. Using submission assignments.
            // Get submission assignment types first
            // List of EXCLUDED
            FilterExpression filterExcluded = new FilterExpression();
            filterExcluded.AddCondition("statecode", ConditionOperator.Equal, 0);
            filterExcluded.AddCondition("av_name", ConditionOperator.In, new string[] {"Contracting Branch Chief", "Contracting Officer",
                "Cost Reviewer"});
            var excludedRoles = FetchMultipleRecords("av_assignmenttype", filterExcluded, new ColumnSet(false), service);
            // List of INCLUDED
            FilterExpression filterIncluded = new FilterExpression();
            filterIncluded.AddCondition("statecode", ConditionOperator.Equal, 0);
            filterIncluded.AddCondition("av_name", ConditionOperator.In, new string[] {"Program Branch Chief/Designee",
                "TEP Chair", "SSEB", "SSA"});
            var includedRoles = FetchMultipleRecords("av_assignmenttype", filterIncluded, new ColumnSet(false), service);
            // Fetch all SubmissionAssignment for current Submission
            FilterExpression filterAssignments = new FilterExpression();
            filterAssignments.AddCondition("statecode", ConditionOperator.Equal, 0);
            filterAssignments.AddCondition("av_submissionid", ConditionOperator.Equal, submissionEntity.Id);
            var associatedAssignments = FetchMultipleRecords("av_workflowstepassignment", filterAssignments,
                new ColumnSet(new string[] { "av_assignmenttypeid", "av_assignedtouserid" }), service);
            foreach (var singleAssignment in associatedAssignments)
            {
                if (excludedRoles.Where(x => x.Id == singleAssignment.GetAttributeValue<EntityReference>("av_assignmenttypeid").Id).Count() > 0)
                {
                    shouldExclude.Add(singleAssignment.GetAttributeValue<EntityReference>("av_assignedtouserid").Id);
                }
                if (includedRoles.Where(x => x.Id == singleAssignment.GetAttributeValue<EntityReference>("av_assignmenttypeid").Id).Count() > 0)
                {
                    shouldInclude.Add(singleAssignment.GetAttributeValue<EntityReference>("av_assignedtouserid").Id);
                }
            }


            IEnumerable<Guid> belongsToExcluded = from x in shouldExclude
                                                  where x.Equals(userReference.Id)
                                                  select x;
            if (belongsToExcluded.Count() > 0)
            {
                isExcluded = true;
                tracer.Trace("Should be excluded");
            }
            IEnumerable<Guid> belongsToIncluded = from x in shouldInclude
                                                  where x.Equals(userReference.Id)
                                                  select x;
            if (belongsToIncluded.Count() > 0)
            {
                isExcluded = false;
                tracer.Trace("Should NOT be excluded");
            }
            // 1562 verify membership to "Contracting Group"
            if (VerifyMembershipContractingGroupTeam(userReference, service))
            {
                isExcluded = true;
            }
            //

            return isExcluded;
        }

        public bool VerifyMembershipContractingGroupTeam(EntityReference userReference, IOrganizationService service)
        {
            bool isMember = false;
            FilterExpression filterTeam = new FilterExpression();
            filterTeam.AddCondition("name", ConditionOperator.Equal, "Contracting Group");
            var teamRecord = FetchMultipleRecords("team", filterTeam, new ColumnSet(false), service).FirstOrDefault();
            if (teamRecord != null)
            {
                FilterExpression filterMembership = new FilterExpression();
                filterMembership.AddCondition("teamid", ConditionOperator.Equal, teamRecord.Id);
                filterMembership.AddCondition("systemuserid", ConditionOperator.Equal, userReference.Id);
                var membershipRecord = FetchMultipleRecords("teammembership", filterMembership, new ColumnSet(false), service).FirstOrDefault();
                if (membershipRecord != null)
                {
                    isMember = true;
                }
            }
            else
            {
                throw new InvalidPluginExecutionException("'Contracting Group' team has not been configured. Please consult with your System Administrator.");
            }

            return isMember;
        }

        public enum PluginStages
        {
            PreValidation = 10,
            PreOperation = 20,
            MainOperation = 30,
            PostOperation = 40
        }

        public class RoleProcessPair
        {
            public string SubmissionType { get; set; }
            public string EntityName { get; set; }
            public string Suffix { get; set; }
        }

        #endregion
    }
}