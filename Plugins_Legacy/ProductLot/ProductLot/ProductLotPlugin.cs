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
                Entity preimagePre = new Entity();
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
                // 2994
                if (context.Stage == (int)PluginStages.PreOperation)
                {
                    if (context.MessageName == "Update" || context.MessageName == "Delete")
                    {
                        tracer.Trace("Getting preimagePre");
                        // Update or Delete
                        if (context.PreEntityImages.Contains("preimage") && context.PreEntityImages["preimage"] is Entity)
                        {
                            preimagePre = (Entity)context.PreEntityImages["preimage"];
                            tracer.Trace("PreimagePre fetched");
                        }
                    }
                    if (context.MessageName == "Update" || context.MessageName == "Create")
                    {
                        int calc_treatmentcoursesinlot = 0;
                        int calc_avtex_treatmentcoursesreallocated = 0;
                        int calc_statuscode = 0;
                        int calc_treatmentcoursesshipped = 0;
                        //4425
                        int calc_dosesinlot = 0;
                        int calc_totaldosesreallocated = 0;
                        int calc_shippedquantityrollup = 0;
                        // end 4425
                        bool calc_reviewprocessiscomplete = false;
                        // Calculate Total Treatment Courses Available to USG
                        if (entity.Contains("avtex_treatmentcoursesinlot")
                            || entity.Contains("avtex_treatmentcoursesreallocated")
                            || entity.Contains("statuscode")
                            || entity.Contains("avtex_reviewprocessiscomplete")
                            || entity.Contains("avtex_treatmentcoursesshipped")
                            )
                        {
                            if (entity.Contains("avtex_treatmentcoursesinlot"))
                            {
                                calc_treatmentcoursesinlot = entity.GetAttributeValue<int>("avtex_treatmentcoursesinlot");
                            }
                            else if (preimagePre.Contains("avtex_treatmentcoursesinlot"))
                            {
                                calc_treatmentcoursesinlot = preimagePre.GetAttributeValue<int>("avtex_treatmentcoursesinlot");
                            }
                            if (entity.Contains("avtex_treatmentcoursesreallocated"))
                            {
                                calc_avtex_treatmentcoursesreallocated = entity.GetAttributeValue<int>("avtex_treatmentcoursesreallocated");
                            }
                            else if (preimagePre.Contains("avtex_treatmentcoursesreallocated"))
                            {
                                calc_avtex_treatmentcoursesreallocated = preimagePre.GetAttributeValue<int>("avtex_treatmentcoursesreallocated");
                            }
                            if (entity.Contains("statuscode"))
                            {
                                calc_statuscode = entity.GetAttributeValue<OptionSetValue>("statuscode").Value;
                            }
                            else if (preimagePre.Contains("statuscode"))
                            {
                                calc_statuscode = preimagePre.GetAttributeValue<OptionSetValue>("statuscode").Value;
                            }
                            if (entity.Contains("avtex_treatmentcoursesshipped"))
                            {
                                calc_treatmentcoursesshipped = entity.GetAttributeValue<int>("avtex_treatmentcoursesshipped");
                            }
                            else if (preimagePre.Contains("avtex_treatmentcoursesshipped"))
                            {
                                calc_treatmentcoursesshipped = preimagePre.GetAttributeValue<int>("avtex_treatmentcoursesshipped");
                            }
                            if (entity.Contains("avtex_reviewprocessiscomplete"))
                            {
                                calc_reviewprocessiscomplete = entity.GetAttributeValue<bool>("avtex_reviewprocessiscomplete");
                            }
                            else if (preimagePre.Contains("avtex_reviewprocessiscomplete"))
                            {
                                calc_reviewprocessiscomplete = preimagePre.GetAttributeValue<bool>("avtex_reviewprocessiscomplete");
                            }
                            // calculation
                            string calc_statusLabel = "";
                            if (calc_statuscode != 0)
                            {
                                calc_statusLabel = GetOptionSetValueLabel("avtex_productlotreview", "statuscode", calc_statuscode, service);
                            }
                            // deprecation 5369
                            //if (calc_statusLabel == "CO Approved-PreDelivery" || calc_reviewprocessiscomplete)
                            //{
                            //    entity["avtex_totaltreatmentcoursesavailabletousg"] = calc_treatmentcoursesinlot - calc_avtex_treatmentcoursesreallocated;
                            //}
                            //else
                            //{
                            //    entity["avtex_totaltreatmentcoursesavailabletousg"] = 0;
                            //}
                            //entity["avtex_nettreatmentcoursesavailabletousg"] = entity.GetAttributeValue<int>("avtex_totaltreatmentcoursesavailabletousg") - calc_treatmentcoursesshipped;
                            // end 5369
                        }
                        // 4425 - Calculate Net Doses Available to USG
                        if (entity.Contains("avtex_dosesinlot")
                            || entity.Contains("avtex_totaldosesreallocatedrollup")
                            || entity.Contains("avtex_shippedquantityrollup"))
                        {
                            if (entity.Contains("avtex_dosesinlot"))
                            {
                                calc_dosesinlot = entity.GetAttributeValue<int>("avtex_dosesinlot");
                            }
                            else if (preimagePre.Contains("avtex_dosesinlot"))
                            {
                                calc_dosesinlot = preimagePre.GetAttributeValue<int>("avtex_dosesinlot");
                            }
                            if (entity.Contains("avtex_totaldosesreallocatedrollup"))
                            {
                                calc_totaldosesreallocated = entity.GetAttributeValue<int>("avtex_totaldosesreallocatedrollup");
                            }
                            else if (preimagePre.Contains("avtex_totaldosesreallocatedrollup"))
                            {
                                calc_totaldosesreallocated = preimagePre.GetAttributeValue<int>("avtex_totaldosesreallocatedrollup");
                            }
                            if (entity.Contains("avtex_shippedquantityrollup"))
                            {
                                calc_shippedquantityrollup = entity.GetAttributeValue<int>("avtex_shippedquantityrollup");
                            }
                            else if (preimagePre.Contains("avtex_shippedquantityrollup"))
                            {
                                calc_shippedquantityrollup = preimagePre.GetAttributeValue<int>("avtex_shippedquantityrollup");
                            }
                            // deprecation 5369
                            //entity["avtex_netdosesavailabletousgmanual"] = calc_dosesinlot - calc_totaldosesreallocated - calc_shippedquantityrollup;
                            // end 5369
                        }
                        // end 4425
                    }
                    // end 2994
                    // Initialize participants in calculations
                    if (context.MessageName == "Create")
                    {
                        // 5604 deprecation of blanket initialization
                        //// List of columns to initialize to 0
                        //List<string> columnsToInit = new List<string>();
                        //columnsToInit.Add("avtex_dosesinlot");
                        //columnsToInit.Add("avtex_totaldosesreallocatedrollup");
                        //columnsToInit.Add("avtex_shippedquantityrollup");
                        //columnsToInit.Add("avtex_treatmentcoursesinlot");
                        //columnsToInit.Add("avtex_treatmentcoursesreallocated");
                        //columnsToInit.Add("avtex_treatmentcoursesshipped");
                        ////
                        //foreach (var singleColumn in columnsToInit)
                        //{
                        //    if (!entity.Contains(singleColumn))
                        //    {
                        //        entity[singleColumn] = 0;
                        //    }
                        //}
                        List<string> columnsToInit = new List<string>();
                        if (entity.Contains("avtex_quantityinlot") && entity.GetAttributeValue<int>("avtex_quantityinlot") >=0)
                        {
                            tracer.Trace("Init avtex_quantityinlot");
                            columnsToInit = new List<string>();
                            columnsToInit.Add("avtex_quantityshipped");
                            columnsToInit.Add("avtex_quantityreallocated");
                            columnsToInit.Add("avtex_totalquanityreallocateddeductrollup");
                            foreach (var singleColumn in columnsToInit)
                            {
                                if (!entity.Contains(singleColumn))
                                {
                                    entity[singleColumn] = 0;
                                }
                            }
                        }
                        if (entity.Contains("avtex_treatmentcoursesinlot") && entity.GetAttributeValue<int>("avtex_treatmentcoursesinlot") >=0)
                        {
                            tracer.Trace("Init avtex_treatmentcoursesinlot");
                            columnsToInit = new List<string>();
                            columnsToInit.Add("avtex_treatmentcoursesshipped");
                            columnsToInit.Add("avtex_treatmentcoursesreallocated");
                            columnsToInit.Add("avtex_totaltreatmentcoursesreallocateddeduct");
                            foreach (var singleColumn in columnsToInit)
                            {
                                if (!entity.Contains(singleColumn))
                                {
                                    entity[singleColumn] = 0;
                                }
                            }
                        }
                        if (entity.Contains("avtex_dosesinlot") && entity.GetAttributeValue<int>("avtex_dosesinlot") >=0)
                        {
                            tracer.Trace("Iinit avtex_dosesinlot");
                            columnsToInit = new List<string>();
                            columnsToInit.Add("avtex_shippedquantityrollup");
                            columnsToInit.Add("avtex_totaldosesreallocatedrollup");
                            columnsToInit.Add("avtex_totaldosesreallocateddeductrollup");
                            foreach (var singleColumn in columnsToInit)
                            {
                                if (!entity.Contains(singleColumn))
                                {
                                    entity[singleColumn] = 0;
                                }
                            }
                        }
                        // Change status (from deprecated workflow 'Product Lot - On Create - Notification')
                        // Find "Under RQA Review"
                        if (entity.Contains("avtex_rqapoc") || entity.Contains("avtex_rqabackuppoc"))
                        {
                            int lotStatus = GetOptionSetValueValue("avtex_productlotreview", "statuscode", "Under RQA Review", service);
                            entity["statuscode"] = new OptionSetValue() { Value = lotStatus };
                        }
                    }
                    // PRE-UPDATE
                    // 5604
                    if (context.MessageName == "Update")
                    {
                        // Remember to load QuantityInLot, TreatmentCoursesInLot and DosesInLot in the preimage for PRE Update
                        bool noShipments = false;
                        bool noReallocations = false;
                        int? initialQuantityInLot = null;
                        int? initialTreatmentCoursesInLot = null;
                        int? initialDosesInLot = null;
                        FilterExpression filterAssociatedShipments = new FilterExpression();
                        filterAssociatedShipments.AddCondition("avtex_productlot", ConditionOperator.Equal, context.PrimaryEntityId);
                        filterAssociatedShipments.AddCondition("statecode", ConditionOperator.Equal, 0);
                        var associatedShipments = FetchMultipleRecords("avtex_productlotshipment", filterAssociatedShipments, new ColumnSet(false), service).FirstOrDefault();
                        if (associatedShipments == null)
                        {
                            noShipments = true;
                        }
                        FilterExpression filterAssociatedReallocations = new FilterExpression();
                        filterAssociatedReallocations.AddCondition("avtex_productlot", ConditionOperator.Equal, context.PrimaryEntityId);
                        filterAssociatedReallocations.AddCondition("statecode", ConditionOperator.Equal, 0);
                        var associatedReallocations = FetchMultipleRecords("avtex_productlotreallocation", filterAssociatedReallocations, new ColumnSet(false), service).FirstOrDefault();
                        if (associatedReallocations == null)
                        {
                            noReallocations = true;
                        }
                        if (noShipments)
                        {
                            if (entity.Contains("avtex_treatmentcoursesinlot"))
                            {
                                initialTreatmentCoursesInLot = entity.GetAttributeValue<int>("avtex_treatmentcoursesinlot");
                            }
                            else if (preimagePre.Contains("avtex_treatmentcoursesinlot"))
                            {
                                initialTreatmentCoursesInLot = preimagePre.GetAttributeValue<int>("avtex_treatmentcoursesinlot");
                            }
                            if (initialTreatmentCoursesInLot.HasValue && initialTreatmentCoursesInLot.Value >= 0)
                            {
                                entity["avtex_treatmentcoursesshipped"] = 0;
                            }
                            else
                            {
                                entity["avtex_treatmentcoursesshipped"] = null;
                            }
                            //
                            if (entity.Contains("avtex_quantityinlot"))
                            {
                                initialQuantityInLot = entity.GetAttributeValue<int>("avtex_quantityinlot");
                            }
                            else if (preimagePre.Contains("avtex_quantityinlot"))
                            {
                                initialQuantityInLot = preimagePre.GetAttributeValue<int>("avtex_quantityinlot");
                            }
                            if (initialQuantityInLot.HasValue && initialQuantityInLot.Value >= 0)
                            {
                                entity["avtex_quantityshipped"] = 0;
                            }
                            else
                            {
                                entity["avtex_quantityshipped"] = null;
                            }
                            //
                            if (entity.Contains("avtex_dosesinlot"))
                            {
                                initialDosesInLot = entity.GetAttributeValue<int>("avtex_dosesinlot");
                            }
                            else if (preimagePre.Contains("avtex_dosesinlot"))
                            {
                                initialDosesInLot = preimagePre.GetAttributeValue<int>("avtex_dosesinlot");
                            }
                            if (initialDosesInLot.HasValue && initialDosesInLot.Value >= 0)
                            {
                                entity["avtex_shippedquantityrollup"] = 0;
                            }
                            else
                            {
                                entity["avtex_shippedquantityrollup"] = null;
                            }

                        }
                        if (noReallocations)
                        {
                            if (entity.Contains("avtex_treatmentcoursesinlot"))
                            {
                                initialTreatmentCoursesInLot = entity.GetAttributeValue<int>("avtex_treatmentcoursesinlot");
                            }
                            else if (preimagePre.Contains("avtex_treatmentcoursesinlot"))
                            {
                                initialTreatmentCoursesInLot = preimagePre.GetAttributeValue<int>("avtex_treatmentcoursesinlot");
                            }
                            if (initialTreatmentCoursesInLot.HasValue && initialTreatmentCoursesInLot.Value >= 0)
                            {
                                entity["avtex_treatmentcoursesreallocated"] = 0;
                                entity["avtex_totaltreatmentcoursesreallocateddeduct"] = 0;
                            }
                            else
                            {
                                entity["avtex_treatmentcoursesreallocated"] = null;
                                entity["avtex_totaltreatmentcoursesreallocateddeduct"] = null;
                            }
                            //
                            if (entity.Contains("avtex_quantityinlot"))
                            {
                                initialQuantityInLot = entity.GetAttributeValue<int>("avtex_quantityinlot");
                            }
                            else if (preimagePre.Contains("avtex_quantityinlot"))
                            {
                                initialQuantityInLot = preimagePre.GetAttributeValue<int>("avtex_quantityinlot");
                            }
                            if (initialQuantityInLot.HasValue && initialQuantityInLot.Value >= 0)
                            {
                                entity["avtex_quantityreallocated"] = 0;
                            }
                            else
                            {
                                entity["avtex_quantityreallocated"] = null;
                            }
                            //
                            if (entity.Contains("avtex_dosesinlot"))
                            {
                                initialDosesInLot = entity.GetAttributeValue<int>("avtex_dosesinlot");
                            }
                            else if (preimagePre.Contains("avtex_dosesinlot"))
                            {
                                initialDosesInLot = preimagePre.GetAttributeValue<int>("avtex_dosesinlot");
                            }
                            if (initialDosesInLot.HasValue && initialDosesInLot.Value >= 0)
                            {
                                entity["avtex_totaldosesreallocatedrollup"] = 0;
                                entity["avtex_totaldosesreallocateddeductrollup"] = 0;
                            }
                            else
                            {
                                entity["avtex_totaldosesreallocatedrollup"] = null;
                                entity["avtex_totaldosesreallocateddeductrollup"] = null;
                            }


                        }
                    }
                    // end 5604
                }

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
                        if (entity.Contains("avtex_acceptedquantityrollup") 
                            || entity.Contains("avtex_shippedquantityrollup") 
                            || entity.Contains("avtex_receivedquantityrollup")
                            || entity.Contains("avtex_treatmentcoursesinlot")
                            || entity.Contains("avtex_treatmentcoursesshipped")
                            || entity.Contains("avtex_treatmentcoursesreceived")
                            || entity.Contains("avtex_treatmentcoursesaccepted")
                            || entity.Contains("avtex_predeliveryapprovedbycocor")
                            || entity.Contains("avtex_dosesinlot") //5602
                            )//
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

        public static string GetOptionSetValueLabel(string entityName, string attributeName, int optionsetvalue, IOrganizationService crmService)
        {
            string fetchedLabel = String.Empty;
            RetrieveAttributeRequest attributeRequest = new RetrieveAttributeRequest()
            {
                EntityLogicalName = entityName,
                LogicalName = attributeName,
                RetrieveAsIfPublished = true
            };
            RetrieveAttributeResponse response = (RetrieveAttributeResponse)crmService.Execute(attributeRequest);
            AttributeMetadata metadata = (AttributeMetadata)response.AttributeMetadata;
            string optionsetType = metadata.GetType().Name.ToLowerInvariant();
            Microsoft.Xrm.Sdk.Label metadataLabel = null;
            switch (optionsetType)
            {
                case "picklistattributemetadata":
                    PicklistAttributeMetadata picklistAttributes = (PicklistAttributeMetadata)metadata;
                    metadataLabel = (from l in picklistAttributes.OptionSet.Options
                                     where l.Value == optionsetvalue
                                     select l.Label).FirstOrDefault();
                    break;
                case "statusattributemetadata":
                    StatusAttributeMetadata statusAttributes = (StatusAttributeMetadata)metadata;
                    metadataLabel = (from l in statusAttributes.OptionSet.Options
                                     where l.Value == optionsetvalue
                                     select l.Label).FirstOrDefault();
                    break;
                case "stateattributemetadata":
                    StateAttributeMetadata stateAttributes = (StateAttributeMetadata)metadata;
                    metadataLabel = (from l in stateAttributes.OptionSet.Options
                                     where l.Value == optionsetvalue
                                     select l.Label).FirstOrDefault();
                    break;
            }
            if (metadataLabel != null)
            {
                fetchedLabel = metadataLabel.UserLocalizedLabel.Label;
            }

            return fetchedLabel;
        }

        public int GetOptionSetValueValue(string entityName, string attributeName, string optionsetvaluelabel, IOrganizationService crmService)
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
