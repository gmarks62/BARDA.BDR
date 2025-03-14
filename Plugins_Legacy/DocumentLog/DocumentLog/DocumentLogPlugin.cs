using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Linq;
 
namespace DocumentLog
{
    public class DocumentLogPlugin : IPlugin
    {
        #region Secure/Unsecure Configuration Setup
        private string _secureConfig = null;
        private string _unsecureConfig = null;
 
        public DocumentLogPlugin(string unsecureConfig, string secureConfig)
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
                    if (entity.Contains("avtex_entityname") && entity.GetAttributeValue<string>("avtex_entityname") == "avtex_contract" && entity.Contains("avtex_entityid") && !string.IsNullOrEmpty(entity.GetAttributeValue<string>("avtex_entityid")))
                    {
                        tracer.Trace("Contract Info Found");
                        Entity contractRecord = service.Retrieve("avtex_contract", new Guid(entity.GetAttributeValue<string>("avtex_entityid")), new ColumnSet(new string[] { "avtex_contractnumber" }));
                        tracer.Trace("Contract Found");
                        entity["avtex_name"] = contractRecord.GetAttributeValue<string>("avtex_contractnumber");
                        // 10039
                        // Get environment variable
                        string variableValue = "";
                        string contractHyperlink = "";
                        FilterExpression filterDefinition = new FilterExpression();
                        filterDefinition.AddCondition("schemaname", ConditionOperator.Equal, "avtex_EnvironmentURL");
                        var definitionRecord = FetchMultipleRecords("environmentvariabledefinition", filterDefinition, new ColumnSet(new string[] { "defaultvalue" }), service).FirstOrDefault();
                        if (definitionRecord != null)
                        {
                            // get current value if available
                            FilterExpression filterValue = new FilterExpression();
                            filterValue.AddCondition("environmentvariabledefinitionid", ConditionOperator.Equal, definitionRecord.Id);
                            var valueRecord = FetchMultipleRecords("environmentvariablevalue", filterValue, new ColumnSet(new string[] { "value" }), service).FirstOrDefault();
                            if (valueRecord != null)
                            {
                                variableValue = valueRecord.GetAttributeValue<string>("value");
                            }
                            if (string.IsNullOrEmpty(variableValue))
                            {
                                variableValue = definitionRecord.GetAttributeValue<string>("defaultvalue");
                            }
                        }
                        if (!string.IsNullOrEmpty(variableValue))
                        {
                            string separator = "";
                            if (variableValue.Substring(variableValue.Length - 1) != "/")
                            {
                                separator = "/";
                            }
                            // Compose
                            // sample URL: https://sprintdev.crm9.dynamics.com/main.aspx?forceUCI=1&newWindow=true&pagetype=entityrecord&etn=avtex_contract&id=xxxxxxxxxxxxxxxxxxxxx
                            contractHyperlink = $"{variableValue}{separator}main.aspx?forceUCI=1&newWindow=true&pagetype=entityrecord&etn=avtex_contract&id={entity.GetAttributeValue<string>("avtex_entityid")}";
                            entity["avtex_contracthyperlink"] = contractHyperlink;
                        }
                        // end 10039
                    }
                }
            }
            catch (Exception e)
            {
                throw new InvalidPluginExecutionException(e.Message);
            }
        }
        #region  helpers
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