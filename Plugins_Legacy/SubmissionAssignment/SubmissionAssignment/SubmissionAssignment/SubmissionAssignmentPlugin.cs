using Microsoft.Crm.Sdk.Messages;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

/// Entity: Submission Assignment
/// Performs basic synchronous functions like providing access to associated Submission documents or creating BAA Technical Review records based on diverse rules
/// Trigger: OnCreate Pre and Post
///

namespace SubmissionAssignment
{
    public class SubmissionAssignmentPlugin : IPlugin
    {
        #region Secure/Unsecure Configuration Setup
        private string _secureConfig = null;
        private string _unsecureConfig = null;

        public SubmissionAssignmentPlugin(string unsecureConfig, string secureConfig)
        {
            _secureConfig = secureConfig;
            _unsecureConfig = unsecureConfig;
        }
        #endregion
        public void Execute(IServiceProvider serviceProvider)
        {
            ITracingService tracer = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
            IPluginExecutionContext context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
            IOrganizationServiceFactory factory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            IOrganizationService service = factory.CreateOrganizationService(context.UserId);

            try
            {
                string reviewerName = "";
                // For use on entity: SubmissionAssignment
                Entity entity = (Entity)context.InputParameters["Target"];
                //// FOR DBUGGING
                //foreach (var singleAttribute in entity.Attributes)
                //{
                //    tracer.Trace("{0}:{1}", singleAttribute.Key, singleAttribute.Value);
                //}
                //// END DEBUGGING
                if (context.Stage == (int)PluginStages.PreOperation && context.MessageName == "Create")
                {
                    tracer.Trace("Started on PreOp, depth {0}", context.Depth.ToString());
                    // Fetch parent submission
                    FilterExpression filterSubmission = new FilterExpression();
                    filterSubmission.AddCondition("av_submissionid", ConditionOperator.Equal, entity.GetAttributeValue<EntityReference>("av_submissionid").Id);
                    var parentSubmission = FetchMultipleRecords("av_submission", filterSubmission, new ColumnSet(new string[] { "av_name", "av_submissiontypeid" }), service).FirstOrDefault();
                    var parentSubmissionType = service.Retrieve("av_submissiontype", parentSubmission.GetAttributeValue<EntityReference>("av_submissiontypeid").Id, new ColumnSet(new string[] { "av_name" }));
                    var assignmentType = service.Retrieve(entity.GetAttributeValue<EntityReference>("av_assignmenttypeid").LogicalName,
                            entity.GetAttributeValue<EntityReference>("av_assignmenttypeid").Id,
                            new ColumnSet(new string[] { "av_name" })).GetAttributeValue<string>("av_name");

                    if (entity.Contains("av_submissionid") && entity.Contains("av_assignedtouserid") && entity.GetAttributeValue<EntityReference>("av_assignedtouserid") != null)
                    {
                        if (context.Depth == 1 && (!entity.Contains("avtex_islaunchedfromflow") || !entity.GetAttributeValue<bool>("avtex_islaunchedfromflow")))
                        {
                            // skip verification if creation triggered by another process - Normally Submission Create
                            VerifyIfClearedUser(entity.GetAttributeValue<EntityReference>("av_submissionid").Id, context.InitiatingUserId, service, tracer);
                        }

                        if (parentSubmission != null)
                        {
                            // 8972 Get user name
                            reviewerName = service.Retrieve("systemuser", entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id, new ColumnSet(new string[] { "fullname" })).GetAttributeValue<string>("fullname");
                            // end 8972
                            tracer.Trace("Submission found");
                            // update parent submission av_assigneduserid
                            Entity updatedSubmission = new Entity("av_submission");
                            updatedSubmission.Id = parentSubmission.Id;
                            tracer.Trace("Processing assignment type: {0}", assignmentType);
                            switch (assignmentType)
                            {
                                case "TEP Chair":
                                    ConnectPrivateDocuments(parentSubmission.Id, entity.GetAttributeValue<EntityReference>("av_assignedtouserid"), "TECH", service, tracer);
                                    // 2120
                                    ConnectBAATechnicalReview(parentSubmission, entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id, service, tracer);
                                    break;
                                case "Contracting Officer":
                                    updatedSubmission.Attributes.Add("ownerid", new EntityReference() { LogicalName = "systemuser", Id = entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id });
                                    // Rx exclusion
                                    if (parentSubmissionType.GetAttributeValue<string>("av_name") != "RFI" && parentSubmissionType.GetAttributeValue<string>("av_name") != "RFP" && parentSubmissionType.GetAttributeValue<string>("av_name") != "RTOR")
                                    {
                                        ConnectPrivateDocuments(parentSubmission.Id, entity.GetAttributeValue<EntityReference>("av_assignedtouserid"), "COST", service, tracer);
                                        // 7921 Do not auto assign as 'Cost Reviewer' (revert US 2232)
                                        // 2232 Only create a Cost Reviewer if parent submission is NOT EZBAA

                                        // 2120 (spreadsheet)
                                        ConnectBAATechnicalReview(parentSubmission, entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id, service, tracer);
                                        //
                                        ConnectPrivateDocuments(parentSubmission.Id, entity.GetAttributeValue<EntityReference>("av_assignedtouserid"), "TECH", service, tracer);//6373
                                    }
                                    break;
                                case "Contracting Branch Chief":
                                    tracer.Trace("Entered CBC");
                                    // # 2032
                                    ConnectPrivateDocuments(parentSubmission.Id, entity.GetAttributeValue<EntityReference>("av_assignedtouserid"), "COST", service, tracer);
                                    ConnectPrivateDocuments(parentSubmission.Id, entity.GetAttributeValue<EntityReference>("av_assignedtouserid"), "TECH", service, tracer);
                                    // 2120 (Spreadsheet)
                                    ConnectBAATechnicalReview(parentSubmission, entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id, service, tracer);
                                    break;
                                case "Program Branch Chief/Designee":
                                    ConnectPrivateDocuments(parentSubmission.Id, entity.GetAttributeValue<EntityReference>("av_assignedtouserid"), "TECH", service, tracer);// #1614
                                    // 2274
                                    if (parentSubmissionType.GetAttributeValue<string>("av_name") == "EZ BAA (Abstract)" && (VerifyMembershipContractingGroupTeam(entity.GetAttributeValue<EntityReference>("av_assignedtouserid"), service) || HasCOICleared(parentSubmission.Id, entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id, service, tracer)))
                                    {
                                        CreateAbstractTechnicalReview(parentSubmission, entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id, reviewerName, service, tracer);
                                        GetReadOnlyAccessToAbstractReviews(parentSubmission, entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id, service, tracer);
                                    }
                                    //  2290
                                    if (parentSubmissionType.GetAttributeValue<string>("av_name") == "EZ BAA (Full Proposal)" && (VerifyMembershipContractingGroupTeam(entity.GetAttributeValue<EntityReference>("av_assignedtouserid"), service) || HasCOICleared(parentSubmission.Id, entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id, service, tracer)))
                                    {
                                        CreateFullProposalTechnicalReview(parentSubmission, entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id, reviewerName, service, tracer);
                                    }
                                    // 2120 (Spreadsheet)
                                    ConnectBAATechnicalReview(parentSubmission, entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id, service, tracer);
                                    // 5290 A.L.
                                    if (parentSubmissionType.GetAttributeValue<string>("av_name") == "BAA (Market Research Abstract)")
                                    {
                                        if (VerifyMembershipContractingGroupTeam(entity.GetAttributeValue<EntityReference>("av_assignedtouserid"), service) || HasCOICleared(parentSubmission.Id, entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id, service, tracer))
                                        {
                                            CreateBAATechnicalReview(parentSubmission, entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id, reviewerName, service, tracer);
                                        }
                                    }
                                    // end 5290
                                    break;
                                case "TEP Reviewer":
                                    // 11153 - Remove automatic BAA creation for Technical Review Observer
                                    // traverse tech proposals and if COI cleared, create connection
                                    // Technical Review Observer added for 1161
                                    ConnectPrivateDocuments(parentSubmission.Id, entity.GetAttributeValue<EntityReference>("av_assignedtouserid"), "TECH", service, tracer);
                                    if (VerifyMembershipContractingGroupTeam(entity.GetAttributeValue<EntityReference>("av_assignedtouserid"), service) || HasCOICleared(parentSubmission.Id, entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id, service, tracer))
                                    {
                                        CreateBAATechnicalReview(parentSubmission, entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id, reviewerName, service, tracer);
                                    }
                                    break;

                                case "Technical Review Observer":
                                    // traverse tech proposals and if COI cleared, create connection
                                    // Technical Review Observer added for 1161
                                    ConnectPrivateDocuments(parentSubmission.Id, entity.GetAttributeValue<EntityReference>("av_assignedtouserid"), "TECH", service, tracer);
                                    break;
                                case "Sub-Cost Reviewer":
                                case "Contract Specialist":
                                    // Rx exclusion
                                    if (parentSubmissionType.GetAttributeValue<string>("av_name") != "RFI" && parentSubmissionType.GetAttributeValue<string>("av_name") != "RFP" && parentSubmissionType.GetAttributeValue<string>("av_name") != "RTOR")
                                    {
                                        ConnectPrivateDocuments(parentSubmission.Id, entity.GetAttributeValue<EntityReference>("av_assignedtouserid"), "COST", service, tracer);
                                        //#824
                                        ConnectPrivateDocuments(parentSubmission.Id, entity.GetAttributeValue<EntityReference>("av_assignedtouserid"), "TECH", service, tracer);
                                    }
                                    break;
                                case "Cost Reviewer":
                                    ConnectPrivateDocuments(parentSubmission.Id, entity.GetAttributeValue<EntityReference>("av_assignedtouserid"), "COST", service, tracer);
                                    //#824
                                    ConnectPrivateDocuments(parentSubmission.Id, entity.GetAttributeValue<EntityReference>("av_assignedtouserid"), "TECH", service, tracer);
                                    break;
                                case "SSA":
                                    ConnectPrivateDocuments(parentSubmission.Id, entity.GetAttributeValue<EntityReference>("av_assignedtouserid"), "TECH", service, tracer);// #1614
                                    // 2120 (Spreadsheet)
                                    ConnectBAATechnicalReview(parentSubmission, entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id, service, tracer);
                                    break;
                                case "SSEB":
                                    ConnectPrivateDocuments(parentSubmission.Id, entity.GetAttributeValue<EntityReference>("av_assignedtouserid"), "TECH", service, tracer);// #1614
                                    // 2120 (Spreadsheet)
                                    ConnectBAATechnicalReview(parentSubmission, entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id, service, tracer);
                                    break;
                                case "Program Officer":
                                    // 2274                                                                                                                                                                                           // 2274
                                    if (parentSubmissionType.GetAttributeValue<string>("av_name") == "EZ BAA (Abstract)" && (VerifyMembershipContractingGroupTeam(entity.GetAttributeValue<EntityReference>("av_assignedtouserid"), service) || HasCOICleared(parentSubmission.Id, entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id, service, tracer)))
                                    {
                                        CreateAbstractTechnicalReview(parentSubmission, entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id, reviewerName, service, tracer);
                                    }
                                    //  2290
                                    if (parentSubmissionType.GetAttributeValue<string>("av_name") == "EZ BAA (Full Proposal)" && (VerifyMembershipContractingGroupTeam(entity.GetAttributeValue<EntityReference>("av_assignedtouserid"), service) || HasCOICleared(parentSubmission.Id, entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id, service, tracer)))
                                    {
                                        CreateFullProposalTechnicalReview(parentSubmission, entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id, reviewerName, service, tracer);
                                    }
                                    //
                                    // 5290 A.L.
                                    if (parentSubmissionType.GetAttributeValue<string>("av_name") == "BAA (Market Research Abstract)")
                                    {
                                        if (VerifyMembershipContractingGroupTeam(entity.GetAttributeValue<EntityReference>("av_assignedtouserid"), service) || HasCOICleared(parentSubmission.Id, entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id, service, tracer))
                                        {
                                            CreateBAATechnicalReview(parentSubmission, entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id, reviewerName, service, tracer);
                                        }
                                    }
                                    // end 5290
                                    ConnectPrivateDocuments(parentSubmission.Id, entity.GetAttributeValue<EntityReference>("av_assignedtouserid"), "TECH", service, tracer);//6373
                                    // 8832
                                    ConnectBAATechnicalReview(parentSubmission, entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id, service, tracer);
                                    break;
                                case "SME":
                                    // Rx exclusion
                                    if (parentSubmissionType.GetAttributeValue<string>("av_name") != "RFI" && parentSubmissionType.GetAttributeValue<string>("av_name") != "RFP" && parentSubmissionType.GetAttributeValue<string>("av_name") != "RTOR")
                                    // 2274
                                    {
                                        if (parentSubmissionType.GetAttributeValue<string>("av_name") == "EZ BAA (Abstract)" && (VerifyMembershipContractingGroupTeam(entity.GetAttributeValue<EntityReference>("av_assignedtouserid"), service) || HasCOICleared(parentSubmission.Id, entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id, service, tracer)))
                                        {
                                            CreateAbstractTechnicalReview(parentSubmission, entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id, reviewerName, service, tracer);
                                        }
                                        //  2290
                                        if (parentSubmissionType.GetAttributeValue<string>("av_name") == "EZ BAA (Full Proposal)" && (VerifyMembershipContractingGroupTeam(entity.GetAttributeValue<EntityReference>("av_assignedtouserid"), service) || HasCOICleared(parentSubmission.Id, entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id, service, tracer)))
                                        {
                                            CreateFullProposalTechnicalReview(parentSubmission, entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id, reviewerName, service, tracer);
                                        }
                                        //
                                        // 5290 A.L.
                                        if (parentSubmissionType.GetAttributeValue<string>("av_name") == "BAA (Market Research Abstract)")
                                        {
                                            if (VerifyMembershipContractingGroupTeam(entity.GetAttributeValue<EntityReference>("av_assignedtouserid"), service) || HasCOICleared(parentSubmission.Id, entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id, service, tracer))
                                            {
                                                CreateBAATechnicalReview(parentSubmission, entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id, reviewerName, service, tracer);
                                            }
                                        }
                                        // end 5290
                                        ConnectPrivateDocuments(parentSubmission.Id, entity.GetAttributeValue<EntityReference>("av_assignedtouserid"), "TECH", service, tracer);//6373
                                    }
                                    break;
                            }
                            //
                            service.Update(updatedSubmission);
                            tracer.Trace("Submission updated");
                        }
                        // Create Submission Review if needed
                        if (assignmentType == "Sub-assignment")
                        {
                            Entity newSubmissionReview = new Entity("av_submissionreview");
                            newSubmissionReview["av_assigneddate"] = DateTime.Now.ToUniversalTime();
                            if (entity.Contains("av_contactid"))
                            {
                                newSubmissionReview["av_contactid"] = entity.GetAttributeValue<EntityReference>("av_contactid");
                            }
                            if (entity.Contains("av_submissionreviewtypeid"))
                            {
                                newSubmissionReview["av_submissionreviewtypeid"] = entity.GetAttributeValue<EntityReference>("av_submissionreviewtypeid");
                            }
                            newSubmissionReview["av_name"] = string.Format("Submission Review for: {0}", parentSubmission.GetAttributeValue<string>("av_name"));
                            // 10/31/19
                            newSubmissionReview["av_submissionid"] = new EntityReference() { LogicalName = parentSubmission.LogicalName, Id = parentSubmission.Id };

                            //
                            service.Create(newSubmissionReview);
                            // Create COI for external user (contact) if it doesn't have one
                            FilterExpression filterCOI = new FilterExpression();
                            filterCOI.AddCondition("av_submissionid", ConditionOperator.Equal, parentSubmission.Id);
                            filterCOI.AddCondition("statecode", ConditionOperator.Equal, 0);
                            filterCOI.AddCondition("av_contactid", ConditionOperator.Equal, entity.GetAttributeValue<EntityReference>("av_contactid").Id);
                            var coiContact = FetchMultipleRecords("av_coiassessment", filterCOI, new ColumnSet(false), service).FirstOrDefault();
                            if (coiContact == null)
                            {
                                // get contact fullname
                                var contactName = service.Retrieve("contact", entity.GetAttributeValue<EntityReference>("av_contactid").Id, new ColumnSet(new string[] { "fullname" })).GetAttributeValue<string>("fullname");
                                var coiDescription = contactName;// string.Format("COI Assessment for {0} ({1})", contactName, parentSubmission.GetAttributeValue<string>("av_name"));
                                //
                                Entity newCoiAssessment = new Entity("av_coiassessment");
                                newCoiAssessment["av_contactid"] = entity.GetAttributeValue<EntityReference>("av_contactid");
                                newCoiAssessment["av_submissionid"] = new EntityReference() { LogicalName = parentSubmission.LogicalName, Id = parentSubmission.Id };
                                newCoiAssessment["av_name"] = coiDescription;
                                service.Create(newCoiAssessment);
                            }
                            else
                            {
                                tracer.Trace("Contact already has a COI Assessment");
                            }
                        }
                        else
                        {
                            // For any other assignment type, we assume that the recipient is an internal user
                            // Create COI for user if not available
                            if (entity.Contains("av_assignedtouserid") && entity.GetAttributeValue<EntityReference>("av_assignedtouserid") != null)
                            {
                                // 8970
                                entity["avtex_reviewername"] = reviewerName;
                                // Find 'internal' optionset value
                                var internalValue = GetOptionSetValueValue(context.PrimaryEntityName, "avtex_reviewertype", "Internal", service);
                                entity["avtex_reviewertype"] = new OptionSetValue(internalValue);
                                // end 8970
                                FilterExpression filterCOI = new FilterExpression();
                                filterCOI.AddCondition("av_submissionid", ConditionOperator.Equal, parentSubmission.Id);
                                filterCOI.AddCondition("statecode", ConditionOperator.Equal, 0);
                                filterCOI.AddCondition("av_userid", ConditionOperator.Equal, entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id);
                                var coiUser = FetchMultipleRecords("av_coiassessment", filterCOI, new ColumnSet(false), service).FirstOrDefault();
                                if (coiUser == null && parentSubmissionType.GetAttributeValue<string>("av_name") != "RFI") // 10659 RFI Exclusion
                                {
                                    // get user fullname
                                    var coiDescription = reviewerName;
                                    //
                                    tracer.Trace("About to create COI- {0} / AssignmentType: {1}", coiDescription, assignmentType);
                                    Entity newCoiAssessment = new Entity("av_coiassessment");
                                    newCoiAssessment["av_userid"] = entity.GetAttributeValue<EntityReference>("av_assignedtouserid");
                                    newCoiAssessment["av_submissionid"] = new EntityReference() { LogicalName = parentSubmission.LogicalName, Id = parentSubmission.Id };
                                    newCoiAssessment["av_name"] = coiDescription;
                                    // 5241
                                    // Get read privileges for COI
                                    FilterExpression filterCoiPrivilege = new FilterExpression();
                                    filterCoiPrivilege.AddCondition("name", ConditionOperator.Equal, "prvReadav_coiassessment");
                                    var readCOIPrivilege = FetchMultipleRecords("privilege", filterCoiPrivilege, new ColumnSet(false), service).FirstOrDefault();
                                    // Get all roles that have this privilege (include lookup to role to grab name)
                                    FilterExpression filterRolePrivileges = new FilterExpression();
                                    filterRolePrivileges.AddCondition("privilegeid", ConditionOperator.Equal, readCOIPrivilege.Id);
                                    QueryExpression queryRolePrivileges = new QueryExpression("roleprivileges");
                                    queryRolePrivileges.NoLock = true;
                                    queryRolePrivileges.ColumnSet = new ColumnSet(new string[] { "roleid" });
                                    queryRolePrivileges.Criteria = filterRolePrivileges;
                                    LinkEntity linkPriv_Roles = new LinkEntity("roleprivileges", "role", "roleid", "roleid", JoinOperator.Inner);
                                    linkPriv_Roles.Columns = new ColumnSet(new string[] { "name" });
                                    queryRolePrivileges.LinkEntities.Add(linkPriv_Roles);
                                    var rolePrivilegesEntity = service.RetrieveMultiple(queryRolePrivileges);
                                    // Get roles for current user (include lookup to role to grab name)
                                    FilterExpression filterUserRoles = new FilterExpression();
                                    filterUserRoles.AddCondition("systemuserid", ConditionOperator.Equal, entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id);
                                    QueryExpression queryUserRoles = new QueryExpression("systemuserroles");
                                    queryUserRoles.NoLock = true;
                                    queryUserRoles.ColumnSet = new ColumnSet(new string[] { "roleid" });
                                    queryUserRoles.Criteria = filterUserRoles;
                                    LinkEntity linkUserRole_Role = new LinkEntity("systemuserroles", "role", "roleid", "roleid", JoinOperator.Inner);
                                    linkUserRole_Role.Columns = new ColumnSet(new string[] { "name" });
                                    queryUserRoles.LinkEntities.Add(linkUserRole_Role);
                                    var userRolesEntity = service.RetrieveMultiple(queryUserRoles);
                                    // FIND Matches
                                    var rolePrivilegesList = rolePrivilegesEntity.Entities.Select(x => x.GetAttributeValue<String>("name"));
                                    var userRolesList = userRolesEntity.Entities.Select(y => y.GetAttributeValue<String>("name"));
                                    var intersectArrays = rolePrivilegesList.Intersect(userRolesList);

                                    if (intersectArrays.Count() > 0)
                                    {
                                        tracer.Trace("Match Found: {0}", intersectArrays.First());
                                        newCoiAssessment["ownerid"] = new EntityReference() { LogicalName = "systemuser", Id = entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id };
                                    }
                                    // END 5241
                                    service.Create(newCoiAssessment);
                                    tracer.Trace("COI created");
                                   
                                }
                                else
                                {
                                    tracer.Trace("User already has a COI Assessment");
                                }

                            }


                        }
                        // Update name of current entity
                        if (assignmentType == "Unassign")
                        {
                            entity["av_name"] = string.Format("Submission '{0}' unassigned on {1}", parentSubmission.GetAttributeValue<string>("av_name"), DateTime.Now.ToLongDateString());
                        }
                        else
                        {
                            entity["av_name"] = assignmentType;
                        }
                        tracer.Trace("End of PreOp");

                    }
                    // External Reviewer (US8970)
                    if (entity.Contains("av_submissionid") && entity.Contains("av_contactid") && entity.GetAttributeValue<EntityReference>("av_contactid") != null)
                    {
                        tracer.Trace("Started external reviewer assignment");
                        Entity contactRecord = service.Retrieve("contact", entity.GetAttributeValue<EntityReference>("av_contactid").Id, new ColumnSet(new string[] { "fullname" }));
                        entity["avtex_reviewername"] = contactRecord.GetAttributeValue<string>("fullname");
                        tracer.Trace("Found contact name");
                        // Find 'external' optionset value
                        int externalValue = GetOptionSetValueValue(context.PrimaryEntityName, "avtex_reviewertype", "External", service);
                        entity["avtex_reviewertype"] = new OptionSetValue(externalValue);
                        tracer.Trace("Found reviewer type value");
                        entity["av_name"] = assignmentType;
                        // Verify that the contact doesn't have a COI first
                        FilterExpression filterCOI = new FilterExpression();
                        filterCOI.AddCondition("av_submissionid", ConditionOperator.Equal, parentSubmission.Id);
                        filterCOI.AddCondition("statecode", ConditionOperator.Equal, 0);
                        filterCOI.AddCondition("av_contactid", ConditionOperator.Equal, entity.GetAttributeValue<EntityReference>("av_contactid").Id);
                        var coiContact = FetchMultipleRecords("av_coiassessment", filterCOI, new ColumnSet(false), service).FirstOrDefault();
                        tracer.Trace("COI fetch for submission {0} contactRecord {1}", parentSubmission.Id, entity.GetAttributeValue<EntityReference>("av_contactid").Id);
                        if (coiContact == null)
                        {
                            tracer.Trace("New COI Needed for external reviewer");
                            Entity newCoiAssessment = new Entity("av_coiassessment");
                            newCoiAssessment["av_contactid"] = entity.GetAttributeValue<EntityReference>("av_contactid");
                            newCoiAssessment["av_submissionid"] = new EntityReference() { LogicalName = parentSubmission.LogicalName, Id = parentSubmission.Id };
                            newCoiAssessment["av_name"] = contactRecord.GetAttributeValue<string>("fullname");
                            service.Create(newCoiAssessment);
                            tracer.Trace("COI created for contact: {0}", contactRecord.GetAttributeValue<string>("fullname"));
                        }
                        // BAA Tech Review creation
                        switch (assignmentType)
                        {
                            case "TEP Reviewer":
                                if (HasExternalCOICleared(parentSubmission.Id, entity.GetAttributeValue<EntityReference>("av_contactid").Id, service, tracer))
                                {
                                    CreateBAATechnicalReviewForExternal(parentSubmission, entity.GetAttributeValue<EntityReference>("av_contactid").Id, externalValue, contactRecord.GetAttributeValue<string>("fullname"), service, tracer);
                                }
                                break;
                            case "SME":
                                if (HasExternalCOICleared(parentSubmission.Id, entity.GetAttributeValue<EntityReference>("av_contactid").Id, service, tracer))
                                {
                                    CreateBAATechnicalReviewForExternal(parentSubmission, entity.GetAttributeValue<EntityReference>("av_contactid").Id, externalValue, contactRecord.GetAttributeValue<string>("fullname"), service, tracer);
                                }
                                // Abstract and Full
                                if (parentSubmissionType.GetAttributeValue<string>("av_name") == "EZ BAA (Abstract)" && HasExternalCOICleared(parentSubmission.Id, entity.GetAttributeValue<EntityReference>("av_contactid").Id, service, tracer))
                                {
                                    CreateAbstractTechnicalReviewForExternal(parentSubmission, entity.GetAttributeValue<EntityReference>("av_contactid").Id, externalValue, contactRecord.GetAttributeValue<string>("fullname"), service, tracer);
                                }
                                //  2290
                                if (parentSubmissionType.GetAttributeValue<string>("av_name") == "EZ BAA (Full Proposal)" && HasExternalCOICleared(parentSubmission.Id, entity.GetAttributeValue<EntityReference>("av_contactid").Id, service, tracer))
                                {
                                    // 11095 Given all the difficulties that this generates for Docusign, we are not automatically creating these anymore
                                    //CreateFullProposalTechnicalReviewForExternal(parentSubmission, entity.GetAttributeValue<EntityReference>("av_contactid").Id, externalValue, contactRecord.GetAttributeValue<string>("fullname"), service, tracer);
                                }

                                break;
                        }
                        // Save external reviewer flag in Contact
                        FilterExpression filterExternalContact = new FilterExpression();
                        filterExternalContact.AddCondition("contactid", ConditionOperator.Equal, entity.GetAttributeValue<EntityReference>("av_contactid").Id);
                        filterExternalContact.AddCondition("avtex_isexternalreviewer", ConditionOperator.Equal, false);
                        filterExternalContact.AddCondition("statecode", ConditionOperator.Equal, 0);
                        var externalContactObject = FetchMultipleRecords("contact", filterExternalContact, new ColumnSet(false), service).FirstOrDefault();
                        if (externalContactObject != null)
                        {
                            Entity updatedContact = new Entity("contact");
                            updatedContact.Id = entity.GetAttributeValue<EntityReference>("av_contactid").Id;
                            updatedContact["avtex_isexternalreviewer"] = true;
                            service.Update(updatedContact);
                        }
                        //
                    }
                }
                if (context.Stage == (int)PluginStages.PostOperation && context.MessageName == "Create")
                {
                    // Initialize first step
                    if (entity.Contains("av_submissionid"))
                    // get parent submission
                    {
                        tracer.Trace("Create POST - Depth {0}", context.Depth);
                        //
                        FilterExpression filterSubmission = new FilterExpression();
                        filterSubmission.AddCondition("av_submissionid", ConditionOperator.Equal, entity.GetAttributeValue<EntityReference>("av_submissionid").Id);

                        var parentSubmission = FetchMultipleRecords("av_submission", filterSubmission, new ColumnSet(new string[] { "av_submissiontypeid" }), service).FirstOrDefault();
                        var parentSubmissionType = service.Retrieve("av_submissiontype", parentSubmission.GetAttributeValue<EntityReference>("av_submissiontypeid").Id, new ColumnSet(new string[] { "av_name" }));
                        //
                        var parentSubmissionId = entity.GetAttributeValue<EntityReference>("av_submissionid").Id;
                        if (context.Depth == 1 && (!entity.Contains("avtex_islaunchedfromflow") || !entity.GetAttributeValue<bool>("avtex_islaunchedfromflow")))
                        {
                            // skip if launched from another plugin or workflow
                            VerifyIfClearedUser(parentSubmissionId, context.InitiatingUserId, service, tracer);
                            // get 1st workflow step
                            FilterExpression filterWorkflowStep = new FilterExpression();
                            filterWorkflowStep.AddCondition("statecode", ConditionOperator.Equal, 0);
                            filterWorkflowStep.AddCondition("av_submissionid", ConditionOperator.Equal, parentSubmissionId);
                            filterWorkflowStep.AddCondition("av_displayorder", ConditionOperator.Equal, 1);
                            filterWorkflowStep.AddCondition("av_datestarted", ConditionOperator.Null);
                            var cleanWorkflowStep = FetchMultipleRecords("av_workflowstep", filterWorkflowStep, new ColumnSet(false), service).FirstOrDefault();
                            if (cleanWorkflowStep != null)
                            {
                                Entity updatedWorkflowStep = new Entity("av_workflowstep");
                                updatedWorkflowStep.Id = cleanWorkflowStep.Id;
                                updatedWorkflowStep["av_datestarted"] = DateTime.UtcNow;
                                updatedWorkflowStep["av_currentlyactive"] = true;
                                service.Update(updatedWorkflowStep);
                            }
                        }
                        // #2049 - Deprecated: Apparently users need to access the submission ONY after they clear their COI
                        //// Side effect of 1581- Since the role 'BARDA CRM User' now can only access their own submissions, we need to share all non-abstract submissions
                        //if (entity.Contains("av_assignedtouserid"))
                        //{
                        //    // Share ONLY if exempted
                        //    EntityReference userReference = new EntityReference() { LogicalName = "systemuser", Id = entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id };
                        //    if (CheckIfExcluded(userReference, new Entity("av_submission") { Id = parentSubmissionId }, tracer, service) || parentSubmissionType.GetAttributeValue<string>("av_name") != "EZ BAA (Abstract)")
                        //    {
                        //        // Share record
                        //        PrincipalAccess userAccess = new PrincipalAccess();
                        //        userAccess.Principal = new EntityReference() { LogicalName = "systemuser", Id = entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id };
                        //        userAccess.AccessMask = AccessRights.ReadAccess | AccessRights.WriteAccess | AccessRights.AppendAccess | AccessRights.AppendToAccess;
                        //        GrantAccessRequest accessRequest = new GrantAccessRequest();
                        //        accessRequest.PrincipalAccess = userAccess;
                        //        accessRequest.Target =
                        //            new EntityReference() { LogicalName = "av_submission", Id = entity.GetAttributeValue<EntityReference>("av_submissionid").Id };
                        //        service.Execute(accessRequest);
                        //        tracer.Trace("Submission was shared.");
                        //    }
                        //}
                        // 10317
                        // Find all submission assignments (internal only), find if associated users belong to subset of roles (leadership), and lastly, find those who cleared their COI
                        // Then share with delete privileges
                        // 10666
                        // For any submission assignment of type RFI, we need to share the parent submission since these require automatic (no COI) access to it
                        if (parentSubmissionType.GetAttributeValue<string>("av_name") == "RFI" && entity.Contains("av_assignedtouserid") && entity["av_assignedtouserid"] != null)
                        {
                            EntityReference userReference = new EntityReference() { LogicalName = "systemuser", Id = entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id };
                            PrincipalAccess userAccess = new PrincipalAccess();
                            userAccess.Principal = userReference;
                            userAccess.AccessMask = AccessRights.ReadAccess | AccessRights.WriteAccess | AccessRights.AppendAccess | AccessRights.AppendToAccess;
                            GrantAccessRequest accessRequest = new GrantAccessRequest();
                            accessRequest.PrincipalAccess = userAccess;
                            accessRequest.Target = entity.GetAttributeValue<EntityReference>("av_submissionid");
                            service.Execute(accessRequest);
                            tracer.Trace($"RFI Submission shared with user {entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id}");
                        }

                        //
                        FilterExpression filterAllowedDeletions = new FilterExpression();
                        filterAllowedDeletions.AddCondition("statecode", ConditionOperator.Equal, 0);
                        filterAllowedDeletions.AddCondition("av_name", ConditionOperator.In,
                            new string[] { "SME", "TEP Reviewer", "Program Officer", "Contract Specialist", "Contracting Officer", "TEP Chair", "Technical Review Observer" });
                        var assignmentTypesOkToDelete = FetchMultipleRecords("av_assignmenttype", filterAllowedDeletions, new ColumnSet(false), service);
                        Guid[] allowedDeletionList = new Guid[assignmentTypesOkToDelete.Count()];
                        for (var i = 0; i < assignmentTypesOkToDelete.Count(); i++)
                        {
                            allowedDeletionList[i] = assignmentTypesOkToDelete[i].Id;
                        }
                        tracer.Trace($"allowedDeletionList length: {allowedDeletionList.Length}");
                        // end 10666
                        FilterExpression filterLeadership = new FilterExpression();
                        filterLeadership.AddCondition("statecode", ConditionOperator.Equal, 0);
                        filterLeadership.AddCondition("av_name", ConditionOperator.In,
                            new string[] { "Program Branch Chief/Designee", "SSA", "TEP Chair", "Program Officer", "Contracting Branch Chief" });
                        var leadershipRoles = FetchMultipleRecords("av_assignmenttype", filterLeadership, new ColumnSet(false), service);
                        Guid[] leadershipAssignmentTypes = new Guid[leadershipRoles.Count()];
                        for (var i = 0; i < leadershipRoles.Count(); i++)
                        {
                            leadershipAssignmentTypes[i] = leadershipRoles[i].Id;
                        }
                        tracer.Trace($"leadershipAssignmentTypes length: {leadershipAssignmentTypes.Length}");
                        // match existing submission assignments && 10666 check
                        if (leadershipRoles.Count() > 0 && leadershipAssignmentTypes.Contains(entity.GetAttributeValue<EntityReference>("av_assignmenttypeid").Id))
                        {
                            tracer.Trace("Checking all submission assignments that can be deleted");
                            FilterExpression filterAssignedLeader = new FilterExpression();
                            filterAssignedLeader.AddCondition("av_assignedtouserid", ConditionOperator.NotNull);
                            filterAssignedLeader.AddCondition("av_submissionid", ConditionOperator.Equal, parentSubmission.Id);
                       

                            filterAssignedLeader.AddCondition(new ConditionExpression("av_assignmenttypeid", ConditionOperator.In, allowedDeletionList));
                            filterAssignedLeader.AddCondition("statecode", ConditionOperator.Equal, 0);
                            var deleteableList = FetchMultipleRecords("av_workflowstepassignment", filterAssignedLeader, new ColumnSet(false), service);
                            if ((parentSubmissionType.GetAttributeValue<string>("av_name") != "RFI" && CheckIfClearedUser(parentSubmission.Id, entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id, service, tracer)) || parentSubmissionType.GetAttributeValue<string>("av_name") == "RFI")
                            {
                                tracer.Trace($"Deleteable dispositions: {deleteableList.Count}");
                                foreach (var singleAssignment in deleteableList)
                                {
                                    PrincipalAccess userAccess = new PrincipalAccess();
                                    userAccess.Principal = new EntityReference() { LogicalName = "systemuser", Id = entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id };
                                    userAccess.AccessMask = AccessRights.DeleteAccess;
                                    GrantAccessRequest accessRequest = new GrantAccessRequest();
                                    accessRequest.PrincipalAccess = userAccess;
                                    accessRequest.Target = new EntityReference() { LogicalName = entity.LogicalName, Id = singleAssignment.Id };
                                    service.Execute(accessRequest);
                                    tracer.Trace($"User {entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id} allowed to delete submission assignment: {singleAssignment.Id}");
                                }
                            }
                        }
                        // end 10317
                    }
                }
            }
            catch (Exception e)
            {
                throw new InvalidPluginExecutionException(e.Message);
            }
        }

