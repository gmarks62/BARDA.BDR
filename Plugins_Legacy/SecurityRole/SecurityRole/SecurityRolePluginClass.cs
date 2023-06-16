using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;

namespace SecurityRole
{
    public class SecurityRolePluginClass : IPlugin
    {
        #region Secure/Unsecure Configuration Setup
        private string _secureConfig = null;
        private string _unsecureConfig = null;

        public SecurityRolePluginClass(string unsecureConfig, string secureConfig)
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
                // 6351 - Add new role to track
                List<string> allowedRoles = new List<string>();
                allowedRoles.Add("BARDA DocS Admin Add-on Role");
                allowedRoles.Add("BARDA RQA User");
                string currentRole = "";
                // 6353 
                Entity entity = new Entity();
                Entity newSecurityRoleAssociation = new Entity("avtex_securityroleassociation");
                if ((context.MessageName == "Associate" || context.MessageName == "Disassociate") && context.Stage == (int)PluginStages.PostOperation)
                {
                    tracer.Trace("Started Security Role Operation: {0}", context.MessageName);
                    foreach (var parameter in context.InputParameters)
                    {
                        tracer.Trace("{0}:{1}", parameter.Key, parameter.Value.ToString());
                    }
                    if (context.InputParameters.Contains("Relationship"))
                    {
                        var targetEntityReference = (EntityReference)context.InputParameters["Target"];
                        tracer.Trace("Relate to: {0}", targetEntityReference.LogicalName);
                        if (targetEntityReference.LogicalName == "systemuser" && context.InputParameters["Relationship"] is Relationship)
                        {
                            string relationshipName = ((Relationship)context.InputParameters["Relationship"]).SchemaName;
                            if (((EntityReferenceCollection)context.InputParameters["RelatedEntities"]).Count > 0)
                            {

                                EntityReference relatedEntityReference = ((EntityReferenceCollection)context.InputParameters["RelatedEntities"])[0];
                                tracer.Trace("Relates to: {0}", relatedEntityReference.LogicalName);
                                if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is EntityReference
                                    && relatedEntityReference.LogicalName == "role")
                                {
                                    entity = service.Retrieve(relatedEntityReference.LogicalName, relatedEntityReference.Id, new ColumnSet(new string[] { "name" }));
                                    foreach(var singleRole in allowedRoles)
                                    {
                                        if (entity.GetAttributeValue<string>("name").IndexOf(singleRole)>-1)
                                        {
                                            currentRole = singleRole;
                                            break;
                                        }
                                    }

                                    if (relationshipName == "systemuserroles_association" && !string.IsNullOrEmpty(currentRole))
                                    {
                                        tracer.Trace("User added to '{0}'", currentRole);
                                        newSecurityRoleAssociation.Attributes.Add("subject", string.Format("Role: '{1}'  a user was {0}d.", context.MessageName, currentRole));
                                        newSecurityRoleAssociation.Attributes.Add("avtex_userid", new EntityReference() {LogicalName= targetEntityReference.LogicalName, Id= targetEntityReference.Id });
                                        newSecurityRoleAssociation.Attributes.Add("avtex_securityroleid", new EntityReference() { LogicalName = relatedEntityReference.LogicalName, Id = relatedEntityReference.Id });
                                        if (context.MessageName == "Associate")
                                        {
                                            newSecurityRoleAssociation.Attributes.Add("avtex_wasadded", true);
                                        }
                                        else
                                        {
                                            newSecurityRoleAssociation.Attributes.Add("avtex_wasadded", false);
                                        }
                                        service.Create(newSecurityRoleAssociation);
                                        tracer.Trace("Trigger created.");
                                    }
                                }
                            }
                        }
                    }
                }
                // end 6353
            }
            catch (Exception e)
            {
                throw new InvalidPluginExecutionException(e.Message);
            }
        }
        #region helpers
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