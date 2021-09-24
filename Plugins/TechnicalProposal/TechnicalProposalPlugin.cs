using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Linq;

namespace TechnicalProposal
{
    public class TechnicalProposalPlugin : IPlugin
    {
        #region Secure/Unsecure Configuration Setup
        private string _secureConfig = null;
        private string _unsecureConfig = null;

        public TechnicalProposalPlugin(string unsecureConfig, string secureConfig)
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

                if (context.Stage == (int)PluginStages.PostOperation && context.MessageName == "Create" && entity.Contains("avtex_submissionid"))
                {
                    var parentSubmission = entity.GetAttributeValue<EntityReference>("avtex_submissionid");
                    // Browse for Submission Assignments of type TEP Chair and TEP Reviewer
                    // get Reviewer connectionrole
                    FilterExpression filterConnectionRole = new FilterExpression();
                    filterConnectionRole.AddCondition("name", ConditionOperator.Equal, "Reviewer");
                    var reviewerConnectionRole = FetchMultipleRecords("connectionrole", filterConnectionRole, new ColumnSet(false), service).FirstOrDefault();
                    // Get "TEP Reviewer" lookup value
                    FilterExpression filterTEPReviewer = new FilterExpression();
                    filterTEPReviewer.AddCondition("statecode", ConditionOperator.Equal, 0);
                    filterTEPReviewer.AddCondition("av_name", ConditionOperator.In, new string[] { "TEP Reviewer", "TEP Chair", "Cost Reviewer",
                        "Sub-Cost Reviewer", "Program Branch Chief/Designee", "SSEB", "SSA", "Technical Review Observer", "Contracting Branch Chief", "Contract Specialist" }); // cost reviewers as per #824 PBC,sseb,ssa for #1614/ Technical Review Observer #1702/ "Contracting Branch Chief" #2032
                    var tepReviewerId = FetchMultipleRecords("av_assignmenttype", filterTEPReviewer, new ColumnSet(false), service);
                    //
                    if (tepReviewerId.Count() > 0)
                    {
                        tracer.Trace("TEP Reviewer / TEP Chair/ plus...");
                        FilterExpression filterAssignment = new FilterExpression();
                        //filterAssignment.AddCondition("av_assignedtouserid", ConditionOperator.Equal, user.Id);
                        filterAssignment.AddCondition("av_submissionid", ConditionOperator.Equal, parentSubmission.Id);
                        Guid[] reviewerIds = new Guid[tepReviewerId.Count()];
                        for (var i = 0; i < tepReviewerId.Count(); i++)
                        {
                            reviewerIds[i] = tepReviewerId[i].Id;
                        }

                        filterAssignment.AddCondition(new ConditionExpression("av_assignmenttypeid", ConditionOperator.In, reviewerIds));
                        filterAssignment.AddCondition("statecode", ConditionOperator.Equal, 0);
                        var tepAssignments = FetchMultipleRecords("av_workflowstepassignment", filterAssignment, new ColumnSet(new string[] { "av_assignedtouserid" }), service);
                        if (tepAssignments.Count() > 0)
                        {
                            foreach (var singleAuthorization in tepAssignments)
                            {
                                var user = singleAuthorization.GetAttributeValue<EntityReference>("av_assignedtouserid");
                                bool isExcluded = CheckIfExcluded(new EntityReference() { LogicalName = "systemuser", Id = user.Id }, parentSubmission.Id, tracer, service);
                                if (COIVerified(user.Id, parentSubmission.Id, service, tracer) || isExcluded)
                                {
                                    tracer.Trace("TEP found");
                                    // first check if the connection already exist
                                    var alreadyConnected = false;
                                    FilterExpression filterConnection = new FilterExpression();
                                    filterConnection.AddCondition("record1id", ConditionOperator.Equal, context.PrimaryEntityId);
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
                                        newConnection["record1id"] = new EntityReference() { LogicalName = context.PrimaryEntityName, Id = context.PrimaryEntityId };
                                        newConnection["record2id"] = user;
                                        if (reviewerConnectionRole != null)
                                        {
                                            newConnection["record2roleid"] = new EntityReference() { LogicalName = reviewerConnectionRole.LogicalName, Id = reviewerConnectionRole.Id };
                                        }
                                        service.Create(newConnection);
                                    }
                                }
                            }
                        }
                    }
                }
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
            Entity entity = service.Retrieve("av_submission", entityId, new ColumnSet(new string[] { "avtex_contractingbranchchiefuserid", "avtex_programbranchchiefuserid", "avtex_contractingofficeruserid", "avtex_costreviewer", "avtex_sseb", "avtex_ssa", "avtex_tepuserid" }));
            return CheckIfExcluded(entityReference, entity, tracer);
        }

        private bool CheckIfExcluded(EntityReference entityReference, Entity entity, ITracingService tracer)
        {
            // 1624
            bool isExcluded = false;
            List<Guid> shouldExclude = new List<Guid>();
            List<Guid> shouldInclude = new List<Guid>();
            Guid contractingBranchChief = new Guid();
            if (entity.Contains("avtex_contractingbranchchiefuserid"))
            {
                contractingBranchChief = entity.GetAttributeValue<EntityReference>("avtex_contractingbranchchiefuserid").Id;
                shouldExclude.Add(contractingBranchChief);
            }
            Guid programBranchChief = new Guid();
            if (entity.Contains("avtex_programbranchchiefuserid"))
            {
                programBranchChief = entity.GetAttributeValue<EntityReference>("avtex_programbranchchiefuserid").Id;
                shouldInclude.Add(programBranchChief);
            }
            Guid contractingOfficer = new Guid();
            if (entity.Contains("avtex_contractingofficeruserid"))
            {
                contractingOfficer = entity.GetAttributeValue<EntityReference>("avtex_contractingofficeruserid").Id;
                shouldExclude.Add(contractingOfficer);
            }
            Guid costReviewer = new Guid();
            if (entity.Contains("avtex_costreviewer"))
            {
                costReviewer = entity.GetAttributeValue<EntityReference>("avtex_costreviewer").Id;
                shouldExclude.Add(costReviewer);
            }
            Guid seeb = new Guid();
            if (entity.Contains("avtex_sseb"))
            {
                seeb = entity.GetAttributeValue<EntityReference>("avtex_sseb").Id;
                shouldInclude.Add(seeb);
            }
            Guid saa = new Guid();
            if (entity.Contains("avtex_ssa"))
            {
                saa = entity.GetAttributeValue<EntityReference>("avtex_ssa").Id;
                shouldInclude.Add(saa);
            }
            Guid tepChair = new Guid();
            if (entity.Contains("avtex_tepuserid"))
            {
                tepChair = entity.GetAttributeValue<EntityReference>("avtex_tepuserid").Id;
                shouldInclude.Add(tepChair);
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