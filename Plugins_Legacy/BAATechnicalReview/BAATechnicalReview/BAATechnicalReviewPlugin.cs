using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BAATechnicalReview
{
    public class BAATechnicalReviewPlugin : IPlugin
    {
        #region Secure/Unsecure Configuration Setup
        private string _secureConfig = null;
        private string _unsecureConfig = null;

        public BAATechnicalReviewPlugin(string unsecureConfig, string secureConfig)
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
                Entity preimage = new Entity();
                if (context.Stage == (int)PluginStages.PostOperation && context.MessageName == "Update")
                {
                    preimage = (from x in context.PreEntityImages
                                select x.Value).FirstOrDefault();
                 
                    if (preimage.Contains("avtex_reviewstatus"))
                    {
                        string currentStatus = "";
                        string previousStatus = GetOptionSetValueLabel("avtex_baatechnicalreview", "avtex_reviewstatus", preimage.GetAttributeValue<OptionSetValue>("avtex_reviewstatus").Value, service);
                        switch (previousStatus)
                        {
                            case "Waiting For Feedback":
                                return;
                                break;
                            case "Initial Recommendation Complete":
                                if (entity.Contains("avtex_reviewstatus"))
                                {
                                    currentStatus = GetOptionSetValueLabel("avtex_baatechnicalreview", "avtex_reviewstatus", entity.GetAttributeValue<OptionSetValue>("avtex_reviewstatus").Value, service);
                                    if (currentStatus == "Final Recommendation Complete")
                                    {
                                        return;
                                    }
                                    else
                                    {
                                        throw new Exception("BAA Technical Review is currently locked, cannot change status.");
                                    }
                                }
                                break;
                            case "Final Recommendation Complete":
                                // 10382 - We need to allow one change after Finalized--> Removing access to external reviewers
                                if (entity.Contains("avtex_isvisibletoexternalreviewer") && !entity.GetAttributeValue<bool>("avtex_isvisibletoexternalreviewer"))
                                {
                                    // just bail
                                    return;
                                }
                                // end 10382
                                throw new Exception("BAA Technical Review is finalized, cannot change review fields.");
                                break;
                        }
                    }
                    else
                    {
                        // we assume it's a new record
                        return;
                    }
                }
                // 9617 - Side product: Final BAA Tech Review was missing reviewer name
                if (context.Stage == (int)PluginStages.PreOperation && context.MessageName == "Create")
                {
                    if (entity.Contains("avtex_name") && !string.IsNullOrEmpty(entity.GetAttributeValue<string>("avtex_name")))
                    {
                        if (entity.GetAttributeValue<string>("avtex_name") == "Final Review")
                        {
                            var userRecord = service.Retrieve("systemuser", entity.GetAttributeValue<EntityReference>("ownerid").Id, new ColumnSet(new string[] { "fullname" }));
                            if (userRecord != null)
                            {
                                entity["avtex_reviewername"] = userRecord.GetAttributeValue<string>("fullname");
                            }
                        }
                    }
                }
                // end 9617
            }
            catch (Exception e)
            {
                throw new InvalidPluginExecutionException(e.Message);
            }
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
                RetrieveAsIfPublished = false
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

        public class RecordForWorkflow
        {
            public string recordId { get; set; }
            public string workflowId { get; set; }
        }
        public class FieldMap
        {
            public string sourceField
            {
                get;
                set;
            }
            public string targetField
            {
                get;
                set;
            }
        }

        #endregion
    }
}