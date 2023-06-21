using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Xml; //6302

namespace SecurityRole
{
    public class SecurityRolePluginClass : IPlugin
    {
        #region Secure/Unsecure Configuration Setup
        private string _secureConfig = null;
        private string _unsecureConfig = null;

        //6302
        private XmlDocument _pluginConfiguration;

        public SecurityRolePluginClass(string unsecureConfig, string secureConfig)
        {
            _secureConfig = secureConfig;
            _unsecureConfig = unsecureConfig;

            //6302
            _pluginConfiguration = new XmlDocument();
            _pluginConfiguration.LoadXml(unsecureConfig);
            //6302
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

                //6302
                string rolesAllowed = GetConfigDataString(_pluginConfiguration, "Roles_Allowed");
                string[] roles = rolesAllowed.Split(',');
                if (roles.Length > 0)
                {
                    foreach (string role in roles)
                    {
                        allowedRoles.Add(role);
                    }
                }                
                //6302

                //    //6351
                //    allowedRoles.Add("BARDA DocS Admin Add-on Role");
                //    allowedRoles.Add("BARDA RQA User");

                string currentRole = "";
                // 6353 
                Entity entity = new Entity();
                //Entity newSecurityRoleAssociation = new Entity("avtex_securityroleassociation"); //6302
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
                                foreach(EntityReference relatedEntityReferenceTest in ((EntityReferenceCollection)context.InputParameters["RelatedEntities"]))
                                {
                                    tracer.Trace("Testing Multiple");

                                    tracer.Trace("Relates to: {0}", relatedEntityReferenceTest.LogicalName);
                                }

                                //6302
                                foreach (EntityReference relatedEntityReference in ((EntityReferenceCollection)context.InputParameters["RelatedEntities"]))
                                {
                                    //EntityReference relatedEntityReference = ((EntityReferenceCollection)context.InputParameters["RelatedEntities"])[0]; //6302
                                    tracer.Trace("Relates to: {0}", relatedEntityReference.LogicalName);
                                    if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is EntityReference
                                        && relatedEntityReference.LogicalName == "role")
                                    {
                                        entity = service.Retrieve(relatedEntityReference.LogicalName, relatedEntityReference.Id, new ColumnSet(new string[] { "name" }));
                                        foreach (var singleRole in allowedRoles)
                                        {
                                            if (entity.GetAttributeValue<string>("name").IndexOf(singleRole) > -1)
                                            {
                                                currentRole = singleRole;
                                                break;
                                            }
                                        }

                                        if (relationshipName == "systemuserroles_association" && !string.IsNullOrEmpty(currentRole))
                                        {
                                            Entity newSecurityRoleAssociation = new Entity("avtex_securityroleassociation");//6302

                                            tracer.Trace("User added to '{0}'", currentRole);
                                            newSecurityRoleAssociation.Attributes.Add("subject", string.Format("Role: '{1}'  a user was {0}d.", context.MessageName, currentRole));
                                            newSecurityRoleAssociation.Attributes.Add("avtex_userid", new EntityReference() { LogicalName = targetEntityReference.LogicalName, Id = targetEntityReference.Id });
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

        //6302
        public static string GetConfigDataString(XmlDocument doc, string label)
        {
            return GetValueNode(doc, label);
        }
        private static string GetValueNode(XmlDocument doc, string key)
        {
            XmlNode node = doc.SelectSingleNode(String.Format("Settings/setting[@name='{0}']", key));
            if (node != null)
            {
                return node.SelectSingleNode("value").InnerText;
            }
            return string.Empty;
        }
        //6302
    }
}