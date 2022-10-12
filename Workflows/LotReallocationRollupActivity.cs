using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Query;
using Microsoft.Xrm.Sdk.Workflow;
using System;
using System.Activities;
using System.Collections.Generic;
using System.Linq;

namespace LotReallocationRollup
{
    public class LotReallocationRollupActivity : CodeActivity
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
                Entity entity = new Entity();
                entity = service.Retrieve(context.PrimaryEntityName, context.PrimaryEntityId, new ColumnSet(new string[] { "avtex_productlot", "avtex_treatmentcoursesreallocated", "avtex_dosesreallocated" }));
                // NOTE: Remember to add avtex_quantity when FLU stories are merged - 10/03/22

                

                Entity preimage = new Entity();
                EntityReference parentProductLot = new EntityReference();
                parentProductLot = entity.GetAttributeValue<EntityReference>("avtex_productlot");
                //
                tracer.Trace("Process Began at: {0}", DateTime.Now);
                tracer.Trace("Parent Lot PK: {0}", parentProductLot.Id);
                int treatmentCoursesReallocated = 0;
                int quantityReallocated = 0; // 3954
                int dosesReallocated = 0; // 4425
                int currentPage = 1;
                // Fetch all ProductLotReallocations for selected ProductLot
                FilterExpression filterLotReallocation = new FilterExpression();
                filterLotReallocation.AddCondition("avtex_productlot", ConditionOperator.Equal, parentProductLot.Id);
                filterLotReallocation.AddCondition("statecode", ConditionOperator.Equal, 0);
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
                    // NOTE: Since this code was grabbed from SprintDev BEFORE the avtex_quantity had been deployed to PROD
                    // We need to exclude avtex_quantity from all calculations - 10/03/22
                    if (entity.Contains("avtex_quantity"))
                    {
                        ProductLotList.AddRange(FetchMultipleRecords(context.PrimaryEntityName, filterLotReallocation,
                      new ColumnSet(new string[] { "avtex_treatmentcoursesreallocated", "avtex_quantity", "avtex_dosesreallocated" }),
                      service, currentPagingInfo, out areThereMoreRecords, out pagingCookie));
                    }
                    else
                    {
                        ProductLotList.AddRange(FetchMultipleRecords(context.PrimaryEntityName, filterLotReallocation,
                      new ColumnSet(new string[] { "avtex_treatmentcoursesreallocated", "avtex_dosesreallocated" }),
                      service, currentPagingInfo, out areThereMoreRecords, out pagingCookie));
                    }
                    currentPage++;
                }
                treatmentCoursesReallocated = ProductLotList.Sum(x => x.GetAttributeValue<int>("avtex_treatmentcoursesreallocated"));
                if (entity.Contains("avtex_quantity"))
                {
                    quantityReallocated = ProductLotList.Sum(x => x.GetAttributeValue<int>("avtex_quantity"));//3954
                }
                dosesReallocated = ProductLotList.Sum(x => x.GetAttributeValue<int>("avtex_dosesreallocated"));//4425
                Entity updatedProductLot = new Entity("avtex_productlotreview");
                updatedProductLot.Id = parentProductLot.Id;
                updatedProductLot.Attributes.Add("avtex_treatmentcoursesreallocated", treatmentCoursesReallocated);
                tracer.Trace("Updated Treatment Courses Reallocated: {0}", treatmentCoursesReallocated);
                if (entity.Contains("avtex_quantity"))
                {
                    updatedProductLot.Attributes.Add("avtex_quantityreallocated", quantityReallocated); // 3954
                }
                tracer.Trace("Updated Quantity Reallocated: {0}", quantityReallocated);
                updatedProductLot.Attributes.Add("avtex_totaldosesreallocatedrollup", dosesReallocated); // 4425
                tracer.Trace("Updated Doses Reallocated: {0}", dosesReallocated);
                UpdateRequest productLotReallocationRequest = new UpdateRequest();
                productLotReallocationRequest.Target = updatedProductLot;
                service.Execute(productLotReallocationRequest);
                tracer.Trace("Process Ended at: {0}", DateTime.Now);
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