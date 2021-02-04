using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using System.ServiceModel;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Query;
using Microsoft.Xrm.Sdk.Messages;

namespace ProductLot
{
    public class GetFieldsChanged : IPlugin
    {
            const string productlotEntityName = "avtex_productlotreview";

        public void Execute(IServiceProvider serviceProvider)
        {
            // Obtain the execution context from the service provider.
            IPluginExecutionContext context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));

            if (!context.InputParameters.Contains("Target"))
                throw new InvalidPluginExecutionException("Request does not contain Target entity.");
            Entity productLot = context.InputParameters["Target"] as Entity;
            if (productLot == null)
                throw new InvalidPluginExecutionException("Request does not contain Target entity.");

            if (productLot.LogicalName != productlotEntityName)
            {
                return;
            }
            //Create organization service
            IOrganizationServiceFactory serviceFactory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            IOrganizationService service = serviceFactory.CreateOrganizationService(context.UserId);
            ITracingService tracingService = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
            Entity preimagePre = new Entity();
            try
            {
                if (context.MessageName == "Update")
                {
                    if (context.PreEntityImages.Contains("preimagePre") && context.PreEntityImages["preimagePre"] is Entity)
                        preimagePre = (Entity)context.PreEntityImages["preimagePre"];
                }
                string fieldsChanged = "";

                if (productLot.Contains("avtex_name") && productLot["avtex_name"] != null)
                {
                    var previousName = "";
                    if (preimagePre.Contains("avtex_name") && preimagePre["avtex_name"] != null)
                    {
                        previousName = (string)preimagePre["avtex_name"];
                    }

                    if (previousName != productLot.GetAttributeValue<string>("avtex_name")){
                        tracingService.Trace("Final / FDP Lot No was changed");
                        fieldsChanged += "Final / FDP Lot, ";
                    }
                }

                if (productLot.Contains("avtex_finishfdpqty") && productLot["avtex_finishfdpqty"] != null)
                {
                    var previousQty = 0;
                    if (preimagePre.Contains("avtex_finishfdpqty") && preimagePre["avtex_finishfdpqty"] != null)
                    {
                        previousQty = (int)preimagePre["avtex_finishfdpqty"];
                    }

                    if (previousQty != productLot.GetAttributeValue<int>("avtex_finishfdpqty"))
                    {
                        tracingService.Trace("Unit of Sale Quantity in Lot was changed");
                        fieldsChanged += "Unit of Sale Quantity in Lot, ";
                    }
                }

                if (productLot.Contains("avtex_unitofmanufacturequantityinlot") && productLot["avtex_unitofmanufacturequantityinlot"] != null)
                {
                        var previousMfgQty = 0;
                        if (preimagePre.Contains("avtex_unitofmanufacturequantityinlot") && preimagePre["avtex_unitofmanufacturequantityinlot"] != null)
                        {
                            previousMfgQty = (int)preimagePre["avtex_unitofmanufacturequantityinlot"];
                        }

                    if (previousMfgQty != productLot.GetAttributeValue<int>("avtex_unitofmanufacturequantityinlot"))
                    {
                        tracingService.Trace("Unit of Manufacture Quantity in Lot was changed");
                        fieldsChanged += "Unit of Manufacture Quantity in Lot, ";
                    }
                }

                if (productLot.Contains("avtex_dosesinlot") && productLot["avtex_dosesinlot"] != null)
                {
                    var previousDosesinLot = 0;
                    if (preimagePre.Contains("avtex_dosesinlot") && preimagePre["avtex_dosesinlot"] != null)
                    {
                        previousDosesinLot = (int)preimagePre["avtex_dosesinlot"];
                    }

                    if (previousDosesinLot != productLot.GetAttributeValue<int>("avtex_dosesinlot"))
                    {
                        tracingService.Trace("Doses in Lot was changed");
                        fieldsChanged += "Doses in Lot, ";
                    }
                }

                if (productLot.Contains("avtex_remarks") && productLot["avtex_remarks"] != null)
                {
                    var previousRemarks = "";
                    if (preimagePre.Contains("avtex_remarks") && preimagePre["avtex_remarks"] != null)
                    {
                        previousRemarks = (string)preimagePre["avtex_remarks"];
                    }

                    if (previousRemarks != productLot.GetAttributeValue<string>("avtex_remarks"))
                    {
                        tracingService.Trace("Remarks was changed");
                        fieldsChanged += "Remarks, ";
                    }
                }
                if (productLot.Contains("avtex_manufacturerreleasedate") && productLot["avtex_manufacturerreleasedate"] != null)
                {
                    DateTime previousMfgReleaseDate = new DateTime();
                    if (preimagePre.Contains("avtex_manufacturerreleasedate") && preimagePre["avtex_manufacturerreleasedate"] != null)
                    {
                        previousMfgReleaseDate = (DateTime)preimagePre["avtex_manufacturerreleasedate"];
                    }

                    if (previousMfgReleaseDate != productLot.GetAttributeValue<DateTime>("avtex_manufacturerreleasedate"))
                    {
                        tracingService.Trace("Manufacturer Release Date was changed");
                        fieldsChanged += "Manufacturer Release Date, ";
                    }
                }

                if (!string.IsNullOrEmpty(fieldsChanged))
                {
                    fieldsChanged = fieldsChanged.Remove(fieldsChanged.Length - 2, 2);
                    productLot["avtex_listoffieldschanged"] = fieldsChanged;
                }
            }
            catch (FaultException<OrganizationServiceFault> ex)
            {
                tracingService.Trace("UpdateLastModifiedOn: {0}", ex.ToString());
                throw new InvalidPluginExecutionException("An error occurred in the Product Lot - UpdateLastModifiedOn plug-in.", ex);
            }

            catch (Exception ex)
            {
                tracingService.Trace("UpdateLastModifiedOn: {0}", ex.ToString());
                throw;
            }
        }
    }
}