        #region helpers

        public void VerifyIfClearedUser(Guid submissionId, Guid userId, IOrganizationService service, ITracingService tracer)
        {
            // First check if current user is excluded from COI
            bool isExcluded = CheckIfExcluded(new EntityReference() { LogicalName = "systemuser", Id = userId }, submissionId, tracer, service);
            if (isExcluded)
            {
                return;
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
                throw new InvalidPluginExecutionException("Cannot update disposition until a COI Assessment record is created for current user.");
            }
            else
            {
                if (associatedCOI.Contains("avtex_overallstatus"))
                {
                    var coiStatus = GetOptionSetValueLabel("av_coiassessment", "avtex_overallstatus", associatedCOI.GetAttributeValue<OptionSetValue>("avtex_overallstatus").Value, service);
                    if (coiStatus != "No Conflict" && coiStatus != "Override Conflict")
                    {
                        throw new InvalidPluginExecutionException("Cannot update disposition until COI clears.");
                    }
                    else
                    {
                        tracer.Trace("COI Passed");
                    }
                }
                else
                {
                    throw new InvalidPluginExecutionException("Cannot update disposition until COI clears.");
                }
            }
        }

        public bool CheckIfClearedUser(Guid submissionId, Guid userId, IOrganizationService service, ITracingService tracer)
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

