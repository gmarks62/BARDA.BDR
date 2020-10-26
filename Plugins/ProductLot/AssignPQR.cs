using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using System.ServiceModel;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Query;
using Microsoft.Xrm.Sdk.Messages;


namespace Avtex.DRIVe.Plugins.ProductLot
{

    public class AssignPQR : IPlugin
    {
        const string productlotEntityName = "avtex_productlotreview";
        const string pqrEntityName = "avtex_pqrteam";
        const string productEntityName = "avtex_product";
        public void Execute(IServiceProvider serviceProvider)
        {
            // Obtain the execution context from the service provider.
            IPluginExecutionContext context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));

            if (!context.InputParameters.Contains("Target"))
                throw new InvalidPluginExecutionException("Request does not contain Target entity.");
            Entity e = context.InputParameters["Target"] as Entity;
            if (e == null)
                throw new InvalidPluginExecutionException("Request does not contain Target entity.");

            if (e.LogicalName != productlotEntityName)
            {
                return;
            }
            //Create organization service
            IOrganizationServiceFactory serviceFactory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            IOrganizationService service = serviceFactory.CreateOrganizationService(context.UserId);
            ITracingService tracingService = (ITracingService)serviceProvider.GetService(typeof(ITracingService));

            try
            {
                //Get Organization 
                Entity productLot = service.Retrieve(productlotEntityName, e.Id, new ColumnSet("avtex_organization", "avtex_product", "avtex_co", "avtex_cor", "avtex_rqabackuppoc", "avtex_rqapoc"));
                Guid orgId = Guid.Empty;
                Guid productId = Guid.Empty;

              /*  if (productLot.Contains("avtex_organization") && productLot["avtex_organization"] != null)
                {
                    orgId = productLot.GetAttributeValue<EntityReference>("avtex_organization").Id;
                    tracingService.Trace("orgId = " + orgId.ToString());
                }
                else
                {
                    return;
                }*/

                if (productLot.Contains("avtex_product") && productLot["avtex_product"] != null)
                {
                    productId = productLot.GetAttributeValue<EntityReference>("avtex_product").Id;
                    tracingService.Trace("productId = " + productId.ToString());
                }
                else
                {
                    return;
                }

                Entity product = service.Retrieve(productEntityName, productId, new ColumnSet("avtex_organization"));
                if (product.Contains("avtex_organization") && product["avtex_organization"] != null)
                {
                    orgId = product.GetAttributeValue<EntityReference>("avtex_organization").Id;
                    tracingService.Trace("orgId = " + orgId.ToString());
                }
                else
                {
                    return;
                }
                

               string todayDate = String.Format("{0:yyyy-MM-dd}", DateTime.Today);
                string fetch = @"<fetch version='1.0' output-format='xml-platform' mapping='logical' distinct='true'>
                <entity name='avtex_pqrteam'>
                <attribute name='avtex_name' />
                <attribute name='createdon' />
                <attribute name='avtex_sortorder' />
                <attribute name='avtex_rqapoc' />
                <attribute name='avtex_rqabackuppoc' />
                <attribute name='avtex_cor' />
                <attribute name='avtex_co' />
                <attribute name='avtex_pqrteamid' />
                <order attribute='avtex_sortorder' descending='false' />
             <filter type='and'>
                  <filter type='or'>
                    <condition attribute='avtex_validfrom' operator='on-or-before' value='"+ todayDate + @"' />
                    <condition attribute='avtex_validfrom' operator='null' />
                  </filter>
                  <filter type='or'>
                    <condition attribute='avtex_validuntil' operator='on-or-after' value='" + todayDate + @"' />
                    <condition attribute='avtex_validuntil' operator='null' />
                  </filter>
                </filter>
                <link-entity name='account' from='avtex_pqrteamid' to='avtex_pqrteamid' link-type='inner' alias='aa'>
                  <filter type='and'>
                    <condition attribute='accountid' operator='eq' value='" + orgId + @"' />
                  </filter>
                </link-entity>";
               /* if (productId != Guid.Empty)
                {
                    fetch += @"<link-entity name='avtex_product' from='avtex_pqrteamid' to='avtex_pqrteamid' link-type='inner' alias='ab'>
                    <filter type='and'>
                    <condition attribute='avtex_productid' operator='eq' value='" + productId + @"' />
                    </filter>
                    </link-entity>";
                }*/

                fetch += "</entity></fetch>";
                tracingService.Trace("FETCH = " + fetch);
                EntityCollection ec = service.RetrieveMultiple(new FetchExpression(fetch));
            
                if (ec.Entities.Count > 0)
                {
                    Entity pqr = ec.Entities[0];
                    tracingService.Trace("pqr is not null");
                    if (pqr.Contains("avtex_co") && pqr["avtex_co"] != null)
                    {
                        productLot["avtex_co"] = pqr.GetAttributeValue<EntityReference>("avtex_co");
                    }

                    if (pqr.Contains("avtex_cor") && pqr["avtex_cor"] != null)
                    {
                        productLot["avtex_cor"] = pqr.GetAttributeValue<EntityReference>("avtex_cor");
                    }

                    if (pqr.Contains("avtex_rqapoc") && pqr["avtex_rqapoc"] != null)
                    {
                        productLot["avtex_rqapoc"] = pqr.GetAttributeValue<EntityReference>("avtex_rqapoc");
                    }

                    if (pqr.Contains("avtex_rqabackuppoc") && pqr["avtex_rqabackuppoc"] != null)
                    {
                        productLot["avtex_rqabackuppoc"] = pqr.GetAttributeValue<EntityReference>("avtex_rqabackuppoc");
                    }

                    service.Update(productLot);
                }
                else
                {
                    tracingService.Trace("PCR Team is null");
                }
            }


            catch (FaultException<OrganizationServiceFault> ex)
            {
                tracingService.Trace("Assign PQR: {0}", ex.ToString());
                throw new InvalidPluginExecutionException("An error occurred in the Product Lot - Assign PQR plug-in.", ex);
            }

            catch (Exception ex)
            {
                tracingService.Trace("AssignPQR: {0}", ex.ToString());
                throw;
            }
        }
        
    }

}
