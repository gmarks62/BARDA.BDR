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
                bool areThereMoreRecords = false;
                string pagingCookie = "";
                Entity entity = new Entity();
                Entity preimage = new Entity();
                EntityReference parentProduct = new EntityReference();
                if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is Entity)
                {
                    entity = (Entity)context.InputParameters["Target"];
                }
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
                // 3743
                if (context.Stage == (int)PluginStages.PostOperation)
                {
                    tracer.Trace("POST: {0}", context.MessageName);
                    bool updateRollups = false;
                    if (context.MessageName == "Create")
                    {
                        parentProduct = entity.GetAttributeValue<EntityReference>("avtex_product");
                        if (!entity.Contains("avtex_crudsource") || string.IsNullOrEmpty(entity.GetAttributeValue<string>("avtex_crudsource")))//3752
                        {
                            // Change originated in Dynamics
                            updateRollups = true;
                        }
                        else
                        {
                            // Change originated via Import
                            updateRollups = false;
                            CreateRollupBroker(context.PrimaryEntityName, context.PrimaryEntityId, service);
                        }
                    }
                    else if (context.MessageName == "Update" || context.MessageName == "Delete")
                    {
                        tracer.Trace("Getting preimage");
                        // Update or Delete
                        if (context.PreEntityImages.Contains("preimage") && context.PreEntityImages["preimage"] is Entity)
                        {
                            preimage = (Entity)context.PreEntityImages["preimage"];
                            tracer.Trace("Preimage fetched");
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
                        if (entity.Contains("avtex_treatmentcoursesordered") ||
                            entity.Contains("avtex_orderquantityindoses")//5602
                            )
                        {
                            if (!entity.Contains("avtex_crudsource") || string.IsNullOrEmpty(entity.GetAttributeValue<string>("avtex_crudsource")))//4454
                            {
                                // Update originated in Dynamics
                                updateRollups = true;
                            }
                            else
                            {
                                // Update originated via Import
                                updateRollups = false;
                                CreateRollupBroker(context.PrimaryEntityName, context.PrimaryEntityId, service);
                            }
                        }
                    }
                    if (updateRollups)
                    {
                        tracer.Trace("Process Began at: {0}", DateTime.Now);
                        tracer.Trace("Parent PK: {0}", parentProduct.Id);
                        int treatmentCoursesOrdered = 0;
                        int? dosesOrdered;//5602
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
                            new ColumnSet(new string[] { "avtex_treatmentcoursesordered",
                            "avtex_orderquantityindoses"}),
                            service, currentPagingInfo, out areThereMoreRecords, out pagingCookie));
                            currentPage++;
                        }
                        treatmentCoursesOrdered = ReplenishmentList.Sum(x => x.GetAttributeValue<int>("avtex_treatmentcoursesordered"));
                        dosesOrdered = ReplenishmentList.Sum(x => x.GetAttributeValue<int>("avtex_orderquantityindoses"));//5602
                        Entity updatedProduct = new Entity("avtex_product");
                        updatedProduct.Id = parentProduct.Id;
                        if (treatmentCoursesOrdered != 0)
                        {
                            updatedProduct.Attributes.Add("avtex_treatmentcoursesordered", treatmentCoursesOrdered);
                            tracer.Trace("Updated Treatment Courses Ordered: {0}", treatmentCoursesOrdered);
                        }
                        // 5602
                        if(dosesOrdered.HasValue)
                        {
                            updatedProduct.Attributes.Add("avtex_dosesorderedrollup", dosesOrdered.Value);
                            tracer.Trace("Updated Doses Ordered: {0}", dosesOrdered.Value);
                        }
                        //
                        UpdateRequest replenishmentLineRequest = new UpdateRequest();
                        replenishmentLineRequest.Target = updatedProduct;
                        service.Execute(replenishmentLineRequest);
                        tracer.Trace("Process Ended at: {0}", DateTime.Now);
                    }
                }
                // end 3743
            }
            catch (Exception e)
            {
                throw new InvalidPluginExecutionException(e.Message);
            }
        }
        #region helpers
        // 4454
        private void CreateRollupBroker(string primaryEntityName, Guid primaryEntityId, IOrganizationService service)
        {
            FilterExpression filterBroker = new FilterExpression();
            filterBroker.AddCondition("avtex_entityname", ConditionOperator.Equal, primaryEntityName);
            filterBroker.AddCondition("avtex_entityid", ConditionOperator.Equal, primaryEntityId.ToString());
            filterBroker.AddCondition("avtex_importdate", ConditionOperator.Equal, DateTime.UtcNow.Date);
            filterBroker.AddCondition("avtex_processdate", ConditionOperator.Null);
            var brokerRecord = FetchMultipleRecords("avtex_rollupbroker", filterBroker, new ColumnSet(false), service).FirstOrDefault();
            if (brokerRecord == null)
            {
                Entity newBroker = new Entity("avtex_rollupbroker");
                newBroker["avtex_entityname"] = primaryEntityName;
                newBroker["avtex_entityid"] = primaryEntityId.ToString();
                newBroker["avtex_importdate"] = DateTime.UtcNow.Date;
                service.Create(newBroker);
            }
        }
        // end 4454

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