        public bool HasCOICleared(Guid submissionId, Guid userId, IOrganizationService service, ITracingService tracer)
        {
            bool canCreate = false;
            // First check if current user is excluded from COI
            bool isExcluded = CheckIfExcluded(new EntityReference() { LogicalName = "systemuser", Id = userId }, submissionId, tracer, service);
            if (isExcluded)
            {
                canCreate = true;
            }
            // Check if user does have a COI or needs to create one
            //
            FilterExpression filterCOI = new FilterExpression();
            filterCOI.AddCondition("statecode", ConditionOperator.Equal, 0);
            filterCOI.AddCondition("av_submissionid", ConditionOperator.Equal, submissionId);
            filterCOI.AddCondition("av_userid", ConditionOperator.Equal, userId);
            var associatedCOI = FetchMultipleRecords("av_coiassessment", filterCOI, new ColumnSet(new string[] { "avtex_overallstatus" }), service).FirstOrDefault();
            if (associatedCOI != null)
            {
                if (associatedCOI.Contains("avtex_overallstatus"))
                {
                    var coiStatus = GetOptionSetValueLabel("av_coiassessment", "avtex_overallstatus", associatedCOI.GetAttributeValue<OptionSetValue>("avtex_overallstatus").Value, service);
                    if (coiStatus == "No Conflict" || coiStatus == "Override Conflict")
                    {
                        canCreate = true;
                    }
                }
            }
            return canCreate;
        }

