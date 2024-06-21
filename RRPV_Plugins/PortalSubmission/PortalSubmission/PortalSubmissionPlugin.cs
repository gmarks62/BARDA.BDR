using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Linq;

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
                    //// FOR DEBUGGING
                    //tracer.Trace("Attributes found: {0}", entity.Attributes.Count);
                    //foreach (var singleAttribute in entity.Attributes)
                    //{
                    //    tracer.Trace("{0}:{1}", singleAttribute.Key, singleAttribute.Value);
                    //}
                    //// END DEBUGGING
                    const string NoReturnValue = "Submitted";
                    const string AllowedPortalStartedValue = "Started";
                    const string AllowedPortalUpdatesRequestedValue = "Updates Requested";
                    string organizationId = context.OrganizationId.ToString();
                    string portalSignal = "3ec92d86-db48-4c40-91e8-5bb397654da6";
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
                                                if (GetOptionSetValueValue("rrpv_portalsubmission", "rrpv_submissionstatus", NoReturnValue, service) == preimage.GetAttributeValue<OptionSetValue>("rrpv_submissionstatus").Value ||
                                                    (entity.GetAttributeValue<OptionSetValue>("rrpv_submissionstatus").Value != GetOptionSetValueValue("rrpv_portalsubmission", "rrpv_submissionstatus", NoReturnValue, service)) ||
                                                    (entity.GetAttributeValue<OptionSetValue>("rrpv_submissionstatus").Value == GetOptionSetValueValue("rrpv_portalsubmission", "rrpv_submissionstatus", NoReturnValue, service) &&
                                                    preimage.GetAttributeValue<OptionSetValue>("rrpv_submissionstatus").Value != GetOptionSetValueValue("rrpv_portalsubmission", "rrpv_submissionstatus", AllowedPortalStartedValue, service) &&
                                                    preimage.GetAttributeValue<OptionSetValue>("rrpv_submissionstatus").Value != GetOptionSetValueValue("rrpv_portalsubmission", "rrpv_submissionstatus", AllowedPortalUpdatesRequestedValue, service)))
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