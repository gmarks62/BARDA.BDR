using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ProductLotShipment
{
    public class ProductLotShipmentPlugin : IPlugin
    {
        #region Secure/Unsecure Configuration Setup
        private string _secureConfig = null;
        private string _unsecureConfig = null;

        public ProductLotShipmentPlugin(string unsecureConfig, string secureConfig)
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
                if (context.Stage == (int)PluginStages.PostOperation && (context.MessageName == "Associate" || context.MessageName == "Disassociate"))

                {
                    foreach(var parameter in context.InputParameters)
                    {
                        tracer.Trace("{0}:{1}", parameter.Key, parameter.Value.ToString());
                    }
                    if (context.InputParameters.Contains("Relationship"))
                    {
                        var targetEntityReference = (EntityReference)context.InputParameters["Target"];
                        if (targetEntityReference.LogicalName == "avtex_shipmentdeviationtype")
                        {
                            var relationshipName = ((Relationship)context.InputParameters["Relationship"]).SchemaName;
                            var relatedEntityReference = ((EntityReferenceCollection)context.InputParameters["RelatedEntities"])[0];
                            if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is EntityReference && relatedEntityReference.LogicalName == "avtex_productlotshipment" && relationshipName == "avtex_productlotshipment_N2N_avtex_shipmentdevi")
                            {
                                // Fetch all related matches
                                FilterExpression filterXref = new FilterExpression();
                                filterXref.AddCondition("avtex_productlotshipmentid", ConditionOperator.Equal, relatedEntityReference.Id);
                                var linkedRecords = FetchMultipleRecords("avtex_productlotshipment_n2n_avtex_shipmentde", filterXref, new ColumnSet(new string[] { "avtex_shipmentdeviationtypeid" }), service);
                                tracer.Trace("Passed xref inquiry");
                                string deviationLabels = "";
                                foreach(var linkedRecord in linkedRecords)
                                {
                                    var deviationType = service.Retrieve("avtex_shipmentdeviationtype", linkedRecord.GetAttributeValue<Guid>("avtex_shipmentdeviationtypeid"), new ColumnSet(new string[] { "avtex_name" }));
                                    deviationLabels += string.Format("{0} | ", deviationType.GetAttributeValue<string>("avtex_name"));
                                }
                                Entity updatedShipment = new Entity(relatedEntityReference.LogicalName);
                                updatedShipment.Id = relatedEntityReference.Id;
                                if (deviationLabels.Length > 3)
                                {
                                    // remove last separator
                                    deviationLabels = deviationLabels.Substring(0, deviationLabels.Length - 3);
                                }
                                updatedShipment["avtex_deviationtypes"] = deviationLabels;
                                service.Update(updatedShipment);
                                tracer.Trace("Shipment updated");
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

        public List<Entity> FetchMultipleRecords(string entityName, FilterExpression filter, ColumnSet columnset, IOrganizationService crmService)
        {
            try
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
                return fetchedRecords;
            }
            catch (Exception e)
            {
                //tracer.Trace("FetchMultipleRecords BOMBED, no retrieveResponse created: " + e.Message);
                throw new Exception(e.Message);
            }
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