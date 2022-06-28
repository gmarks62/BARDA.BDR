using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Query;

namespace ProductLot
{
    public class ProductLotPlugin : IPlugin
    {
        public void Execute(IServiceProvider serviceProvider)
        {
            ITracingService tracer = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
            IPluginExecutionContext context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
            IOrganizationServiceFactory factory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            IOrganizationService service = factory.CreateOrganizationService(context.UserId);

            try
            {
                bool areThereMoreRecords = false;
                string pagingCookie = "";
                tracer.Trace("Process Began at: {0}", DateTime.Now);
                Entity entity = new Entity();
                Entity preimage = new Entity();
                EntityReference parentProduct = new EntityReference();
                if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is Entity)
                {
                    entity = (Entity)context.InputParameters["Target"];
                }
                //// FOR DEBUGGING
                //foreach (var singleAttribute in entity.Attributes)
                //{
                //    tracer.Trace("{0}:{1}", singleAttribute.Key, singleAttribute.Value);
                //}
                //// END DEBUGGING
                // 3107
                if (context.Stage == (int)PluginStages.PostOperation)
                {
                    tracer.Trace("POST: {0}", context.MessageName);
                    bool updateRollups = false;
                    if (context.MessageName == "Create")
                    {
                        updateRollups = true;
                        parentProduct = entity.GetAttributeValue<EntityReference>("avtex_product");
                    }
                    else if (context.MessageName == "Update" || context.MessageName == "Delete")
                    {
                        tracer.Trace("Getting preimage");
                        // Update or Delete
                        if (context.PreEntityImages.Contains("preimage") && context.PreEntityImages["preimage"] is Entity)
                        {
                            preimage = (Entity)context.PreEntityImages["preimage"];
                            tracer.Trace("Preimage fetched");
                            //// DEBUGGING
                            //foreach (var singleAttribute in preimage.Attributes)
                            //{
                            //    tracer.Trace("{0}:{1}", singleAttribute.Key, singleAttribute.Value);
                            //}
                            //// END DEBUGGING
                        }
                        if (preimage.Contains("avtex_product"))
                        {
                            parentProduct = preimage.GetAttributeValue<EntityReference>("avtex_product");
                            tracer.Trace("Parent product lookup fetched");
                        }
                        else
                        {
                            tracer.Trace("CRASH & BURN: Lot without Product");
                        }
                    }
                    if (context.MessageName == "Delete")
                    {
                        updateRollups = true;
                    }
                    if (context.MessageName == "Update")
                    {
                        if (entity.Contains("avtex_acceptedquantityrollup") || entity.Contains("avtex_shippedquantityrollup") || entity.Contains("avtex_receivedquantityrollup"))
                        {
                            updateRollups = true;
                        }
                    }
                    if (updateRollups)
                    {
                        tracer.Trace("Process Began at: {0}", DateTime.Now);
                        int acceptedTotal_Product = 0;
                        int shippedTotal_Product = 0;
                        int receivedTotal_Product = 0;
                        int currentPage = 1;

                        // Fetch all ProductLots for selected product
                        FilterExpression filterLots = new FilterExpression();
                        filterLots.AddCondition("avtex_product", ConditionOperator.Equal, parentProduct.Id);
                        filterLots.AddCondition("statecode", ConditionOperator.Equal, 0);
                        List<Entity> ProductLotList = new List<Entity>();
                        areThereMoreRecords = true;
                        currentPage = 1;
                        while (areThereMoreRecords)
                        {
                            // Gather all ProductLot for parent Product
                            PagingInfo currentPagingInfo = new PagingInfo();
                            currentPagingInfo.PageNumber = currentPage;
                            currentPagingInfo.PagingCookie = pagingCookie;
                            tracer.Trace("Cookie: {0}", pagingCookie);
                            tracer.Trace("Page: {0}", currentPage);
                            currentPagingInfo.Count = 5000;
                            ProductLotList.AddRange(FetchMultipleRecords("avtex_productlotreview", filterLots,
                            new ColumnSet(new string[] { "avtex_acceptedquantityrollup", "avtex_shippedquantityrollup",
                                "avtex_receivedquantityrollup" }),
                            service, currentPagingInfo, out areThereMoreRecords, out pagingCookie));
                            currentPage++;
                        }
                        acceptedTotal_Product = ProductLotList.Sum(x => x.GetAttributeValue<int>("avtex_acceptedquantityrollup"));
                        shippedTotal_Product = ProductLotList.Sum(x => x.GetAttributeValue<int>("avtex_shippedquantityrollup"));
                        receivedTotal_Product = ProductLotList.Sum(x => x.GetAttributeValue<int>("avtex_receivedquantityrollup"));
                        Entity updatedProduct = new Entity("avtex_product");
                        updatedProduct.Id = parentProduct.Id;
                        updatedProduct.Attributes.Add("avtex_acceptedquantityrollup", acceptedTotal_Product);
                        tracer.Trace("Updated product accepted: {0}", acceptedTotal_Product);
                        updatedProduct.Attributes.Add("avtex_shippedquantityrollup", shippedTotal_Product);
                        tracer.Trace("Updated product shipped: {0}", shippedTotal_Product);
                        updatedProduct.Attributes.Add("avtex_receivedquantityrollup", receivedTotal_Product);
                        tracer.Trace("Updated product received: {0}", receivedTotal_Product);
                        UpdateRequest productRequest = new UpdateRequest();
                        productRequest.Target = updatedProduct;
                        service.Execute(productRequest);
                        tracer.Trace("Process Ended at: {0}", DateTime.Now);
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

        public static List<Entity> FetchMultipleRecords(string entityName, FilterExpression filter, ColumnSet columnset, IOrganizationService crmService, PagingInfo pagingInfo, out bool areThereMoreRecords, out string pagingCookie)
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
                query.PageInfo = pagingInfo;
                retrieveRequest.Query = query;
                RetrieveMultipleResponse retrieveResponse = (RetrieveMultipleResponse)crmService.Execute(retrieveRequest);
                areThereMoreRecords = retrieveResponse.EntityCollection.MoreRecords;
                pagingCookie = retrieveResponse.EntityCollection.PagingCookie;
                fetchedRecords = retrieveResponse.EntityCollection.Entities.ToList();
            }
            else
            {
                areThereMoreRecords = false;
                pagingCookie = "";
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
