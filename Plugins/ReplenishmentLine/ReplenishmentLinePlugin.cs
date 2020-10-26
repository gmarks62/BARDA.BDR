using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ReplenishmentLine
{
    public class ReplenishmentLinePlugin : IPlugin
    {
        #region Secure/Unsecure Configuration Setup
        private string _secureConfig = null;
        private string _unsecureConfig = null;

        public ReplenishmentLinePlugin(string unsecureConfig, string secureConfig)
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
                if (context.Stage == (int)PluginStages.PostOperation && (context.MessageName == "Create"))
                {
                    // Traverse all Export Launchers that refer to this entity
                    FilterExpression filterLauncher = new FilterExpression();
                    filterLauncher.AddCondition("statecode", ConditionOperator.Equal, 0);
                    filterLauncher.AddCondition("avtex_entityname", ConditionOperator.Equal, context.PrimaryEntityName);
                    var launcherArray = FetchMultipleRecords("avtex_exportlauncher", filterLauncher, new ColumnSet(false), service);
                    foreach(var singleLauncher in launcherArray)
                    {
                        Entity updatedLauncher = new Entity(singleLauncher.LogicalName);
                        updatedLauncher.Id = singleLauncher.Id;
                        updatedLauncher["avtex_lastidlaunched"] = context.PrimaryEntityId.ToString();
                        updatedLauncher["avtex_lastrequested"] = DateTime.UtcNow;
                        service.Update(updatedLauncher);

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