using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using System.Xml.Linq;

namespace SubmissionHistory
{
    public class SubmissionHistoryPlugin : IPlugin
    {
        #region Secure/Unsecure Configuration Setup
        private string _secureConfig = null;
        private string _unsecureConfig = null;

        public SubmissionHistoryPlugin(string unsecureConfig, string secureConfig)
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
                var subscriptions = GetSubscriptions(service, tracer);
                if (context.Stage == (int)PluginStages.PostOperation && (context.MessageName == "Associate" || context.MessageName == "Disassociate"))
                {
                    tracer.Trace("Event triggered by " + context.MessageName);
                    if (context.InputParameters.Contains("Relationship"))
                    {
                        tracer.Trace("Relationship found");
                        var opionsetValue = 0;
                        var relationshipName = ((Relationship)context.InputParameters["Relationship"]).SchemaName.ToLower();
                        if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is EntityReference)
                        {
                            tracer.Trace("Target is entityrelationship");
                            tracer.Trace("Relationship: " + relationshipName);
                            // Check if current entity is in subscription XML
                            if (subscriptions != "")
                            {
                                //
                                var targetEntityReference = (EntityReference)context.InputParameters["Target"];
                                var relatedEntityReference = ((EntityReferenceCollection)context.InputParameters["RelatedEntities"])[0];
                                // subscribed entities
                                XDocument subscriptionDocument = XDocument.Parse(subscriptions);
                                var subscribedEntities = (from s in subscriptionDocument.Elements("entities").Elements("entity")
                                                          select s.Value).Distinct();
                                var matchedEntity = from m in subscribedEntities
                                                    where m == context.PrimaryEntityName
                                                    select m;
                                if (matchedEntity.Count() == 1)
                                {
                                    tracer.Trace("relationship name found");
                                    //
                                    Entity newAuditTrailExtension = new Entity("av_audittrailextension");
                                    newAuditTrailExtension.Attributes.Add("av_parentname", FetchAssociatedRecordName(context.PrimaryEntityName, context.PrimaryEntityId, service));
                                    newAuditTrailExtension.Attributes.Add("av_childentityname", targetEntityReference.LogicalName);
                                    newAuditTrailExtension.Attributes.Add("av_childentityid", targetEntityReference.Id.ToString());
                                    newAuditTrailExtension.Attributes.Add("av_entityname", relatedEntityReference.LogicalName);
                                    newAuditTrailExtension.Attributes.Add("av_entityid", relatedEntityReference.Id.ToString());

                                    if (context.MessageName == "Associate")
                                    {
                                        opionsetValue = GetOptionSetValueValue("av_audittrailextension", "av_operation", "Associate", service);
                                        newAuditTrailExtension.Attributes.Add("av_operation", new OptionSetValue(opionsetValue)); // Associate
                                    }
                                    else if (context.MessageName == "Disassociate")
                                    {
                                        opionsetValue = GetOptionSetValueValue("av_audittrailextension", "av_operation", "Disassociate", service);
                                        newAuditTrailExtension.Attributes.Add("av_operation", new OptionSetValue(opionsetValue)); // Disassociate
                                    }
                                    service.Create(newAuditTrailExtension);
                                }
                            }
                        }
                    }
                }
                if (context.Stage == (int)PluginStages.PostOperation && (context.MessageName == "Assign"))
                {
                    tracer.Trace("Event triggered by " + context.MessageName);
                    EntityReference referenceAssignee = service.Retrieve(context.PrimaryEntityName, context.PrimaryEntityId, new ColumnSet(new string[] { "ownerid" })).GetAttributeValue<EntityReference>("ownerid");



                    // create empty entity record
                    Entity newAuditTrailExtension = new Entity("av_audittrailextension");
                    newAuditTrailExtension.Attributes.Add("av_parentname", FetchAssociatedRecordName(context.PrimaryEntityName, context.PrimaryEntityId, service));
                    newAuditTrailExtension.Attributes.Add("av_entityname", context.PrimaryEntityName);
                    newAuditTrailExtension.Attributes.Add("av_entityid", context.PrimaryEntityId.ToString());
                    var opionsetValue = GetOptionSetValueValue("av_audittrailextension", "av_operation", "Assign", service);
                    newAuditTrailExtension.Attributes.Add("av_operation", new OptionSetValue(opionsetValue)); // Assign
                                                                                                              //newAuditTrailExtension.Attributes.Add("av_childentityname", referenceAssignee.LogicalName);// temporary
                    switch (referenceAssignee.LogicalName)
                    {
                        case "systemuser":
                            newAuditTrailExtension.Attributes.Add("av_targetuser", new EntityReference() { LogicalName = referenceAssignee.LogicalName, Id = referenceAssignee.Id });
                            break;
                        case "team":
                            newAuditTrailExtension.Attributes.Add("av_targetteam", new EntityReference() { LogicalName = referenceAssignee.LogicalName, Id = referenceAssignee.Id });
                            break;
                    }
                    service.Create(newAuditTrailExtension);

                }
                if (context.Stage == (int)PluginStages.PostOperation && (context.MessageName == "Update" || context.MessageName == "Create"))
                {
                    tracer.Trace("SubmissionHistory on {0}", context.MessageName);
                    var targetEntity = context.InputParameters["Target"] as Entity;
                    // Check if in array of tracked fields
                    if (subscriptions != "")
                    {
                        tracer.Trace("Subscriptions found");
                        XmlDocument subscriptionDoc = new XmlDocument();
                        subscriptionDoc.LoadXml(subscriptions);
                        foreach (XmlNode singleNode in subscriptionDoc.GetElementsByTagName("entity"))
                        {
                            tracer.Trace("Entity {0} Attribute {1}", singleNode.InnerText, singleNode.Attributes["field"].Value);
                            if (singleNode.InnerText == context.PrimaryEntityName && targetEntity.Contains(singleNode.Attributes["field"].Value))
                            {
                                string readableFieldName = FetchDisplayName(singleNode.Attributes["field"].Value, context.PrimaryEntityName, tracer, service);
                                var opionsetValue = GetOptionSetValueValue("av_audittrailextension", "av_operation", context.MessageName, service);
                                // create empty entity record
                                Entity newAuditTrailExtension = new Entity("av_audittrailextension");
                                newAuditTrailExtension.Attributes.Add("av_parentname", FetchAssociatedRecordName(context.PrimaryEntityName, context.PrimaryEntityId, service));
                                newAuditTrailExtension.Attributes.Add("av_entityname", context.PrimaryEntityName);
                                newAuditTrailExtension.Attributes.Add("av_entityid", context.PrimaryEntityId.ToString());
                                newAuditTrailExtension.Attributes.Add("av_operation", new OptionSetValue(opionsetValue));
                                newAuditTrailExtension.Attributes.Add("av_field", readableFieldName);
                                newAuditTrailExtension.Attributes.Add("av_value", ParseValue(targetEntity[singleNode.Attributes["field"].Value], service, context, singleNode.Attributes["field"].Value, tracer));
                                service.Create(newAuditTrailExtension);
                            }
                        }
                    }
                }
            }
            catch (Exception e)
            {
                throw new InvalidPluginExecutionException(e.Message);
            }
        }

        private string FetchDisplayName(string fieldName, string primaryEntityName, ITracingService tracer, IOrganizationService service)
        {
            RetrieveAttributeRequest attributeRequest = new RetrieveAttributeRequest()
            {
                EntityLogicalName = primaryEntityName,
                LogicalName = fieldName,
                RetrieveAsIfPublished = true
            };
            RetrieveAttributeResponse response = (RetrieveAttributeResponse)service.Execute(attributeRequest);
            AttributeMetadata metadata = (AttributeMetadata)response.AttributeMetadata;
            Label processedName = metadata.DisplayName;
            string fetchedDisplayName = "";
            if (processedName.LocalizedLabels.Count > 0)
            {
                fetchedDisplayName = processedName.LocalizedLabels[0].Label;
            }
            else
            {
                fetchedDisplayName = fieldName;
            }

            return fetchedDisplayName;
        }

        private string ParseValue(object fieldValue, IOrganizationService service, IPluginExecutionContext context, string fieldName, ITracingService tracer)
        {
            RetrieveAttributeRequest attributeRequest = new RetrieveAttributeRequest()
            {
                EntityLogicalName = context.PrimaryEntityName,
                LogicalName = fieldName,
                RetrieveAsIfPublished = true
            };
            RetrieveAttributeResponse response = (RetrieveAttributeResponse)service.Execute(attributeRequest);
            AttributeMetadata metadata = (AttributeMetadata)response.AttributeMetadata;

            string parsedValue = "";
            if (fieldValue != null)
            {
                var fieldType = metadata.AttributeTypeName.Value.ToLower();// fieldValue.GetType().Name.ToLower();
                tracer.Trace(fieldType);

                switch (fieldType)
                {
                    case "stringtype":
                    case "memotype":
                        parsedValue = fieldValue.ToString();
                        break;
                    case "picklisttype":
                        parsedValue = GetOptionSetValueLabel(context.PrimaryEntityName, fieldName, ((OptionSetValue)fieldValue).Value, service);
                        break;
                    case "lookuptype":
                    case "ownertype":
                        RetrieveEntityRequest lookupEntityRequest = new RetrieveEntityRequest();
                        lookupEntityRequest.LogicalName = ((EntityReference)fieldValue).LogicalName;
                        lookupEntityRequest.RetrieveAsIfPublished = true;
                        var lookupEntityresponse = (RetrieveEntityResponse)service.Execute(lookupEntityRequest);
                        var lookupPrimaryAttribute = lookupEntityresponse.EntityMetadata.PrimaryNameAttribute;
                        parsedValue = service.Retrieve(lookupEntityRequest.LogicalName, ((EntityReference)fieldValue).Id, new ColumnSet(new string[] { lookupPrimaryAttribute })).GetAttributeValue<string>(lookupPrimaryAttribute);
                        break;
                    case "booleantype":
                        if ((bool)fieldValue)
                        {
                            parsedValue = "Yes";
                        }
                        else
                        {
                            parsedValue = "No";
                        }
                        break;
                    default:
                        parsedValue = fieldValue.ToString();
                        break;
                }

            }
            return parsedValue;
        }

        private string FetchAssociatedRecordName(string LogicalName, Guid Id, IOrganizationService service)
        {
            RetrieveEntityRequest lookupEntityRequest = new RetrieveEntityRequest();
            lookupEntityRequest.LogicalName = LogicalName;
            lookupEntityRequest.RetrieveAsIfPublished = true;
            var lookupEntityresponse = (RetrieveEntityResponse)service.Execute(lookupEntityRequest);
            var lookupPrimaryAttribute = lookupEntityresponse.EntityMetadata.PrimaryNameAttribute;
            return service.Retrieve(lookupEntityRequest.LogicalName, Id, new ColumnSet(new string[] { lookupPrimaryAttribute })).GetAttributeValue<string>(lookupPrimaryAttribute);
        }
        #region helpers

        public List<Entity> FetchMultipleRecords(string entityName, FilterExpression filter, ColumnSet columnset, IOrganizationService crmService)
        {
            try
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
                return fetchedRecords;
            }
            catch (Exception e)
            {
                //tracer.Trace("FetchMultipleRecords BOMBED, no retrieveResponse created: " + e.Message);
                throw new Exception(e.Message);
            }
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

        public string GetSubscriptions(IOrganizationService service, ITracingService tracer)
        {
            var subscriptionXml = string.Empty;
            FilterExpression filterCredentials = new FilterExpression();
            filterCredentials.AddCondition("name", ConditionOperator.Equal, "av_AudittrailSubscription.xml");
            var fetchedTemplateWorkflowEntity = FetchMultipleRecords("webresource", filterCredentials, new ColumnSet(new string[] { "content" }), service).FirstOrDefault();
            if (fetchedTemplateWorkflowEntity != null && fetchedTemplateWorkflowEntity.Contains("content"))
            {
                tracer.Trace("av_AudittrailSubscription.xml was found");
                byte[] bytesFromCrm = Convert.FromBase64String(fetchedTemplateWorkflowEntity.GetAttributeValue<string>("content"));
                subscriptionXml = System.Text.Encoding.UTF8.GetString(bytesFromCrm);
            }

            return subscriptionXml;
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