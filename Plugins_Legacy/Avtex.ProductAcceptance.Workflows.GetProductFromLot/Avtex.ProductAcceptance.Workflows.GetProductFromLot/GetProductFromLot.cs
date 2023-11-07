using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Activities;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Workflow;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Query;

namespace Avtex.ProductAcceptance.Workflows
{
    public class GetProductFromLot : CodeActivity
    {
        [RequiredArgument]
        [Input("Lot Reference")]
        [ReferenceTarget("avtex_productlotreview")]
        public InArgument<EntityReference> shipmentLot { get; set; }

        [Output("Manufacturer")]
        public OutArgument<string> manufacturer { get; set; }

        [Output("Product Name")]
        public OutArgument<string> productName { get; set; }

        [Output("NDC")]
        public OutArgument<string> ndc { get; set; }


        protected override void Execute(CodeActivityContext executionContext)
        {
            ITracingService tracer = executionContext.GetExtension<ITracingService>();
            IWorkflowContext context = executionContext.GetExtension<IWorkflowContext>();
            IOrganizationServiceFactory serviceFactory = executionContext.GetExtension<IOrganizationServiceFactory>();
            IOrganizationService service = serviceFactory.CreateOrganizationService(context.UserId);

            try
            {
                EntityReference erLot = this.shipmentLot.Get(executionContext);
                tracer.Trace("erLot = " + erLot.Name);
                if (erLot != null)
                {
                    tracer.Trace("erLot is not null");
                    FilterExpression filterDefinition = new FilterExpression();
                    filterDefinition.AddCondition("avtex_productlotreviewid", ConditionOperator.Equal, erLot.Id);
                    var lot = FetchMultipleRecords("avtex_productlotreview", filterDefinition, new ColumnSet(true), service).FirstOrDefault();

                    if (lot != null)
                    {
                        tracer.Trace("lot found");

                        if (lot.Attributes.Contains("avtex_product"))
                        {
                            EntityReference erProduct = lot.Attributes["avtex_product"] as EntityReference;
                            FilterExpression productFilter = new FilterExpression();
                            productFilter.AddCondition("avtex_productid", ConditionOperator.Equal, erProduct.Id);
                            var product = FetchMultipleRecords("avtex_product", productFilter, new ColumnSet(true), service).FirstOrDefault();

                            if (product != null)
                            {
                                tracer.Trace("product found");

                                tracer.Trace("----Product ID: " + product.Id.ToString());

                                if (product.Contains("avtex_organization"))
                                {
                                    EntityReference erOrg = product.Attributes["avtex_organization"] as EntityReference;
                                    tracer.Trace("----Manufacturer Name: " + erOrg.Name);

                                    manufacturer.Set(executionContext, erOrg.Name);
                                }

                                if (product.Attributes.Contains("avtex_name"))
                                    productName.Set(executionContext, product.Attributes["avtex_name"]);

                                if (product.Attributes.Contains("avtex_drugndcnumber"))
                                    ndc.Set(executionContext, product.Attributes["avtex_drugndcnumber"]);
                            }
                        }
                    } 
                    else
                    {
                        tracer.Trace("product not found");
                    }
                }
            }
            catch (Exception e)
            {
                throw new InvalidPluginExecutionException(e.Message);
            }
        }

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
    }
}
