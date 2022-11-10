using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Product_Lot_Reallocation
{
    public class ProductLotReallocationPlugin : IPlugin
    {
        #region Secure/Unsecure Configuration Setup
        private string _secureConfig = null;
        private string _unsecureConfig = null;

        public ProductLotReallocationPlugin(string unsecureConfig, string secureConfig)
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
                bool areThereMoreRecords = false;
                string pagingCookie = "";
                Entity entity = new Entity();
                Entity preimage = new Entity();
                EntityReference parentProductLot = new EntityReference();
                if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is Entity)
                {
                    entity = (Entity)context.InputParameters["Target"];
                }

                if (context.Stage == (int)PluginStages.PostOperation)
                {
                    tracer.Trace("POST: {0}", context.MessageName);
                    bool updateRollups = false;
                    if (context.MessageName == "Create")
                    {
                        updateRollups = true;
                        parentProductLot = entity.GetAttributeValue<EntityReference>("avtex_productlot");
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
                        if (preimage.Contains("avtex_productlot"))
                        {
                            parentProductLot = preimage.GetAttributeValue<EntityReference>("avtex_productlot");
                            tracer.Trace("Parent product lot lookup fetched");
                        }
                        else
                        {
                            tracer.Trace("CRASH & BURN: Lot without ProductLot");
                        }
                    }
                    if (context.MessageName == "Delete")
                    {
                        updateRollups = true;
                    }
                    if (context.MessageName == "Update")
                    {
                        if (entity.Contains("avtex_treatmentcoursesreallocated")
                            || entity.Contains("statecode")
                            || entity.Contains("avtex_quantity") // 3954
                            || entity.Contains("avtex_dosesreallocated") // 4425
                            || entity.Contains("avtex_reallocationtype") // 4427
                            )
                        {
                            updateRollups = true;
                        }
                    }
                    if (updateRollups)
                    {
                        tracer.Trace("Process Began at: {0}", DateTime.Now);
                        tracer.Trace("Parent Lot PK: {0}", parentProductLot.Id);
                        int treatmentCoursesReallocated = 0;
                        int quantityReallocated = 0; // 3954
                        int dosesReallocated = 0; // 4425
                        int totalQuanityReallocatedDeduc = 0;//4427
                        int totalTreatmentCoursesReallocatedDeduct = 0;//4427
                        int totalDosesReallocatedDeduct = 0;//4427
                        // 4427 Fetch all reallocation types with flag
                        List<Guid> allowedTypes = new List<Guid>();
                        FilterExpression filterReallocationType = new FilterExpression();
                        filterReallocationType.AddCondition("statecode", ConditionOperator.Equal, 0);
                        filterReallocationType.AddCondition("avtex_deductfromapproved", ConditionOperator.Equal, true);
                        List<Entity> preAllowedTypes = FilterValidityRange(FetchMultipleRecords("avtex_productlotreallocationtype", filterReallocationType,
                            new ColumnSet(new string[] { "avtex_validfrom", "avtex_validuntil" }), service), "avtex_validfrom", "avtex_validuntil", tracer);
                        foreach(var singleReallocationType in preAllowedTypes)
                        {
                            allowedTypes.Add(singleReallocationType.Id);
                        }
                        // end 4427
                        int currentPage = 1;
                        // Fetch all ProductLotReallocations for selected ProductLot
                        FilterExpression filterLotReallocation = new FilterExpression();
                        filterLotReallocation.AddCondition("avtex_productlot", ConditionOperator.Equal, parentProductLot.Id);
                        filterLotReallocation.AddCondition("statecode", ConditionOperator.Equal, 0);
                        filterLotReallocation.AddCondition("avtex_reallocationtype", ConditionOperator.NotNull);
                        List <Entity> ProductLotList = new List<Entity>();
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
                            ProductLotList.AddRange(FetchMultipleRecords(context.PrimaryEntityName, filterLotReallocation,
                          new ColumnSet(new string[] { "avtex_treatmentcoursesreallocated", "avtex_quantity", "avtex_dosesreallocated",
                              "avtex_reallocationtype"}),
                          service, currentPagingInfo, out areThereMoreRecords, out pagingCookie));
                            currentPage++;
                        }
                        treatmentCoursesReallocated = ProductLotList.Sum(x => x.GetAttributeValue<int>("avtex_treatmentcoursesreallocated"));
                        quantityReallocated = ProductLotList.Sum(x => x.GetAttributeValue<int>("avtex_quantity"));//3954
                        dosesReallocated = ProductLotList.Sum(x => x.GetAttributeValue<int>("avtex_dosesreallocated"));//4425
                        // 4427
                        totalQuanityReallocatedDeduc = ProductLotList.Where(y => allowedTypes.Contains(y.GetAttributeValue<EntityReference>("avtex_reallocationtype").Id)).Sum(x => x.GetAttributeValue<int>("avtex_quantity"));
                        totalTreatmentCoursesReallocatedDeduct = ProductLotList.Where(y => allowedTypes.Contains(y.GetAttributeValue<EntityReference>("avtex_reallocationtype").Id)).Sum(x => x.GetAttributeValue<int>("avtex_treatmentcoursesreallocated"));
                        totalDosesReallocatedDeduct = ProductLotList.Where(y => allowedTypes.Contains(y.GetAttributeValue<EntityReference>("avtex_reallocationtype").Id)).Sum(x => x.GetAttributeValue<int>("avtex_dosesreallocated"));
                        // end 4427
                        Entity updatedProductLot = new Entity("avtex_productlotreview");
                        updatedProductLot.Id = parentProductLot.Id;
                        updatedProductLot.Attributes.Add("avtex_treatmentcoursesreallocated", treatmentCoursesReallocated);
                        tracer.Trace("Updated Treatment Courses Reallocated: {0}", treatmentCoursesReallocated);
                        updatedProductLot.Attributes.Add("avtex_quantityreallocated", quantityReallocated); // 3954
                        tracer.Trace("Updated Quantity Reallocated: {0}", quantityReallocated);
                        updatedProductLot.Attributes.Add("avtex_totaldosesreallocatedrollup", dosesReallocated); // 4425
                        tracer.Trace("Updated Doses Reallocated: {0}", dosesReallocated);
                        // 4427
                        updatedProductLot.Attributes.Add("avtex_totalquanityreallocateddeductrollup", totalQuanityReallocatedDeduc);
                        tracer.Trace("Total Quantity Reallocated (Deduct): {0}", totalQuanityReallocatedDeduc);
                        updatedProductLot.Attributes.Add("avtex_totaltreatmentcoursesreallocateddeduct", totalTreatmentCoursesReallocatedDeduct);
                        tracer.Trace("Total Treatment Courses Reallocated (Deduct): {0}", totalTreatmentCoursesReallocatedDeduct);
                        updatedProductLot.Attributes.Add("avtex_totaldosesreallocateddeductrollup", totalDosesReallocatedDeduct);
                        tracer.Trace("Total Doses Reallocated (Deduct): {0}", totalDosesReallocatedDeduct);
                        // end 4427
                        UpdateRequest productLotReallocationRequest = new UpdateRequest();
                        productLotReallocationRequest.Target = updatedProductLot;
                        service.Execute(productLotReallocationRequest);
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

        private List<Entity> FilterValidityRange(List<Entity> stepList, string validFrom, string validUntil, ITracingService tracer)
        {
            List<Entity> filteredList = new List<Entity>();
            foreach (var singleRecord in stepList)
            {
                bool passedValidityRage = false;
                if (!singleRecord.Contains(validFrom) && !singleRecord.Contains(validUntil))
                {
                    tracer.Trace("No validity range");
                    passedValidityRage = true;
                }
                else
                {
                    if (singleRecord.Contains(validFrom) && !singleRecord.Contains(validUntil)
                        && DateTime.Compare(singleRecord.GetAttributeValue<DateTime>(validFrom).ToUniversalTime(), DateTime.UtcNow) < 0)
                    {
                        tracer.Trace("Only From");
                        passedValidityRage = true;
                    }
                    else
                        if (!singleRecord.Contains(validFrom) && singleRecord.Contains(validUntil)
                        && DateTime.Compare(DateTime.UtcNow, singleRecord.GetAttributeValue<DateTime>(validUntil).ToUniversalTime()) < 0)
                    {
                        tracer.Trace("Only Until");
                        passedValidityRage = true;
                    }
                    else
                        if (singleRecord.Contains(validFrom) && singleRecord.Contains(validUntil)
                        && DateTime.Compare(singleRecord.GetAttributeValue<DateTime>(validFrom).ToUniversalTime(), singleRecord.GetAttributeValue<DateTime>(validUntil).ToUniversalTime()) < 0 && DateTime.Compare(DateTime.UtcNow, singleRecord.GetAttributeValue<DateTime>(validUntil).ToUniversalTime()) < 0)
                    {
                        tracer.Trace("Within Validity Range");
                        passedValidityRage = true;
                    }
                }
                if (passedValidityRage)
                {
                    tracer.Trace("Returning record");
                    filteredList.Add(singleRecord);
                }
            }

            return filteredList;
        }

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