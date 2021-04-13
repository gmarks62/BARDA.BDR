using Microsoft.Crm.Sdk.Messages;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Linq;

namespace AbstractAssignment
{
    public class AbstractAssignmentPlugin : IPlugin
    {
        // ATTENTION: This plugin needs to run in the context of a Sys Admin
        #region Secure/Unsecure Configuration Setup
        private string _secureConfig = null;
        private string _unsecureConfig = null;

        public AbstractAssignmentPlugin(string unsecureConfig, string secureConfig)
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
                if (context.Stage == (int)PluginStages.PostOperation && context.MessageName == "Update" && context.PrimaryEntityName== "avtex_abstractassignment")
                {
                    preimage = (from x in context.PreEntityImages
                                select x.Value).FirstOrDefault();
                    tracer.Trace("Entered AbstractAssignment");
                    if (entity.Contains("avtex_assignabstracttome") && entity.GetAttributeValue<bool>("avtex_assignabstracttome"))
                    {
                        // ASSUMPTION 1: That the current activity does have a value in regardingobjectid
                        // ASSUMPTION 2: That the associated COI record has been cleared
                        //

                        // Share record
                        PrincipalAccess userAccess = new PrincipalAccess();
                        userAccess.Principal = new EntityReference() { LogicalName = "systemuser", Id = context.InitiatingUserId };
                        userAccess.AccessMask = AccessRights.ReadAccess | AccessRights.WriteAccess | AccessRights.AppendAccess | AccessRights.AppendToAccess;
                        GrantAccessRequest accessRequest = new GrantAccessRequest();
                        accessRequest.PrincipalAccess = userAccess;
                        accessRequest.Target = 
                            new EntityReference() { LogicalName = "av_submission", Id = preimage.GetAttributeValue<EntityReference>("regardingobjectid").Id };
                        service.Execute(accessRequest);
                        tracer.Trace("Submission shared");
                        // The submission assignment record will be created in the calling JS so that it doesn't duplicate COI
                        // Finally complete activity
                        SetStateRequest stateRequest = new SetStateRequest();
                        stateRequest.EntityMoniker = entity.ToEntityReference();
                        stateRequest.State = new OptionSetValue(1);
                        stateRequest.Status = new OptionSetValue(2);
                        service.Execute(stateRequest);
                    }
                }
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