        public bool HasExternalCOICleared(Guid submissionId, Guid contactId, IOrganizationService service, ITracingService tracer) 
        {
            tracer.Trace("Looking for existing COI external");
            bool canCreate = false;
            // Has contact cleared COI?
            FilterExpression filterCOI = new FilterExpression();
            filterCOI.AddCondition("statecode", ConditionOperator.Equal, 0);
            filterCOI.AddCondition("av_submissionid", ConditionOperator.Equal, submissionId);
            filterCOI.AddCondition("av_contactid", ConditionOperator.Equal, contactId);
            var associatedCOI = FetchMultipleRecords("av_coiassessment", filterCOI, new ColumnSet(new string[] { "avtex_overallstatus" }), service).FirstOrDefault();
            if (associatedCOI != null)
            {
                if (associatedCOI.Contains("avtex_overallstatus"))
                {
                    var coiStatus = GetOptionSetValueLabel("av_coiassessment", "avtex_overallstatus", associatedCOI.GetAttributeValue<OptionSetValue>("avtex_overallstatus").Value, service);
                    if (coiStatus == "No Conflict" || coiStatus == "Override Conflict")
                    {
                        canCreate = true;
                    }
                }
            }
            return canCreate;
        }

        private bool CheckIfExcluded(EntityReference entityReference, Guid entityId, ITracingService tracer, IOrganizationService service)
        {
            tracer.Trace($"Submission ID: {entityId}");
            // 1624
            Entity entity = service.Retrieve("av_submission", entityId, new ColumnSet(new string[] { "av_submissiontypeid" }));
            return CheckIfExcluded(entityReference, entity, tracer, service);
        }

