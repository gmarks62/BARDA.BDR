using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;

namespace TeamMembershipAssociationPlugin
{
    public class TeamMembershipAssociation : IPlugin
    {
        #region Secure/Unsecure Configuration Setup
        private string _secureConfig = null;
        private string _unsecureConfig = null;

        public TeamMembershipAssociation(string unsecureConfig, string secureConfig)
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
                // 6800-6803
                List<string> allowedTeams = new List<string>();
                allowedTeams.Add("Contracting Group");
                string currentTeam = "";
                Entity entity = new Entity();
                Entity newTeamMembershipAssociation = new Entity("avtex_teammemberassociation");
                if ((context.MessageName == "Associate" || context.MessageName == "Disassociate") && context.Stage == (int)PluginStages.PostOperation)
                {
                    tracer.Trace("Started Team Member Association: {0}", context.MessageName);
                    foreach (var parameter in context.InputParameters)
                    {
                        tracer.Trace("{0}:{1}", parameter.Key, parameter.Value.ToString());
                    }
                    if (context.InputParameters.Contains("Relationship"))
                    {
                        var targetEntityReference = (EntityReference)context.InputParameters["Target"];
                        
                        if (targetEntityReference.LogicalName == "team" && context.InputParameters["Relationship"] is Relationship)
                        {
                            tracer.Trace("Relate to: {0}", targetEntityReference.LogicalName);
                            string relationshipName = ((Relationship)context.InputParameters["Relationship"]).SchemaName;
                            if (((EntityReferenceCollection)context.InputParameters["RelatedEntities"]).Count > 0)
                            {

                                EntityReference relatedEntityReference = ((EntityReferenceCollection)context.InputParameters["RelatedEntities"])[0];
                                tracer.Trace("Relates to: {0}", relatedEntityReference.LogicalName);
                                if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is EntityReference
                                    && relatedEntityReference.LogicalName == "systemuser")
                                {
                                    entity = service.Retrieve(targetEntityReference.LogicalName, targetEntityReference.Id, new ColumnSet(new string[] { "name" }));
                                    foreach (var singleTeam in allowedTeams)
                                    {
                                        if (entity.GetAttributeValue<string>("name").IndexOf(singleTeam) > -1)
                                        {
                                            currentTeam = singleTeam;
                                            break;
                                        }
                                    }

                                    if (relationshipName == "teammembership_association" && !string.IsNullOrEmpty(currentTeam))
                                    {
                                        tracer.Trace("User added to '{0}'", currentTeam);
                                        newTeamMembershipAssociation.Attributes.Add("subject", string.Format("Team: '{1}'  a user was {0}d.", context.MessageName, currentTeam));
                                        newTeamMembershipAssociation.Attributes.Add("avtex_teamid", new EntityReference() { LogicalName = targetEntityReference.LogicalName, Id = targetEntityReference.Id });
                                        newTeamMembershipAssociation.Attributes.Add("avtex_userid", new EntityReference() { LogicalName = relatedEntityReference.LogicalName, Id = relatedEntityReference.Id });
                                        if (context.MessageName == "Associate")
                                        {
                                            newTeamMembershipAssociation.Attributes.Add("avtex_wasadded", true);
                                        }
                                        else
                                        {
                                            newTeamMembershipAssociation.Attributes.Add("avtex_wasadded", false);
                                        }
                                        service.Create(newTeamMembershipAssociation);
                                        tracer.Trace("Trigger TeamMembershipAssociation created.");
                                    }
                                }
                            }
                        }
                        if (targetEntityReference.LogicalName == "systemuser" && context.InputParameters["Relationship"] is Relationship)
                        {
                            tracer.Trace("Relate to: {0}", targetEntityReference.LogicalName);
                            string relationshipName = ((Relationship)context.InputParameters["Relationship"]).SchemaName;
                            if (((EntityReferenceCollection)context.InputParameters["RelatedEntities"]).Count > 0)
                            {

                                EntityReference relatedEntityReference = ((EntityReferenceCollection)context.InputParameters["RelatedEntities"])[0];
                                tracer.Trace("Relates to: {0}", relatedEntityReference.LogicalName);
                                if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is EntityReference
                                    && relatedEntityReference.LogicalName == "team")
                                {
                                    entity = service.Retrieve(relatedEntityReference.LogicalName, relatedEntityReference.Id, new ColumnSet(new string[] { "name" }));
                                    foreach (var singleTeam in allowedTeams)
                                    {
                                        if (entity.GetAttributeValue<string>("name").IndexOf(singleTeam) > -1)
                                        {
                                            currentTeam = singleTeam;
                                            break;
                                        }
                                    }

                                    if (relationshipName == "teammembership_association" && !string.IsNullOrEmpty(currentTeam))
                                    {
                                        tracer.Trace("User added to '{0}'", currentTeam);
                                        newTeamMembershipAssociation.Attributes.Add("subject", string.Format("Team: '{1}'  a user was {0}d.", context.MessageName, currentTeam));
                                        newTeamMembershipAssociation.Attributes.Add("avtex_userid", new EntityReference() { LogicalName = targetEntityReference.LogicalName, Id = targetEntityReference.Id });
                                        newTeamMembershipAssociation.Attributes.Add("avtex_teamid", new EntityReference() { LogicalName = relatedEntityReference.LogicalName, Id = relatedEntityReference.Id });
                                        if (context.MessageName == "Associate")
                                        {
                                            newTeamMembershipAssociation.Attributes.Add("avtex_wasadded", true);
                                        }
                                        else
                                        {
                                            newTeamMembershipAssociation.Attributes.Add("avtex_wasadded", false);
                                        }
                                        service.Create(newTeamMembershipAssociation);
                                        tracer.Trace("Trigger TeamMembershipAssociation created.");
                                    }
                                }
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