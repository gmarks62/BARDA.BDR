using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Linq;

namespace IGCEDocument
{
    public class IGCEDocumentPlugin : IPlugin
    {
        #region Secure/Unsecure Configuration Setup
        private string _secureConfig = null;
        private string _unsecureConfig = null;

        public IGCEDocumentPlugin(string unsecureConfig, string secureConfig)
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
                if (context.Stage == (int)PluginStages.PostOperation && (context.MessageName == "Create" || context.MessageName == "Update"))
                {
                    Entity preimage = new Entity();
                    if (context.MessageName == "Update")
                    {
                        preimage = (from x in context.PreEntityImages
                                    select x.Value).FirstOrDefault();
                    }
                    EntityReference parentSubmission = new EntityReference();
                    if (entity.Contains("avtex_submissionid") && entity["avtex_submissionid"] != null)
                    {
                        parentSubmission = entity.GetAttributeValue<EntityReference>("avtex_submissionid");
                    } else if (preimage.Contains("avtex_submissionid") && preimage["avtex_submissionid"] != null)
                    {
                        parentSubmission = preimage.GetAttributeValue<EntityReference>("avtex_submissionid");
                    }
                    if (parentSubmission != null)
                    {
                        // First check if current user is excluded from COI
                        bool isExcluded = CheckIfExcluded(new EntityReference() { LogicalName = "systemuser", Id = context.InitiatingUserId }, parentSubmission.Id, tracer, service);
                        if (!isExcluded)
                        {
                            if (!COIVerified(context.InitiatingUserId, parentSubmission.Id, service, tracer) && context.Depth == 1)
                            {
                                throw new InvalidPluginExecutionException("Cannot continue until COI clears.");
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
            tracer.Trace("checking COI for user {0}", userId);
            var coiAssessment = FetchMultipleRecords("av_coiassessment", filterVerified, new ColumnSet(new string[] { "avtex_overallstatus" }), service).FirstOrDefault();
            if (coiAssessment != null)
            {
                if (coiAssessment.Contains("avtex_overallstatus"))
                {
                    var overallStatus = GetOptionSetValueLabel("av_coiassessment", "avtex_overallstatus", coiAssessment.GetAttributeValue<OptionSetValue>("avtex_overallstatus").Value, service);
                    if (overallStatus == "No Conflict" || overallStatus == "Override Conflict")
                    {
                        isVerified = true;
                        tracer.Trace("COI Passed");
                    }
                    else
                    {
                        tracer.Trace("No clear COI");
                    }
                }
            }
            else
            {
                tracer.Trace("No COI Found");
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
            return CheckIfExcluded(entityReference, entity, tracer, service);
        }

        private bool CheckIfExcluded(EntityReference entityReference, Entity entity, ITracingService tracer, IOrganizationService service)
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

            // 1929
            if (VerifyMembershipContractingGroupTeam(entityReference, service))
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

        #endregion
    }
}