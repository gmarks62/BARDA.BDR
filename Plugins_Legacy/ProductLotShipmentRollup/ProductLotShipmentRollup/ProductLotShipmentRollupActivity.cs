using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Query;
using Microsoft.Xrm.Sdk.Workflow;
using System;
using System.Activities;
using System.Collections.Generic;
using System.Linq;

namespace ProductLotShipmentRollup
{
    public class ProductLotShipmentRollupActivity : CodeActivity
    {
        protected override void Execute(CodeActivityContext executionContext)
        {
            ITracingService tracer = executionContext.GetExtension<ITracingService>();
            IWorkflowContext context = executionContext.GetExtension<IWorkflowContext>();
            IOrganizationServiceFactory serviceFactory = executionContext.GetExtension<IOrganizationServiceFactory>();
            IOrganizationService service = serviceFactory.CreateOrganizationService(context.UserId);

            try
            {
                bool areThereMoreRecords = false;
                string pagingCookie = "";
                Entity entity = service.Retrieve(context.PrimaryEntityName, context.PrimaryEntityId,
                    new ColumnSet(new string[] { "avtex_productlot" }));
                EntityReference parentProductLot = entity.GetAttributeValue<EntityReference>("avtex_productlot");
                tracer.Trace("Process Began at: {0}", DateTime.Now);
                tracer.Trace("Version 09/08/22 1615");
                int acceptedTotal_Lot = 0;
                int shippedTotal_Lot = 0;
                int receivedTotal_Lot = 0;
                int treatmentcoursesshippedTotal_Lot = 0;
                int treatmentcoursesreceivedTotal_Lot = 0;
                int treatmentcoursesacceptedTotal_Lot = 0;
                int quantityShipped_Lot = 0;// 3954
                int quantityReceived_Lot = 0;
                int quantityAccepted_Lot = 0;

                // Assumption: That every record contains its parent Product lot id & that every ProductLot has a Product

                if (parentProductLot != null)
                {
                    FilterExpression filterShipments = new FilterExpression();
                    filterShipments.AddCondition("avtex_productlot", ConditionOperator.Equal, parentProductLot.Id);
                    filterShipments.AddCondition("statecode", ConditionOperator.Equal, 0);
                    //
                    List<Entity> ProductLotShipmentList = new List<Entity>();
                    areThereMoreRecords = true;
                    int currentPage = 1;
                    while (areThereMoreRecords)
                    {
                        // Gather all ProductLotShipment for parent ProductLot
                        PagingInfo currentPagingInfo = new PagingInfo();
                        currentPagingInfo.PageNumber = currentPage;
                        currentPagingInfo.PagingCookie = pagingCookie;
                        tracer.Trace("Cookie: {0}",pagingCookie);
                        tracer.Trace("Page: {0}", currentPage);
                        currentPagingInfo.Count = 5000;
                        var shipmentArray = FetchMultipleRecords(context.PrimaryEntityName, filterShipments,
                        new ColumnSet(new string[] { "avtex_dosesreceived", "avtex_dosesshipped","avtex_totaldosesreceived",
                                    "avtex_treatmentcoursesshipped","avtex_treatmentcoursesreceived","avtex_treatmentcoursesaccepted",
                                    "avtex_quantityshipped", "avtex_quantityreceived", "avtex_quantityaccepted"
                        }),
                        service, currentPagingInfo, out areThereMoreRecords, out pagingCookie);
                        foreach(var singleShipment in shipmentArray)
                        {
                            ProductLotShipmentList.Add(singleShipment);
                        }
                        currentPage++;
                    }
                    if (ProductLotShipmentList.Count  == 0)
                    {
                        throw new Exception("ERROR: System did not fetch any shipments. Consult with your system administrator");
                    }

                    acceptedTotal_Lot = ProductLotShipmentList.Sum(x => x.GetAttributeValue<int>("avtex_dosesreceived"));
                    shippedTotal_Lot = ProductLotShipmentList.Sum(x => x.GetAttributeValue<int>("avtex_dosesshipped"));
                    receivedTotal_Lot = ProductLotShipmentList.Sum(x => x.GetAttributeValue<int>("avtex_totaldosesreceived"));
                    treatmentcoursesshippedTotal_Lot = ProductLotShipmentList.Sum(x => x.GetAttributeValue<int>("avtex_treatmentcoursesshipped"));
                    treatmentcoursesreceivedTotal_Lot = ProductLotShipmentList.Sum(x => x.GetAttributeValue<int>("avtex_treatmentcoursesreceived"));
                    treatmentcoursesacceptedTotal_Lot = ProductLotShipmentList.Sum(x => x.GetAttributeValue<int>("avtex_treatmentcoursesaccepted"));
                    quantityShipped_Lot = ProductLotShipmentList.Sum(x => x.GetAttributeValue<int>("avtex_quantityshipped")); // 3954
                    quantityReceived_Lot = ProductLotShipmentList.Sum(x => x.GetAttributeValue<int>("avtex_quantityreceived"));
                    quantityAccepted_Lot = ProductLotShipmentList.Sum(x => x.GetAttributeValue<int>("avtex_quantityaccepted"));

                    Entity updatedProductLot = new Entity("avtex_productlotreview");
                    updatedProductLot.Id = parentProductLot.Id;
                    updatedProductLot.Attributes.Add("avtex_acceptedquantityrollup", acceptedTotal_Lot);
                    tracer.Trace("Updated lot accepted: {0}", acceptedTotal_Lot);
                    updatedProductLot.Attributes.Add("avtex_shippedquantityrollup", shippedTotal_Lot);
                    tracer.Trace("Updated lot shipped: {0}", shippedTotal_Lot);
                    updatedProductLot.Attributes.Add("avtex_receivedquantityrollup", receivedTotal_Lot);
                    tracer.Trace("Updated lot received: {0}", receivedTotal_Lot);
                    updatedProductLot.Attributes.Add("avtex_treatmentcoursesshipped", treatmentcoursesshippedTotal_Lot);
                    tracer.Trace("Treatment Courses Shipped: {0}", treatmentcoursesshippedTotal_Lot);
                    updatedProductLot.Attributes.Add("avtex_treatmentcoursesreceived", treatmentcoursesreceivedTotal_Lot);
                    tracer.Trace("Treatment Courses Received: {0}", treatmentcoursesreceivedTotal_Lot);
                    updatedProductLot.Attributes.Add("avtex_treatmentcoursesaccepted", treatmentcoursesacceptedTotal_Lot);
                    tracer.Trace("Treatment Courses Accepted: {0}", treatmentcoursesacceptedTotal_Lot);
                    updatedProductLot.Attributes.Add("avtex_quantityshipped", quantityShipped_Lot); // 3954
                    tracer.Trace("Quantity Shipped: {0}", quantityShipped_Lot);
                    updatedProductLot.Attributes.Add("avtex_quantityreceived", quantityReceived_Lot); // 3954
                    tracer.Trace("Quantity Received: {0}", quantityReceived_Lot);
                    updatedProductLot.Attributes.Add("avtex_quantityaccepted", quantityAccepted_Lot); // 3954
                    tracer.Trace("Quantity Accepted: {0}", quantityAccepted_Lot);

                    UpdateRequest productLotRequest = new UpdateRequest();
                    productLotRequest.Target = updatedProductLot;
                    service.Execute(productLotRequest);
                    //
                    tracer.Trace("Process Ended at: {0}", DateTime.Now);
                }
                else
                {
                    tracer.Trace("Crash and Burn - Shipment {0} without a product lot", context.PrimaryEntityId);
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
        #endregion
    }
}