using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Xml.Linq;

namespace PortalSubmission
{
    public class PortalSubmissionPlugin : IPlugin
    {
        #region Secure/Unsecure Configuration Setup
        private string _secureConfig = null;
        private string _unsecureConfig = null;

        public PortalSubmissionPlugin(string unsecureConfig, string secureConfig)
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
                if (context.Stage == (int)PluginStages.PreOperation && (context.MessageName == "Update" || context.MessageName == "Create"))
                {
                    Entity entity = (Entity)context.InputParameters["Target"];
                    Entity preimage = new Entity();
                    if (context.MessageName == "Update")
                    {
                        preimage = (from x in context.PreEntityImages
                                    select x.Value).FirstOrDefault();
                    }

                    string organizationId = context.OrganizationId.ToString();
                    string portalSignal = "3ec92d86-db48-4c40-91e8-5bb397654da6";
                    string xmlAllowedPairs = ReadWebresource("rrpv_AllowedStatusChanges.xml", service, tracer);
                    XDocument doc = XDocument.Parse(xmlAllowedPairs);
                    var allowedStart = doc.Root.Elements("change").Select(x => x.Attribute("start")).ToArray();
                    var allowedEnd = doc.Root.Elements("change").Select(x => x.Attribute("end")).ToArray();
                    Dictionary<string, string> allowedPairs = new Dictionary<string, string>();
                    int counter = 0;
                    foreach (var pair in allowedStart)
                    {
                        allowedPairs.Add(pair.Value, allowedEnd[counter].Value);
                        counter++;
                    }


                    if (entity.Contains("avtex_fromportal") && entity["avtex_fromportal"] != null)
                    {
                        if (entity.GetAttributeValue<string>("avtex_fromportal") != context.OrganizationId.ToString() && entity.GetAttributeValue<string>("avtex_fromportal") != portalSignal)
                        {
                            tracer.Trace("Bogus signal detected");
                            throw new InvalidPluginExecutionException("Not a valid operation - 1");
                        }
                        else
                        {
                            if (entity.GetAttributeValue<string>("avtex_fromportal") == context.OrganizationId.ToString())
                            {
                                // Input from Dynamics - just clear value
                                tracer.Trace("Normal Dynamics operation");
                                entity["avtex_fromportal"] = null;
                            }
                            else
                            {
                                // Input from portal
                                if (context.MessageName == "Update")
                                {
                                    if (entity.Contains("rrpv_submissionstatus") && entity["rrpv_submissionstatus"] != null)
                                    {
                                        if (preimage.Contains("rrpv_submissionstatus") && preimage["rrpv_submissionstatus"] != null)
                                        {
                                            if (entity.GetAttributeValue<OptionSetValue>("rrpv_submissionstatus").Value != preimage.GetAttributeValue<OptionSetValue>("rrpv_submissionstatus").Value)
                                            {
                                                Dictionary<string, string> passedValues = new Dictionary<string, string>();
                                                passedValues.Add(GetOptionSetValueLabel("rrpv_portalsubmission", "rrpv_submissionstatus", preimage.GetAttributeValue<OptionSetValue>("rrpv_submissionstatus").Value,
                                                service), GetOptionSetValueLabel("rrpv_portalsubmission", "rrpv_submissionstatus", entity.GetAttributeValue<OptionSetValue>("rrpv_submissionstatus").Value,
                                                service));
                                                var foundPair = allowedPairs.Intersect(passedValues);
                                                if (foundPair.Count() == 0)
                                                {
                                                    tracer.Trace("Hacking attempt in portal detected");
                                                    throw new Exception($"Invalid Operation: Submission Locked'");
                                                }
                                            }
                                        }
                                    }
                                }
                                entity["avtex_fromportal"] = null;
                            }
                        }
                    }
                    else
                    {
                        tracer.Trace("Does not contain signal");
                        throw new InvalidPluginExecutionException("Not a valid operation - 2");
                    }
                }
            }
            catch (Exception e)
            {
                throw new InvalidPluginExecutionException(e.Message);
            }
        }

        #region helpers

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

        public string ReadWebresource(string webResourceName, IOrganizationService service, ITracingService tracer)
        {
            string result = string.Empty;

            var filter = new FilterExpression();
            filter.AddCondition("name", ConditionOperator.Equal, webResourceName);

            var columns = new ColumnSet("content");
            var entity = this.FetchMultipleRecords("webresource", filter, columns, service).FirstOrDefault();

            if (entity == null || !entity.Contains("content"))
            {
                tracer.Trace($"{webResourceName} was not found or does not contain 'content'.");
                return result;
            }
            try
            {
                // Decode the Base64 content.
                string encodedContent = entity.GetAttributeValue<string>("content");
                result = Encoding.UTF8.GetString(Convert.FromBase64String(encodedContent));
            }
            catch (Exception ex)
            {
                tracer.Trace($"Error decoding content from {webResourceName}: {ex.Message}");
            }

            return result;
        }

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