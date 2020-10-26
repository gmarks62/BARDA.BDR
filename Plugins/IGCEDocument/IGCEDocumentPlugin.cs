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
                        if (!COIVerified(context.UserId, parentSubmission.Id, service, tracer) && context.Depth == 1)
                        {
                            throw new InvalidPluginExecutionException("Cannot continue until COI clears.");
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