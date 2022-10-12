using Microsoft.Crm.Sdk.Messages;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Linq;

namespace AbstractTechnicalReview
{
    public class AbstractTechnicalReviewPlugin : IPlugin
    {
        #region Secure/Unsecure Configuration Setup
        private string _secureConfig = null;
        private string _unsecureConfig = null;

        public AbstractTechnicalReviewPlugin(string unsecureConfig, string secureConfig)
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
                if (context.Stage == (int)PluginStages.PostOperation && context.MessageName == "Create")
                {
                    // 2274
                    Entity associatedSubmission = service.Retrieve(entity.GetAttributeValue<EntityReference>("avtex_submissionid").LogicalName, entity.GetAttributeValue<EntityReference>("avtex_submissionid").Id, new ColumnSet(new string[] { "avtex_programbranchchiefuserid" }));
                    // Find PBC anf loop thru all abstract records to enable read only access
                    EntityReference associatedPBC = new EntityReference();
                    if (associatedSubmission.Contains("avtex_programbranchchiefuserid") && associatedSubmission["avtex_programbranchchiefuserid"] != null)
                    {
                        associatedPBC = associatedSubmission.GetAttributeValue<EntityReference>("avtex_programbranchchiefuserid");
                        tracer.Trace("PBC found {0}", associatedPBC.Id);
                        FilterExpression filterAllAbstract = new FilterExpression();
                        filterAllAbstract.AddCondition("avtex_submissionid", ConditionOperator.Equal, associatedSubmission.Id);
                        filterAllAbstract.AddCondition("statecode", ConditionOperator.Equal, 0);
                        List<Entity> abstractList = FetchMultipleRecords("avtex_abstracttechnicalreview", filterAllAbstract, new ColumnSet(false), service);
                        foreach (var singleAbstract in abstractList)
                        {
                            tracer.Trace("Connecting abstract {0} at {1}", singleAbstract.Id, DateTime.Now);
                            PrincipalAccess userAccess = new PrincipalAccess();
                            userAccess.Principal = associatedPBC;
                            userAccess.AccessMask = AccessRights.ReadAccess;
                            GrantAccessRequest accessRequest = new GrantAccessRequest();
                            accessRequest.PrincipalAccess = userAccess;
                            accessRequest.Target = new EntityReference() { LogicalName = "avtex_abstracttechnicalreview", Id = singleAbstract.Id };
                            OrganizationResponse response = service.Execute(accessRequest);
                            foreach(var singleResult in response.Results)
                            {
                                tracer.Trace("Abstract Result- {0}: {1}", singleResult.Key, singleResult.Value);
                            }
                        }
                    }
                    tracer.Trace("Share new Abstract Review with PBC successful");
                    //  end 2274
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