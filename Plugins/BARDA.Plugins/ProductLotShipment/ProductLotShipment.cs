using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ProductLotShipment
{
    public class ProductLotShipmentPlugin : IPlugin
    {
        private const string _globalOptionSetName = "avtex_deviationtypesoptionset";
        private const int _languageCode = 1033; //English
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
                bool areThereMoreRecords = false;
                string pagingCookie = "";
                Entity entity = new Entity();
                Entity preimage = new Entity();
                EntityReference parentProductLot = new EntityReference();
                if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is Entity)
                {
                    entity = (Entity)context.InputParameters["Target"];
                }
                // FOR DEBUGGING
                foreach (var singleAttribute in entity.Attributes)
                {
                    tracer.Trace("{0}:{1}", singleAttribute.Key, singleAttribute.Value);
                }
                // END DEBUGGING
                if (context.Stage == (int)PluginStages.PreOperation && context.MessageName == "Update")
                {
                    tracer.Trace("Pre Update");
                    preimage = (from x in context.PreEntityImages
                                select x.Value).FirstOrDefault();
                    tracer.Trace("PREIMAGE:");
                    foreach (var singleAttribute in preimage.Attributes)
                    {
                        tracer.Trace("{0}:{1}", singleAttribute.Key, singleAttribute.Value);
                    }
                    // END DEBUGGING
                    if (entity.Contains("avtex_deviationtypeoption"))
                    {
                        var optionsSelected = entity.GetAttributeValue<OptionSetValueCollection>("avtex_deviationtypeoption");
                        // Clear all existing associations
                        // Fetch all related matches
                        FilterExpression filterXref = new FilterExpression();
                        filterXref.AddCondition("avtex_productlotshipmentid", ConditionOperator.Equal, context.PrimaryEntityId);
                        var linkedRecords = FetchMultipleRecords("avtex_productlotshipment_n2n_avtex_shipmentde", filterXref, new ColumnSet(new string[] { "avtex_shipmentdeviationtypeid" }), service);
                        EntityReferenceCollection existingDeviations = new EntityReferenceCollection();
                        foreach (var existingDeviation in linkedRecords)
                        {
                            EntityReference newReference = new EntityReference() { LogicalName = "avtex_shipmentdeviationtype", Id = existingDeviation.GetAttributeValue<Guid>("avtex_shipmentdeviationtypeid") };
                            existingDeviations.Add(newReference);
                        }
                        DisassociateRequest disassociateRequest = new DisassociateRequest();
                        disassociateRequest.Relationship = new Relationship("avtex_productlotshipment_N2N_avtex_shipmentdevi");
                        disassociateRequest.RelatedEntities = existingDeviations;
                        disassociateRequest.Target = entity.ToEntityReference();
                        service.Execute(disassociateRequest);
                        tracer.Trace("Old deviations cleared");
                        entity["avtex_deviationtypes"] = "";
                        tracer.Trace("Deviation Type text cleared");
                        // Get all options
                        string readableLabel = "";
                        OptionMetadataCollection allOptions = FetchAllOptions(_globalOptionSetName, service, tracer);
                        EntityReferenceCollection newDeviations = new EntityReferenceCollection();
                        // Recreate associations
                        foreach (var singleSelection in optionsSelected)
                        {
                            //
                            foreach (var singleOption in allOptions)
                            {
                                if (singleOption.Value.Value == singleSelection.Value)
                                {
                                    FilterExpression filterNewDeviation = new FilterExpression();
                                    filterNewDeviation.AddCondition("avtex_name", ConditionOperator.Equal, singleOption.Label.UserLocalizedLabel.Label);
                                    var newDeviationId = FetchMultipleRecords("avtex_shipmentdeviationtype", filterNewDeviation, new ColumnSet(false), service).FirstOrDefault();
                                    if (newDeviationId != null)
                                    {
                                        newDeviations.Add(newDeviationId.ToEntityReference());
                                        readableLabel += string.Format("{0}, ", singleOption.Label.UserLocalizedLabel.Label);
                                    }
                                    break;
                                }
                            }
                        }
                        AssociateRequest associateRequest = new AssociateRequest();
                        associateRequest.RelatedEntities = newDeviations;
                        associateRequest.Target = entity.ToEntityReference();
                        associateRequest.Relationship = new Relationship("avtex_productlotshipment_N2N_avtex_shipmentdevi");
                        service.Execute(associateRequest);
                        // correct format of 'avtex_deviationtypes'
                        if (readableLabel.Length > 3)
                        {
                            entity["avtex_deviationtypes"] = readableLabel.Substring(0, readableLabel.Length - 2);
                        }
                    }
                    // Deprecation of workflow "Product Lot Shipment - Investigation Result Received - Set Fields"
                    if (entity.Contains("avtex_investigationresultsreceived") && entity["avtex_investigationresultsreceived"] != null && entity.GetAttributeValue<bool>("avtex_investigationresultsreceived"))
                    {
                        tracer.Trace("Product Lot Shipment - Investigation Result Received - Set Fields");
                        int statusValue = GetOptionSetValueValue("avtex_productlotshipment", "statuscode", "RQA Review", service);
                        entity["statuscode"] = new OptionSetValue() { Value = statusValue };
                    }
                    //// Deprecation of workflow "Product Lot Shipment - Copy Total Doses Accepted"
                    //if (entity.Contains("avtex_deviationquantitydoses") ||
                    //    entity.Contains("avtex_rqaconfirmed") ||
                    //    entity.Contains("avtex_shipmentdeviationsdecision") ||
                    //    entity.Contains("avtex_totaldosesreceived"))
                    //{
                    //    entity["avtex_dosesreceived"] = entity["avtex_totaldosesaccepted"];
                    //}
                    // Deprecation workflow "Product Lot Shipment - RQA Confirmed - Set Fields"
                    if (entity.Contains("avtex_rqaconfirmed") && entity["avtex_rqaconfirmed"] != null)
                    {
                        tracer.Trace("Product Lot Shipment - RQA Confirmed - Set Fields");
                        entity["avtex_rqareviewedby"] = new EntityReference() { LogicalName = "systemuser", Id = context.InitiatingUserId };
                        entity["avtex_rqarevieweddate"] = DateTime.UtcNow;
                        int dosesShipped = 0;
                        int totalDosesReceived = 0;
                        if (entity.Contains("avtex_dosesshipped"))
                        {
                            dosesShipped = entity.GetAttributeValue<int>("avtex_dosesshipped");
                        }
                        else
                        {
                            dosesShipped = preimage.GetAttributeValue<int>("avtex_dosesshipped");
                        }
                        if (entity.Contains("avtex_totaldosesreceived"))
                        {
                            totalDosesReceived = entity.GetAttributeValue<int>("avtex_totaldosesreceived");
                        }
                        else
                        {
                            totalDosesReceived = preimage.GetAttributeValue<int>("avtex_totaldosesreceived");
                        }
                        int rqaYesValue = GetOptionSetValueValue("avtex_productlotshipment", "avtex_rqaconfirmed", "Yes", service);
                        if (entity.GetAttributeValue<OptionSetValue>("avtex_rqaconfirmed").Value == rqaYesValue && dosesShipped == totalDosesReceived)
                        {
                            int reviewClosedValue = GetOptionSetValueValue("avtex_productlotshipment", "statuscode", "RQA Review - Closed", service);
                            entity["statuscode"] = new OptionSetValue() { Value = reviewClosedValue };
                        }
                    }
                    // Deprecation workflow "Product Lot Shipment - Shipment Deviations Decision - Set Fields"
                    if (entity.Contains("avtex_shipmentdeviations") && entity["avtex_shipmentdeviations"] != null)
                    {
                        tracer.Trace("Product Lot Shipment - Shipment Deviations Decision - Set Fields");
                        entity["avtex_shipmentdeviationsdecisionmadeby"] = new EntityReference() { LogicalName = "systemuser", Id = context.InitiatingUserId };
                        entity["avtex_shipmentdeviationsdecisionmadeon"] = DateTime.UtcNow;
                        int deviationAccepted = GetOptionSetValueValue("avtex_productlotshipment", "avtex_shipmentdeviations", "Accepted", service);
                        int deviationRejected = GetOptionSetValueValue("avtex_productlotshipment", "avtex_shipmentdeviations", "Rejected", service);
                        if (entity.GetAttributeValue<OptionSetValue>("avtex_shipmentdeviations").Value == deviationAccepted ||
                            entity.GetAttributeValue<OptionSetValue>("avtex_shipmentdeviations").Value == deviationRejected)
                        {
                            int reviewClosedValue = GetOptionSetValueValue("avtex_productlotshipment", "statuscode", "RQA Review - Closed", service);
                            entity["statuscode"] = new OptionSetValue() { Value = reviewClosedValue };
                        }
                        else
                        {
                            int pendingInvestigation = GetOptionSetValueValue("avtex_productlotshipment", "statuscode", "Pending Investigation", service);
                            entity["statuscode"] = new OptionSetValue() { Value = pendingInvestigation };
                        }
                    }
                    // Deprecation workflow "Product Lot Shipment - Shipment Received - Set Fields"
                    if ((entity.Contains("avtex_datereceived") && entity["avtex_datereceived"] != null) ||
                        (entity.Contains("avtex_totaldosesreceived") && entity["avtex_totaldosesreceived"] != null && entity.GetAttributeValue<int>("avtex_totaldosesreceived") > 0))
                    {
                        tracer.Trace("Product Lot Shipment - Shipment Received - Set Fields");
                        DateTime? dateReceived = null;
                        int totalDosesReceived = 0;
                        if (entity.Contains("avtex_datereceived") && entity["avtex_datereceived"] != null)
                        {
                            dateReceived = entity.GetAttributeValue<DateTime>("avtex_datereceived");
                        }
                        else
                        {
                            dateReceived = preimage.GetAttributeValue<DateTime>("avtex_datereceived");
                        }
                        if (entity.Contains("avtex_totaldosesreceived") && entity["avtex_totaldosesreceived"] != null)
                        {
                            totalDosesReceived = entity.GetAttributeValue<int>("avtex_totaldosesreceived");
                        }
                        else
                        {
                            totalDosesReceived = preimage.GetAttributeValue<int>("avtex_totaldosesreceived");
                        }
                        // Shipment Status check
                        int statusShippedValue = GetOptionSetValueValue("avtex_productlotshipment", "statuscode", "Shipped", service);
                        int currentStatus = 0;
                        if (entity.Contains("statuscode") && entity["statuscode"] != null)
                        {
                            currentStatus = entity.GetAttributeValue<OptionSetValue>("statuscode").Value;
                        }
                        else if (preimage.Contains("statuscode") && preimage["statuscode"] != null)
                        {
                            currentStatus = preimage.GetAttributeValue<OptionSetValue>("statuscode").Value;
                        }
                        //
                        if (dateReceived != null && totalDosesReceived > 0 && currentStatus == statusShippedValue)
                        {
                            int shipmentReceived = GetOptionSetValueValue("avtex_productlotshipment", "statuscode", "Shipment Received", service);
                            entity["statuscode"] = new OptionSetValue() { Value = shipmentReceived };
                        }
                    }
                    // Deprecate workflow "Product Lot Shipment: Turnaround time for Exceptions Resolution"
                    if ((entity.Contains("avtex_datereceived") && entity["avtex_datereceived"] != null) ||
                        (entity.Contains("avtex_shipmentdeviationsdecisionmadeon") && entity["avtex_shipmentdeviationsdecisionmadeon"] != null))
                    {
                        tracer.Trace("Product Lot Shipment: Turnaround time for Exceptions Resolution");
                        DateTime? dateReceived = null;
                        DateTime? deviationDate = null;
                        if (entity.Contains("avtex_datereceived") && entity["avtex_datereceived"] != null)
                        {
                            dateReceived = entity.GetAttributeValue<DateTime>("avtex_datereceived");
                        }
                        else if (preimage.Contains("avtex_datereceived") && preimage["avtex_datereceived"] != null)
                        {
                            dateReceived = preimage.GetAttributeValue<DateTime>("avtex_datereceived");
                        }
                        if (entity.Contains("avtex_shipmentdeviationsdecisionmadeon") && entity["avtex_shipmentdeviationsdecisionmadeon"] != null)
                        {
                            deviationDate = entity.GetAttributeValue<DateTime>("avtex_shipmentdeviationsdecisionmadeon");
                        }
                        else if (preimage.Contains("avtex_shipmentdeviationsdecisionmadeon") && preimage["avtex_shipmentdeviationsdecisionmadeon"] != null)
                        {
                            deviationDate = preimage.GetAttributeValue<DateTime>("avtex_shipmentdeviationsdecisionmadeon");
                        }
                        if (dateReceived != null && deviationDate != null)
                        {
                            var differenceException = deviationDate.Value.Subtract(dateReceived.Value).TotalDays;
                            if (differenceException > 0)
                            {
                                entity["avtex_turnaroundtimeforexceptionsresolution"] = differenceException;
                            }
                        }
                    }
                    // Deprecate workflow "Product Lot Shipment: Turnaround time for RQA Quality Acceptance Memo"
                    if ((entity.Contains("avtex_datereceived") && entity["avtex_datereceived"] != null) ||
                        (entity.Contains("avtex_rqarevieweddate") && entity["avtex_rqarevieweddate"] != null))
                    {
                        tracer.Trace("Product Lot Shipment: Turnaround time for RQA Quality Acceptance Memo");
                        DateTime? dateReceived = null;
                        DateTime? rqaReviewDate = null;
                        if (entity.Contains("avtex_datereceived") && entity["avtex_datereceived"] != null)
                        {
                            dateReceived = entity.GetAttributeValue<DateTime>("avtex_datereceived");
                        }
                        else if (preimage.Contains("avtex_datereceived") && preimage["avtex_datereceived"] != null)
                        {
                            dateReceived = preimage.GetAttributeValue<DateTime>("avtex_datereceived");
                        }
                        if (entity.Contains("avtex_rqarevieweddate") && entity["avtex_rqarevieweddate"] != null)
                        {
                            rqaReviewDate = entity.GetAttributeValue<DateTime>("avtex_rqarevieweddate");
                        }
                        else if (preimage.Contains("avtex_rqarevieweddate") && preimage["avtex_rqarevieweddate"] != null)
                        {
                            rqaReviewDate = preimage.GetAttributeValue<DateTime>("avtex_rqarevieweddate");
                        }
                        if (dateReceived != null && rqaReviewDate != null)
                        {
                            var differenceRQA = rqaReviewDate.Value.Subtract(dateReceived.Value).TotalDays;
                            if (differenceRQA > 0)
                            {
                                tracer.Trace("DifferenceRQA: {0}", differenceRQA);
                                entity["avtex_turnaroundtimeforrqaqualityacceptancememo"] = differenceRQA;
                            }
                        }
                    }
                    tracer.Trace("End Pre Update");
                }
                // 3752
                if (context.Stage == (int)PluginStages.PreOperation && context.MessageName == "Create")
                {
                    tracer.Trace("Pre Create");
                    //// Deprecation of workflow "Product Lot Shipment - Copy Total Doses Accepted"
                    //entity["avtex_dosesreceived"] = entity["avtex_totaldosesaccepted"];
                    // Deprecation workflow "Product Lot Shipment - Shipment Received - Set Fields"
                    if ((entity.Contains("avtex_datereceived") && entity["avtex_datereceived"] != null) &&
                        (entity.Contains("avtex_totaldosesreceived") && entity["avtex_totaldosesreceived"] != null && entity.GetAttributeValue<int>("avtex_totaldosesreceived") > 0))
                    {
                        int shipmentReceived = GetOptionSetValueValue("avtex_productlotshipment", "statuscode", "Shipment Received", service);
                        entity["statuscode"] = new OptionSetValue() { Value = shipmentReceived };
                    }
                }
                // 3107
                if (context.Stage == (int)PluginStages.PostOperation)
                {
                    tracer.Trace("POST: {0} DEPTH: {1}", context.MessageName, context.Depth);
                    bool updateRollups = false;
                    if (context.MessageName == "Create")
                    {
                        parentProductLot = entity.GetAttributeValue<EntityReference>("avtex_productlot");
                        if (!entity.Contains("avtex_crudsource") || string.IsNullOrEmpty( entity.GetAttributeValue<string>("avtex_crudsource")))//3752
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
                            // DEBUGGING
                            foreach (var singleAttribute in preimage.Attributes)
                            {
                                tracer.Trace("{0}:{1}", singleAttribute.Key, singleAttribute.Value);
                            }
                            // END DEBUGGING
                        }
                        if (preimage.Contains("avtex_productlot"))
                        {
                            parentProductLot = preimage.GetAttributeValue<EntityReference>("avtex_productlot");
                            tracer.Trace("Parent lot lookup fetched");
                        }
                        else
                        {
                            tracer.Trace("CRASH & BURN: Lot Shipment without Lot");
                        }
                    }
                    if (context.MessageName == "Delete")
                    {
                        updateRollups = true;
                    }
                    if (context.MessageName == "Update")
                    {
                        if (entity.Contains("avtex_dosesreceived") 
                            || entity.Contains("avtex_dosesshipped") 
                            || entity.Contains("avtex_totaldosesreceived")
                            || entity.Contains("avtex_treatmentcoursesshipped")
                            || entity.Contains("avtex_treatmentcoursesreceived")
                            || entity.Contains("avtex_treatmentcoursesaccepted")
                            || entity.Contains("avtex_quantityshipped") // 3954
                            || entity.Contains("avtex_quantityreceived")
                            || entity.Contains("avtex_quantityaccepted")
                            )
                        {
                            if (!entity.Contains("avtex_crudsource") || string.IsNullOrEmpty(entity.GetAttributeValue<string>("avtex_crudsource")))//3752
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
                        tracer.Trace("OK to update rollups");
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
                                tracer.Trace("Cookie: {0}", pagingCookie);
                                tracer.Trace("Page: {0}", currentPage);
                                currentPagingInfo.Count = 5000;
                                ProductLotShipmentList.AddRange(FetchMultipleRecords(context.PrimaryEntityName, filterShipments,
                                new ColumnSet(new string[] { "avtex_dosesreceived", "avtex_dosesshipped", "avtex_totaldosesreceived",
                                    "avtex_treatmentcoursesshipped","avtex_treatmentcoursesreceived","avtex_treatmentcoursesaccepted",
                                    "avtex_quantityshipped", "avtex_quantityreceived", "avtex_quantityaccepted"
                                }),
                                service, currentPagingInfo, out areThereMoreRecords, out pagingCookie));
                                currentPage++;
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
                            tracer.Trace("Process Ended at: {0}", DateTime.Now);
                        }

                    }

                }
                // end 3107
            }
            catch (Exception e)
            {
                throw new InvalidPluginExecutionException(e.Message);
            }
        }

        //3752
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

        private OptionMetadataCollection FetchAllOptions(string globalOptionSetName, IOrganizationService service, ITracingService tracer)
        {
            RetrieveOptionSetRequest retrieveOptionSetRequest =
                   new RetrieveOptionSetRequest
                   {
                       Name = _globalOptionSetName
                   };
            RetrieveOptionSetResponse retrieveOptionSetResponse = (RetrieveOptionSetResponse)service.Execute(retrieveOptionSetRequest);
            tracer.Trace("options retrieved");
            // Access the retrieved OptionSetMetadata.
            OptionSetMetadata retrievedOptionSetMetadata = (OptionSetMetadata)retrieveOptionSetResponse.OptionSetMetadata;
            return retrievedOptionSetMetadata.Options;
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

        public static int GetOptionSetValueValue(string entityName, string attributeName, string optionsetvaluelabel, IOrganizationService crmService)
        {
            int fetchedValue = 0;
            RetrieveAttributeRequest attributeRequest = new RetrieveAttributeRequest()
            {
                EntityLogicalName = entityName,
                LogicalName = attributeName,
                RetrieveAsIfPublished = true
            };
            RetrieveAttributeResponse response = (RetrieveAttributeResponse)crmService.Execute(attributeRequest);
            AttributeMetadata metadata = (AttributeMetadata)response.AttributeMetadata;
            string optionsetType = metadata.GetType().Name.ToLowerInvariant();
            int? metadataValue = 0;
            switch (optionsetType)
            {
                case "picklistattributemetadata":

                    PicklistAttributeMetadata picklistAttributes = (PicklistAttributeMetadata)metadata;
                    metadataValue = (from l in picklistAttributes.OptionSet.Options
                                     where l.Label.UserLocalizedLabel.Label.ToLowerInvariant() == optionsetvaluelabel.ToLowerInvariant()
                                     select l.Value).FirstOrDefault();
                    break;
                case "statusattributemetadata":
                    StatusAttributeMetadata statusAttributes = (StatusAttributeMetadata)metadata;
                    metadataValue = (from l in statusAttributes.OptionSet.Options
                                     where l.Label.UserLocalizedLabel.Label.ToLowerInvariant() == optionsetvaluelabel.ToLowerInvariant()
                                     select l.Value).FirstOrDefault();
                    break;
                case "stateattributemetadata":
                    StateAttributeMetadata stateAttributes = (StateAttributeMetadata)metadata;
                    metadataValue = (from l in stateAttributes.OptionSet.Options
                                     where l.Label.UserLocalizedLabel.Label.ToLowerInvariant() == optionsetvaluelabel.ToLowerInvariant()
                                     select l.Value).FirstOrDefault();
                    break;
                case "entitynameattributemetadata":
                    EntityNameAttributeMetadata entityNameAttributes = (EntityNameAttributeMetadata)metadata;
                    metadataValue = (from l in entityNameAttributes.OptionSet.Options
                                     where l.Label.UserLocalizedLabel.Label.ToLowerInvariant() == optionsetvaluelabel.ToLowerInvariant()
                                     select l.Value).FirstOrDefault();
                    break;
            }


            if (metadataValue != null)
            {
                fetchedValue = metadataValue.Value;
            }

            return fetchedValue;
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