        private bool CheckIfExcluded(EntityReference userReference, Entity submissionEntity, ITracingService tracer, IOrganizationService service)
        {
            // 1624
            bool isExcluded = false;
            // 10651 Exclude from COI requirement to RFI
            tracer.Trace($"SubmissionTypeID =  {submissionEntity.GetAttributeValue<EntityReference>("av_submissiontypeid").Id}");
            var submissionTypeRecord = service.Retrieve("av_submissiontype", submissionEntity.GetAttributeValue<EntityReference>("av_submissiontypeid").Id, new ColumnSet(new string[] { "av_name" }));
            if (submissionTypeRecord.GetAttributeValue<string>("av_name") == "RFI")
            {
                return true;
            }
            // end 10651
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

        public void ConnectPrivateDocuments(Guid submissionId, EntityReference user, string typeDocument, IOrganizationService service, ITracingService tracer)
        {
            tracer.Trace("entered ConnectPrivateDocuments");
            // First verify if user is exempted from COI
            Entity mainSubmission = service.Retrieve("av_submission", submissionId, new ColumnSet(new string[] { "av_submissiontypeid" }));
            var exemptedFromCOI = CheckIfExcluded(user, mainSubmission, tracer, service);
            // Verify if COI cleared
            FilterExpression filterCOI = new FilterExpression();
            filterCOI.AddCondition("av_submissionid", ConditionOperator.Equal, submissionId);
            filterCOI.AddCondition("statecode", ConditionOperator.Equal, 0);
            filterCOI.AddCondition("av_userid", ConditionOperator.Equal, user.Id);
            var coiUser = FetchMultipleRecords("av_coiassessment", filterCOI, new ColumnSet(new string[] { "avtex_overallstatus" }), service).FirstOrDefault();
            if (coiUser != null)
            {
                var clearedStatus = GetOptionSetValueLabel("av_coiassessment", "avtex_overallstatus", coiUser.GetAttributeValue<OptionSetValue>("avtex_overallstatus").Value, service);
                if (clearedStatus == "No Conflict" || clearedStatus == "Override Conflict")
                {
                    tracer.Trace("COI Passed: Private Access setup");
                    CreatePrivateDocumentConnection(typeDocument, submissionId, user.Id, tracer, service);
                }
            }
            else if (exemptedFromCOI)
            {
                tracer.Trace("Exempted: Private Access setup");
                CreatePrivateDocumentConnection(typeDocument, submissionId, user.Id, tracer, service);
            }
        }

        public void CreatePrivateDocumentConnection(string typeDocument, Guid submissionId, Guid userId, ITracingService tracer, IOrganizationService service)
        {
            // get Reviewer connectionrole
            FilterExpression filterConnectionRole = new FilterExpression();
            filterConnectionRole.AddCondition("name", ConditionOperator.Equal, "Reviewer");
            var reviewerConnectionRole = FetchMultipleRecords("connectionrole", filterConnectionRole, new ColumnSet(false), service).FirstOrDefault();

            FilterExpression filterPrivateDocument = new FilterExpression();
            filterPrivateDocument.AddCondition("avtex_submissionid", ConditionOperator.Equal, submissionId);
            filterPrivateDocument.AddCondition("statecode", ConditionOperator.Equal, 0);
            List<Entity> privateDocuments = new List<Entity>();
            if (typeDocument == "TECH")
            {
                privateDocuments = FetchMultipleRecords("avtex_technicaldocument", filterPrivateDocument, new ColumnSet(false), service);
            }
            else if (typeDocument == "COST")
            {
                privateDocuments = FetchMultipleRecords("avtex_costproposal", filterPrivateDocument, new ColumnSet(false), service);
            }
            tracer.Trace("About to create TEP Connections");
            foreach (var singleProposal in privateDocuments)
            {
                // first check if the connection already exist
                var alreadyConnected = false;
                FilterExpression filterConnection = new FilterExpression();
                filterConnection.AddCondition("record1id", ConditionOperator.Equal, singleProposal.Id);
                filterConnection.AddCondition("record2id", ConditionOperator.Equal, userId);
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
                    newConnection["record2id"] = new EntityReference() { LogicalName = "systemuser", Id = userId };
                    if (reviewerConnectionRole != null)
                    {
                        newConnection["record2roleid"] = new EntityReference() { LogicalName = reviewerConnectionRole.LogicalName, Id = reviewerConnectionRole.Id };
                    }
                    service.Create(newConnection);
                }
            }
        }

