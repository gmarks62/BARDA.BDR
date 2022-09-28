using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Query;
using Microsoft.Xrm.Sdk.Workflow;
using System;
using System.Activities;
using System.Collections.Generic;
using System.Linq;

namespace ReplenishmentLineRollup
{
    public class ReplenishmentlineRollupActivity : CodeActivity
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
                    new ColumnSet(new string[] { "avtex_product" }));
                EntityReference parentProduct = entity.GetAttributeValue<EntityReference>("avtex_product");
                tracer.Trace("ReplenishmentLineRollup Began at: {0}", DateTime.Now);
                tracer.Trace("Parent PK: {0}", parentProduct.Id);
                int treatmentCoursesOrdered = 0;
                int currentPage = 1;
                // Fetch all ProductLotReallocations for selected ProductLot
                FilterExpression filterProduct = new FilterExpression();
                filterProduct.AddCondition("avtex_product", ConditionOperator.Equal, parentProduct.Id);
                filterProduct.AddCondition("statecode", ConditionOperator.Equal, 0);
                List<Entity> ReplenishmentList = new List<Entity>();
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
                    ReplenishmentList.AddRange(FetchMultipleRecords(context.PrimaryEntityName, filterProduct,
                    new ColumnSet(new string[] { "avtex_treatmentcoursesordered" }),
                    service, currentPagingInfo, out areThereMoreRecords, out pagingCookie));
                    currentPage++;
                }
                treatmentCoursesOrdered = ReplenishmentList.Sum(x => x.GetAttributeValue<int>("avtex_treatmentcoursesordered"));
                Entity updatedProduct = new Entity("avtex_product");
                updatedProduct.Id = parentProduct.Id;
                updatedProduct.Attributes.Add("avtex_treatmentcoursesordered", treatmentCoursesOrdered);
                tracer.Trace("Updated Treatment Courses Ordered: {0}", treatmentCoursesOrdered);
                UpdateRequest replenishmentLineRequest = new UpdateRequest();
                replenishmentLineRequest.Target = updatedProduct;
                service.Execute(replenishmentLineRequest);
                tracer.Trace("ReplenishmentLineRollup Ended at: {0}", DateTime.Now);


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