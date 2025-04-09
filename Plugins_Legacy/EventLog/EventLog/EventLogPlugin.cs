using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Linq;

namespace EventLog
{
    public class EventLogPlugin : IPlugin
    {
        #region Secure/Unsecure Configuration Setup
        private string _secureConfig = null;
        private string _unsecureConfig = null;

        public EventLogPlugin(string unsecureConfig, string secureConfig)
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
                if (context.Stage == (int)PluginStages.PreOperation && context.MessageName == "Create")
                {
                    //US 10022 - Process avtex_alertcounter
                    if (entity.Contains("avtex_entityid") && !string.IsNullOrEmpty(entity.GetAttributeValue<string>("avtex_entityid")) && 
                        entity.Contains("avtex_entityname") && !string.IsNullOrEmpty(entity.GetAttributeValue<string>("avtex_entityname")))
                    {
                        tracer.Trace("Eventlog started");
                        FilterExpression filterEvent = new FilterExpression();
                        filterEvent.AddCondition("avtex_entityid", ConditionOperator.Equal, entity.GetAttributeValue<string>("avtex_entityid"));
                        filterEvent.AddCondition("avtex_entityname", ConditionOperator.Equal, entity.GetAttributeValue<string>("avtex_entityname"));
                        filterEvent.AddCondition("statecode", ConditionOperator.Equal, 0);
                        var eventRecord = FetchMultipleRecords(context.PrimaryEntityName, filterEvent, new ColumnSet(new string[] { "avtex_alertcounter" }), "avtex_alertcounter", OrderType.Descending, service).FirstOrDefault();
                        if (eventRecord == null)
                        {
                            tracer.Trace("First time - email OK");
                            entity["avtex_alertcounter"] = 1;
                        }
                        else
                        {
                            tracer.Trace("Add counter - no email");
                            entity["avtex_alertcounter"] = eventRecord.GetAttributeValue<int>("avtex_alertcounter") + 1;
                        }
                    }
                }

            }
            catch (Exception e)
            {
                throw new InvalidPluginExecutionException(e.Message);
            }
        }
        #region Helpers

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

        public List<Entity> FetchMultipleRecords(string entityName, FilterExpression filter, ColumnSet columnset, string sort, OrderType sortType, IOrganizationService crmService)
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
                query.AddOrder(sort, sortType);
                retrieveRequest.Query = query;
                RetrieveMultipleResponse retrieveResponse = (RetrieveMultipleResponse)crmService.Execute(retrieveRequest);
                fetchedRecords = retrieveResponse.EntityCollection.Entities.ToList();
            }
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