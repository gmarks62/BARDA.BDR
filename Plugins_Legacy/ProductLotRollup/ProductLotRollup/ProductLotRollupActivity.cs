using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Query;
using Microsoft.Xrm.Sdk.Workflow;
using System;
using System.Activities;
using System.Collections.Generic;
using System.Linq;

namespace ProductLotRollup
{
    public class ProductLotRollupActivity : CodeActivity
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
                tracer.Trace("Process Began at: {0}", DateTime.Now);
                Entity entity = service.Retrieve(context.PrimaryEntityName, context.PrimaryEntityId, new ColumnSet(new string[] { "avtex_product" }));
                EntityReference parentProduct = entity.GetAttributeValue<EntityReference>("avtex_product");
                tracer.Trace("ProductLotRollupActivity Began at: {0}", DateTime.Now);
                int acceptedTotal_Product = 0;
                int shippedTotal_Product = 0;
                int receivedTotal_Product = 0;
                int currentPage = 1;
                int treatmentcoursesAuthorizedForShipmentTotal_Product = 0;
                int treatmentcoursesTotal_Product = 0;
                int treatmentcoursesShippedTotal_Product = 0;
                int treatmentcoursesReceivedTotal_Product = 0;
                int treatmentcoursesAcceptedTotal_Product = 0;
                int? dosesAuthorizedForShipment;// 5602
                int? dosesTotal;// 5602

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
                    new ColumnSet(new string[] { "avtex_acceptedquantityrollup", "avtex_shippedquantityrollup", "avtex_receivedquantityrollup"
                            , "avtex_treatmentcoursesinlot", "avtex_treatmentcoursesshipped", "avtex_treatmentcoursesreceived"
                            , "avtex_treatmentcoursesaccepted", "avtex_predeliveryapprovedbycocor", "avtex_dosesinlot"}
                    ),
                    service, currentPagingInfo, out areThereMoreRecords, out pagingCookie));
                    currentPage++;
                }
                acceptedTotal_Product = ProductLotList.Sum(x => x.GetAttributeValue<int>("avtex_acceptedquantityrollup"));
                shippedTotal_Product = ProductLotList.Sum(x => x.GetAttributeValue<int>("avtex_shippedquantityrollup"));
                receivedTotal_Product = ProductLotList.Sum(x => x.GetAttributeValue<int>("avtex_receivedquantityrollup"));
                // 3743
                treatmentcoursesAuthorizedForShipmentTotal_Product = ProductLotList.Where(x => x.GetAttributeValue<bool>("avtex_predeliveryapprovedbycocor")).Sum(x => x.GetAttributeValue<int>("avtex_treatmentcoursesinlot"));
                treatmentcoursesTotal_Product = ProductLotList.Sum(x => x.GetAttributeValue<int>("avtex_treatmentcoursesinlot"));
                treatmentcoursesShippedTotal_Product = ProductLotList.Sum(x => x.GetAttributeValue<int>("avtex_treatmentcoursesshipped"));
                treatmentcoursesReceivedTotal_Product = ProductLotList.Sum(x => x.GetAttributeValue<int>("avtex_treatmentcoursesreceived"));
                treatmentcoursesAcceptedTotal_Product = ProductLotList.Sum(x => x.GetAttributeValue<int>("avtex_treatmentcoursesaccepted"));
                // 5602
                dosesTotal = ProductLotList.Sum(x => x.GetAttributeValue<int>("avtex_dosesinlot"));
                dosesAuthorizedForShipment = ProductLotList.Where(x => x.GetAttributeValue<bool>("avtex_predeliveryapprovedbycocor")).Sum(x => x.GetAttributeValue<int>("avtex_dosesinlot"));
                //
                Entity updatedProduct = new Entity("avtex_product");
                updatedProduct.Id = parentProduct.Id;
                if (acceptedTotal_Product != 0)
                {
                    updatedProduct.Attributes.Add("avtex_acceptedquantityrollup", acceptedTotal_Product);
                    tracer.Trace("Updated product accepted: {0}", acceptedTotal_Product);
                }
                if (shippedTotal_Product != 0)
                {
                    updatedProduct.Attributes.Add("avtex_shippedquantityrollup", shippedTotal_Product);
                    tracer.Trace("Updated product shipped: {0}", shippedTotal_Product);
                }
                if (receivedTotal_Product != 0)
                {
                    updatedProduct.Attributes.Add("avtex_receivedquantityrollup", receivedTotal_Product);
                    tracer.Trace("Updated product received: {0}", receivedTotal_Product);
                }
                // 3743
                if (treatmentcoursesAuthorizedForShipmentTotal_Product != 0)
                {
                    updatedProduct.Attributes.Add("avtex_treatmentcoursesauthorizedforshipment", treatmentcoursesAuthorizedForShipmentTotal_Product);
                    tracer.Trace("Treatment Courses Auth for Shipment: {0}", treatmentcoursesAuthorizedForShipmentTotal_Product);
                }
                if (treatmentcoursesTotal_Product != 0)
                {
                    updatedProduct.Attributes.Add("avtex_treatmentcoursestotal", treatmentcoursesTotal_Product);
                    tracer.Trace("Treatment Courses Total", treatmentcoursesTotal_Product);
                }
                if (treatmentcoursesShippedTotal_Product != 0)
                {
                    updatedProduct.Attributes.Add("avtex_treatmentcoursesshipped", treatmentcoursesShippedTotal_Product);
                    tracer.Trace("Treatment Courses Shipped", treatmentcoursesShippedTotal_Product);
                }
                if (treatmentcoursesReceivedTotal_Product != 0)
                {
                    updatedProduct.Attributes.Add("avtex_treatmentcoursesreceived", treatmentcoursesReceivedTotal_Product);
                    tracer.Trace("Treatment Courses Received", treatmentcoursesReceivedTotal_Product);
                }
                if (treatmentcoursesAcceptedTotal_Product != 0)
                {
                    updatedProduct.Attributes.Add("avtex_treatmentcoursesaccepted", treatmentcoursesAcceptedTotal_Product);
                    tracer.Trace("Treatment Courses Accepted", treatmentcoursesAcceptedTotal_Product);
                }
                // 5602
                if (dosesTotal.HasValue)
                {
                    updatedProduct.Attributes.Add("avtex_dosestotalrollup", dosesTotal.Value);
                    tracer.Trace("Doses Total", dosesTotal.Value);
                }
                if (dosesAuthorizedForShipment.HasValue)
                {
                    updatedProduct.Attributes.Add("avtex_dosesauthorizedforshipmentrollup", dosesAuthorizedForShipment.Value);
                    tracer.Trace("Doses Authorized for Shipment", dosesAuthorizedForShipment.Value);
                }
                //
                UpdateRequest productRequest = new UpdateRequest();
                productRequest.Target = updatedProduct;
                service.Execute(productRequest);
                tracer.Trace("Process Ended at: {0}", DateTime.Now);

            }
            catch (Exception e)
            {
                throw new InvalidPluginExecutionException(e.Message);
            }
        }

        #region Helpers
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