        public void ConnectBAATechnicalReview(Entity submissionRecord, Guid userId, IOrganizationService service, ITracingService tracer)
        {
            if (HasCOICleared(submissionRecord.Id, userId, service, tracer))
            {
                // 2120
                // fetch existing BAA tech reviews
                FilterExpression filterExisting = new FilterExpression();
                filterExisting.AddCondition("statecode", ConditionOperator.Equal, 0);
                filterExisting.AddCondition("avtex_submissionid", ConditionOperator.Equal, submissionRecord.Id);
                var existingTEPReview = FetchMultipleRecords("avtex_baatechnicalreview", filterExisting, new ColumnSet(false), service);
                foreach (var singleBaaTechReview in existingTEPReview)
                {
                    PrincipalAccess userAccess = new PrincipalAccess();
                    userAccess.Principal = new EntityReference() { LogicalName = "systemuser", Id = userId };
                    userAccess.AccessMask = AccessRights.ReadAccess;
                    GrantAccessRequest accessRequest = new GrantAccessRequest();
                    accessRequest.PrincipalAccess = userAccess;
                    accessRequest.Target = new EntityReference() { LogicalName = "avtex_baatechnicalreview", Id = singleBaaTechReview.Id };
                    service.Execute(accessRequest);
                    tracer.Trace("Shared {0} with TEP Chair successful", singleBaaTechReview.Id);
                }
            }
        }

