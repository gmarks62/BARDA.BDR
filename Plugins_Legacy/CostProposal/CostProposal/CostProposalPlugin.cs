using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CostProposal
{
    public class CostProposalPlugin : IPlugin
    {
        #region Secure/Unsecure Configuration Setup
        private string _secureConfig = null;
        private string _unsecureConfig = null;

        public CostProposalPlugin(string unsecureConfig, string secureConfig)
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
                Entity entity = (Entity)context.InputParameters["Target"];
                // As per 4205 & 6291, the following block should not run since 1) Cost Proposals are only for BAA (Full Proposal) or BAA (Proposal) 2) Dispositions #3 or #5 will not have been completed when the Cost Proposal header is created
                //if (context.Stage == (int)PluginStages.PostOperation && context.MessageName == "Create" && entity.Contains("avtex_submissionid"))
                //{
                //    var parentSubmission = entity.GetAttributeValue<EntityReference>("avtex_submissionid");
                //    // get Reviewer connectionrole
                //    FilterExpression filterConnectionRole = new FilterExpression();
                //    filterConnectionRole.AddCondition("name", ConditionOperator.Equal, "Reviewer");
                //    var reviewerConnectionRole = FetchMultipleRecords("connectionrole", filterConnectionRole, new ColumnSet(false), service).FirstOrDefault();

                //    FilterExpression filterTEPChair = new FilterExpression();
                //    filterTEPChair.AddCondition("statecode", ConditionOperator.Equal, 0);
                //    // #2032 added Contracting Branch Chief - #2033 added "Contract Specialist"
                //    filterTEPChair.AddCondition("av_name", ConditionOperator.In, new string[] { "Contracting Officer", "Cost Reviewer", "Sub-Cost Reviewer",
                //        "Contracting Branch Chief", "Contract Specialist" });
                //    var tepChairId = FetchMultipleRecords("av_assignmenttype", filterTEPChair, new ColumnSet(false), service);
                //    //
                //    if (tepChairId.Count() > 0)
                //    {
                //        tracer.Trace("Contracting Officer, Cost Reviewer, Sub - Cost Reviewer, Contracting Branch Chief, Contract Specialist");
                //        FilterExpression filterAssignment = new FilterExpression();
                //        //filterAssignment.AddCondition("av_assignedtouserid", ConditionOperator.Equal, user.Id);
                //        filterAssignment.AddCondition("av_submissionid", ConditionOperator.Equal, parentSubmission.Id);
                //        Guid[] costReviewerIds = new Guid[tepChairId.Count()];
                //        for (var i = 0; i < tepChairId.Count(); i++)
                //        {
                //            costReviewerIds[i] = tepChairId[i].Id;
                //        }
                //        filterAssignment.AddCondition(new ConditionExpression("av_assignmenttypeid", ConditionOperator.In, costReviewerIds));
                //        filterAssignment.AddCondition("statecode", ConditionOperator.Equal, 0);
                //        var tepAssignments = FetchMultipleRecords("av_workflowstepassignment", filterAssignment, new ColumnSet(new string[] { "av_assignedtouserid" }), service);
                //        if (tepAssignments.Count() > 0)
                //        {
                //            foreach (var singleAuthorization in tepAssignments)
                //            {
                //                var user = singleAuthorization.GetAttributeValue<EntityReference>("av_assignedtouserid");
                //                bool isExcluded = CheckIfExcluded(new EntityReference() { LogicalName = "systemuser", Id = user.Id }, parentSubmission.Id, tracer, service);
                //                if (COIVerified(user.Id, parentSubmission.Id, service, tracer) || isExcluded)
                //                {
                //                    tracer.Trace("Contracting Officer/Sub-Cost Reviewer/.. Submission Assignment found");
                //                    // first check if the connection already exist
                //                    var alreadyConnectedChair = false;
                //                    FilterExpression filterChairConnection = new FilterExpression();
                //                    filterChairConnection.AddCondition("record1id", ConditionOperator.Equal, context.PrimaryEntityId);
                //                    filterChairConnection.AddCondition("record2id", ConditionOperator.Equal, user.Id);
                //                    if (reviewerConnectionRole != null)
                //                    {
                //                        filterChairConnection.AddCondition("record2roleid", ConditionOperator.Equal, reviewerConnectionRole.Id);
                //                    }
                //                    var oldChairConnection = FetchMultipleRecords("connection", filterChairConnection, new ColumnSet(false), service).FirstOrDefault();
                //                    if (oldChairConnection != null)
                //                    {
                //                        alreadyConnectedChair = true;
                //                    }
                //                    if (!alreadyConnectedChair)
                //                    //
                //                    {
                //                        Entity newChairConnection = new Entity("connection");
                //                        newChairConnection["record1id"] = new EntityReference() { LogicalName = context.PrimaryEntityName, Id = context.PrimaryEntityId };
                //                        newChairConnection["record2id"] = user;
                //                        if (reviewerConnectionRole != null)
                //                        {
                //                            newChairConnection["record2roleid"] = new EntityReference() { LogicalName = reviewerConnectionRole.LogicalName, Id = reviewerConnectionRole.Id };
                //                        }
                //                        service.Create(newChairConnection);
                //                    }
                //                }
                //            }
                //        }
                //    }
                //}
                if (context.Stage == (int)PluginStages.PreOperation && context.MessageName == "Update")
                {
                    if (entity.Contains("avtex_filename"))
                    {
                        if (entity["avtex_filename"] != null)
                        {
                            tracer.Trace("Attachment changed");
                            FilterExpression filterDocument = new FilterExpression();
                            filterDocument.AddCondition("fileattachmentid", ConditionOperator.Equal, new Guid(entity["avtex_filename"].ToString()));
                            var attachment = FetchMultipleRecords("fileattachment", filterDocument, new ColumnSet(new string[] { "filename", "createdon" }), service).FirstOrDefault();
                            if (attachment != null)
                            {
                                entity["avtex_actualfilename"] = attachment.GetAttributeValue<string>("filename");
                                entity["avtex_fileuploadedon"] = attachment.GetAttributeValue<DateTime>("createdon");
                                tracer.Trace("New file info preserved");
                            }
                        }
                        else
                        {
                            entity["avtex_actualfilename"] = "";
                            entity["avtex_fileuploadedon"] = null;
                            tracer.Trace("File info cleared");
                        }
                    }
                }
            }
            catch (Exception e)
            {
                throw new InvalidPluginExecutionException(e.Message);
            }
        }

        private bool COIVerified(Guid userId, Guid submissionId, IOrganizationService service, ITracingService tracer)
        {
            bool isVerified = false;
            FilterExpression filterVerified = new FilterExpression();
            filterVerified.AddCondition("statecode", ConditionOperator.Equal, 0);
            filterVerified.AddCondition("av_submissionid", ConditionOperator.Equal, submissionId);
            filterVerified.AddCondition("av_userid", ConditionOperator.Equal, userId);
            var coiAssessment = FetchMultipleRecords("av_coiassessment", filterVerified, new ColumnSet(new string[] { "avtex_overallstatus" }), service).FirstOrDefault();
            if (coiAssessment != null)
            {
                if (coiAssessment.Contains("avtex_overallstatus"))
                {
                    var overallStatus = GetOptionSetValueLabel("av_coiassessment", "avtex_overallstatus", coiAssessment.GetAttributeValue<OptionSetValue>("avtex_overallstatus").Value, service);
                    if (overallStatus == "No Conflict" || overallStatus == "Override Conflict")
                    {
                        isVerified = true;
                    }
                }
            }

            return isVerified;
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

        private bool CheckIfExcluded(EntityReference entityReference, Guid entityId, ITracingService tracer, IOrganizationService service)
        {
            // 1624
            Entity entity = service.Retrieve("av_submission", entityId, new ColumnSet(false));
            return CheckIfExcluded(entityReference, entity, tracer, service);
        }

        private bool CheckIfExcluded(EntityReference entityReference, Entity entity, ITracingService tracer, IOrganizationService service)
        {
            // 1624
            bool isExcluded = false;
            List<Guid> shouldExclude = new List<Guid>();
            List<Guid> shouldInclude = new List<Guid>();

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
            filterAssignments.AddCondition("av_submissionid", ConditionOperator.Equal, entity.Id);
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
                                                  where x.Equals(entityReference.Id)
                                                  select x;
            if (belongsToExcluded.Count() > 0)
            {
                isExcluded = true;
                tracer.Trace("Should be excluded");
            }
            IEnumerable<Guid> belongsToIncluded = from x in shouldInclude
                                                  where x.Equals(entityReference.Id)
                                                  select x;
            if (belongsToIncluded.Count() > 0)
            {
                isExcluded = false;
                tracer.Trace("Should NOT be excluded");
            }

            return isExcluded;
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