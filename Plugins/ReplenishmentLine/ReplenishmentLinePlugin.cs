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
                if (context.Stage == (int)PluginStages.PreOperation && (context.MessageName == "Create"))
                {
                    if (entity.Contains("avtex_depotid"))
                    {
                        tracer.Trace("contains depot id : {0}", entity.GetAttributeValue<string>("avtex_depotid"));
                        // Verify whether it's a depot that was not generated dynamically
                        FilterExpression filterDepot = new FilterExpression();
                        filterDepot.AddCondition("avtex_depotid", ConditionOperator.Equal, entity.GetAttributeValue<string>("avtex_depotid"));
                        var associatedDepot = FetchMultipleRecords("customeraddress", filterDepot, new ColumnSet(new string[] { "line1", "line2", "postalcode", "city", "stateorprovince", "name" }), service).FirstOrDefault();
                        if (associatedDepot != null)
                        {
                            string composite = "";
                            string concatenatedAddress = "";
                            if (associatedDepot.Contains("name"))
                            {
                                concatenatedAddress += string.Format("{0}", associatedDepot.GetAttributeValue<string>("name"));
                            }
                            if (associatedDepot.Contains("line1"))
                            {
                                composite += associatedDepot.GetAttributeValue<string>("line1");
                                concatenatedAddress += string.Format("{0} {1}", concatenatedAddress.Length > 0 ? "," : "", associatedDepot.GetAttributeValue<string>("line1"));
                            }
                            if (associatedDepot.Contains("line2"))
                            {
                                composite += associatedDepot.GetAttributeValue<string>("line2");
                                concatenatedAddress += string.Format(", {0}", associatedDepot.GetAttributeValue<string>("line2"));
                            }
                            if (associatedDepot.Contains("city"))
                            {
                                concatenatedAddress += string.Format(", {0}", associatedDepot.GetAttributeValue<string>("city"));
                            }
                            if (associatedDepot.Contains("stateorprovince"))
                            {
                                concatenatedAddress += string.Format(", {0}", associatedDepot.GetAttributeValue<string>("stateorprovince"));
                            }
                            if (associatedDepot.Contains("postalcode"))
                            {
                                composite += associatedDepot.GetAttributeValue<string>("postalcode");
                                concatenatedAddress += string.Format(", {0}", associatedDepot.GetAttributeValue<string>("postalcode"));
                            }
                            if (entity.GetAttributeValue<string>("avtex_depotid").Length < 36)
                            {
                                tracer.Trace("safe cloning");
                                // Clone only the ones NOT generated dynamically
                                entity["avtex_depotidforexport"] = entity.GetAttributeValue<string>("avtex_depotid");
                            }
                            else
                            {
                                string validateGuid = entity.GetAttributeValue<string>("avtex_depotid").Substring(0, 36);
                                tracer.Trace("Validating {0}", validateGuid);
                                Guid testGuid;
                                if(!Guid.TryParse(validateGuid, out testGuid))
                                {
                                    tracer.Trace("Not a valid guid");
                                    entity["avtex_depotidforexport"] = entity.GetAttributeValue<string>("avtex_depotid");
                                }
                                else
                                {
                                    tracer.Trace("Valid guid");
                                    entity["avtex_depotidforexport"] = "";
                                }
                            }

                            // Populate composite address
                            entity["avtex_internal"] = concatenatedAddress;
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