        public void CreateBAATechnicalReview(Entity submissionRecord, Guid userId, string reviewerName, IOrganizationService service, ITracingService tracer)
        {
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
                Entity newTepreview = new Entity("avtex_baatechnicalreview");
                newTepreview["avtex_submissionid"] = submissionRecord.ToEntityReference();
                newTepreview["avtex_name"] = string.Format("Technical Review - {0}", submissionName);
                newTepreview["ownerid"] = new EntityReference() { LogicalName = "systemuser", Id = userId };
                newTepreview["avtex_reviewername"] = reviewerName;
                Guid newBaaReviewId = service.Create(newTepreview);
                tracer.Trace("New BAATechReview created ({0})", newBaaReviewId);
                // Share based on spreadsheet 2120
                FilterExpression filterTEPChair = new FilterExpression();
                filterTEPChair.AddCondition("statecode", ConditionOperator.Equal, 0);
                filterTEPChair.AddCondition("av_name", ConditionOperator.In, new string[] { "Contracting Officer", "TEP Chair", "Program Branch Chief/Designee", "Program Officer",
                    "Contracting Branch Chief", "SSEB", "SSA"});
                var tepChairId = FetchMultipleRecords("av_assignmenttype", filterTEPChair, new ColumnSet(false), service);
                //
                if (tepChairId.Count() > 0)
                {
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
                        if (CheckIfClearedUser(submissionRecord.Id, singleAssignment.GetAttributeValue<EntityReference>("av_assignedtouserid").Id, service, tracer))
                        {
                            PrincipalAccess userAccess = new PrincipalAccess();
                            userAccess.Principal = singleAssignment.GetAttributeValue<EntityReference>("av_assignedtouserid");
                            userAccess.AccessMask = AccessRights.ReadAccess;
                            GrantAccessRequest accessRequest = new GrantAccessRequest();
                            accessRequest.PrincipalAccess = userAccess;
                            accessRequest.Target = new EntityReference() { LogicalName = "avtex_baatechnicalreview", Id = newBaaReviewId };
                            service.Execute(accessRequest);
                            tracer.Trace("Share new BAA Tech with {0} successful", singleAssignment.GetAttributeValue<EntityReference>("av_assignedtouserid").Id);
                        }
                    }
                }
            }
        }
        // 8970
        public void CreateBAATechnicalReviewForExternal(Entity submissionRecord, Guid contactId, int reviewerType, string reviewerName, IOrganizationService service, ITracingService tracer)
        {
            // Create BAA Tech Review record if it doesn't exist already
            FilterExpression filterExisting = new FilterExpression();
            filterExisting.AddCondition("statecode", ConditionOperator.Equal, 0);
            filterExisting.AddCondition("avtex_submissionid", ConditionOperator.Equal, submissionRecord.Id);
            filterExisting.AddCondition("avtex_contactreadonlyid", ConditionOperator.Equal, contactId);
            var existingTEPReview = FetchMultipleRecords("avtex_baatechnicalreview", filterExisting, new ColumnSet(false), service).FirstOrDefault();
            if (existingTEPReview == null)
            {
                tracer.Trace("New BAATechReview for external reviewer needed");
                var submissionName = submissionRecord.GetAttributeValue<string>("av_name");
                Entity newTepreview = new Entity("avtex_baatechnicalreview");
                newTepreview["avtex_submissionid"] = submissionRecord.ToEntityReference();
                newTepreview["avtex_name"] = string.Format("Technical Review - {0}", submissionName);
                newTepreview["avtex_contacteditid"] = new EntityReference() { LogicalName = "contact", Id = contactId };
                newTepreview["avtex_contactreadonlyid"] = new EntityReference() { LogicalName = "contact", Id = contactId };
                newTepreview["avtex_reviewertype"] = new OptionSetValue(reviewerType);
                newTepreview["avtex_reviewername"] = reviewerName;
                Guid newBaaReviewId = service.Create(newTepreview);
                tracer.Trace("New BAATechReview created ({0})", newBaaReviewId);
                // Share based on spreadsheet 2120
                FilterExpression filterTEPChair = new FilterExpression();
                filterTEPChair.AddCondition("statecode", ConditionOperator.Equal, 0);
                filterTEPChair.AddCondition("av_name", ConditionOperator.In, new string[] { "Contracting Officer", "TEP Chair", "Program Branch Chief/Designee", "Program Officer",
                    "Contracting Branch Chief", "SSEB", "SSA"});
                var tepChairId = FetchMultipleRecords("av_assignmenttype", filterTEPChair, new ColumnSet(false), service);
                //
                if (tepChairId.Count() > 0)
                {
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
                        if (CheckIfClearedUser(submissionRecord.Id, singleAssignment.GetAttributeValue<EntityReference>("av_assignedtouserid").Id, service, tracer))
                        {
                            PrincipalAccess userAccess = new PrincipalAccess();
                            userAccess.Principal = singleAssignment.GetAttributeValue<EntityReference>("av_assignedtouserid");
                            userAccess.AccessMask = AccessRights.ReadAccess;
                            GrantAccessRequest accessRequest = new GrantAccessRequest();
                            accessRequest.PrincipalAccess = userAccess;
                            accessRequest.Target = new EntityReference() { LogicalName = "avtex_baatechnicalreview", Id = newBaaReviewId };
                            service.Execute(accessRequest);
                            tracer.Trace("Share new BAA Tech with {0} successful", singleAssignment.GetAttributeValue<EntityReference>("av_assignedtouserid").Id);
                        }
                    }
                }
            }
        }
        //2274
        public void CreateAbstractTechnicalReview(Entity submissionRecord, Guid userId, string reviewerName, IOrganizationService service, ITracingService tracer)
        {
            // Create Abstract Tech Review record if it doesn't exist already
            FilterExpression filterExisting = new FilterExpression();
            filterExisting.AddCondition("statecode", ConditionOperator.Equal, 0);
            filterExisting.AddCondition("avtex_submissionid", ConditionOperator.Equal, submissionRecord.Id);
            filterExisting.AddCondition("ownerid", ConditionOperator.Equal, userId);
            var existingAbstractReview = FetchMultipleRecords("avtex_abstracttechnicalreview", filterExisting, new ColumnSet(false), service).FirstOrDefault();
            if (existingAbstractReview == null)
            {
                tracer.Trace("New AbstractTechReview needed");
                var submissionName = submissionRecord.GetAttributeValue<string>("av_name");
                Entity newAbstractreview = new Entity("avtex_abstracttechnicalreview");
                newAbstractreview["avtex_submissionid"] = submissionRecord.ToEntityReference();
                newAbstractreview["avtex_name"] = string.Format("Abstract Review - {0}", submissionName);
                newAbstractreview["ownerid"] = new EntityReference() { LogicalName = "systemuser", Id = userId };
                newAbstractreview["avtex_reviewername"] = reviewerName;
                Guid newBaaReviewId = service.Create(newAbstractreview);
                tracer.Trace("New AbstractTechReview created ({0})", newBaaReviewId);
            }
        }
        //8970
        public void CreateAbstractTechnicalReviewForExternal(Entity submissionRecord, Guid contactId, int reviewerType, string reviewerName, IOrganizationService service, ITracingService tracer)
        {
            // Create Abstract Tech Review record if it doesn't exist already
            FilterExpression filterExisting = new FilterExpression();
            filterExisting.AddCondition("statecode", ConditionOperator.Equal, 0);
            filterExisting.AddCondition("avtex_submissionid", ConditionOperator.Equal, submissionRecord.Id);
            filterExisting.AddCondition("avtex_externalreviewerreadonlyid", ConditionOperator.Equal, contactId);
            var existingAbstractReview = FetchMultipleRecords("avtex_abstracttechnicalreview", filterExisting, new ColumnSet(false), service).FirstOrDefault();
            if (existingAbstractReview == null)
            {
                tracer.Trace("New AbstractTechReview needed");
                var submissionName = submissionRecord.GetAttributeValue<string>("av_name");
                Entity newAbstractreview = new Entity("avtex_abstracttechnicalreview");
                newAbstractreview["avtex_submissionid"] = submissionRecord.ToEntityReference();
                newAbstractreview["avtex_name"] = string.Format("Abstract Review - {0}", submissionName);
                newAbstractreview["avtex_externalreviewerreadonlyid"] = new EntityReference() { LogicalName = "contact", Id = contactId };
                newAbstractreview["avtex_portalcontact"] = new EntityReference() { LogicalName = "contact", Id = contactId };
                newAbstractreview["avtex_reviewertype"] = new OptionSetValue(reviewerType);
                newAbstractreview["avtex_reviewername"] = reviewerName;
                Guid newBaaReviewId = service.Create(newAbstractreview);
                tracer.Trace("New AbstractTechReview created ({0})", newBaaReviewId);
            }
        }

        // end 8970
        public void GetReadOnlyAccessToAbstractReviews(Entity submissionRecord, Guid userId, IOrganizationService service, ITracingService tracer)
        {
            FilterExpression filterAllAbstract = new FilterExpression();
            filterAllAbstract.AddCondition("avtex_submissionid", ConditionOperator.Equal, submissionRecord.Id);
            filterAllAbstract.AddCondition("statecode", ConditionOperator.Equal, 0);
            List<Entity> abstractList = FetchMultipleRecords("avtex_abstracttechnicalreview", filterAllAbstract, new ColumnSet(false), service);
            foreach (var singleAbstract in abstractList)
            {
                tracer.Trace("Connecting abstract {0} at {1}", singleAbstract.Id, DateTime.Now);
                PrincipalAccess userAccess = new PrincipalAccess();
                userAccess.Principal = new EntityReference() { LogicalName = "systemuser", Id = userId };
                userAccess.AccessMask = AccessRights.ReadAccess;
                GrantAccessRequest accessRequest = new GrantAccessRequest();
                accessRequest.PrincipalAccess = userAccess;
                accessRequest.Target = new EntityReference() { LogicalName = "avtex_abstracttechnicalreview", Id = singleAbstract.Id };
                service.Execute(accessRequest);
            }
        }

        // 2290
        public void CreateFullProposalTechnicalReview(Entity submissionRecord, Guid userId, string reviewerName, IOrganizationService service, ITracingService tracer)
        {
            // Create Full Proposal Tech Review record if it doesn't exist already
            FilterExpression filterExisting = new FilterExpression();
            filterExisting.AddCondition("statecode", ConditionOperator.Equal, 0);
            filterExisting.AddCondition("avtex_submissionid", ConditionOperator.Equal, submissionRecord.Id);
            filterExisting.AddCondition("ownerid", ConditionOperator.Equal, userId);
            var existingAbstractReview = FetchMultipleRecords("avtex_fullproposaltechnicalreview", filterExisting, new ColumnSet(false), service).FirstOrDefault();
            if (existingAbstractReview == null)
            {
                tracer.Trace("New FullProposalTechReview needed");
                var submissionName = submissionRecord.GetAttributeValue<string>("av_name");
                Entity newFullProposalReview = new Entity("avtex_fullproposaltechnicalreview");
                newFullProposalReview["avtex_submissionid"] = submissionRecord.ToEntityReference();
                newFullProposalReview["avtex_name"] = string.Format("Full Proposal Review - {0}", submissionName);
                newFullProposalReview["ownerid"] = new EntityReference() { LogicalName = "systemuser", Id = userId };
                newFullProposalReview["avtex_reviewername"] = reviewerName;
                Guid newBaaReviewId = service.Create(newFullProposalReview);
                tracer.Trace("New FullProposalTechReview created ({0})", newBaaReviewId);
            }
        }

        // 8970
        public void CreateFullProposalTechnicalReviewForExternal(Entity submissionRecord, Guid contactId, int reviewerType, string reviewerName, IOrganizationService service, ITracingService tracer)
        {
            // Create Full Proposal Tech Review record if it doesn't exist already
            FilterExpression filterExisting = new FilterExpression();
            filterExisting.AddCondition("statecode", ConditionOperator.Equal, 0);
            filterExisting.AddCondition("avtex_submissionid", ConditionOperator.Equal, submissionRecord.Id);
            filterExisting.AddCondition("avtex_contactreadonlyid", ConditionOperator.Equal, contactId);
            var existingAbstractReview = FetchMultipleRecords("avtex_fullproposaltechnicalreview", filterExisting, new ColumnSet(false), service).FirstOrDefault();
            if (existingAbstractReview == null)
            {
                tracer.Trace("New FullProposalTechReview needed");
                var submissionName = submissionRecord.GetAttributeValue<string>("av_name");
                Entity newFullProposalReview = new Entity("avtex_fullproposaltechnicalreview");
                newFullProposalReview["avtex_submissionid"] = submissionRecord.ToEntityReference();
                newFullProposalReview["avtex_name"] = string.Format("Full Proposal Review - {0}", submissionName);
                newFullProposalReview["avtex_contactreadonlyid"] = new EntityReference() { LogicalName = "contact", Id = contactId };
                newFullProposalReview["avtex_portalcontact"] = new EntityReference() { LogicalName = "contact", Id = contactId };
                newFullProposalReview["avtex_reviewertype"] = reviewerType;
                newFullProposalReview["avtex_reviewername"] = reviewerName;
                Guid newBaaReviewId = service.Create(newFullProposalReview);
                tracer.Trace("New FullProposalTechReview created ({0})", newBaaReviewId);
            }
        }

        // end 8970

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
                RetrieveAsIfPublished = false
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

        public enum PluginStages
        {
            PreValidation = 10,
            PreOperation = 20,
            MainOperation = 30,
            PostOperation = 40
        }
        #endregion 
    }
}