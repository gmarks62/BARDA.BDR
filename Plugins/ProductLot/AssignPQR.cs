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

            try
            {
                if (context.Stage == (int)PluginStages.PreOperation && context.MessageName == "Create")
                {
                    Guid orgId = Guid.Empty;
                    Guid productId = Guid.Empty;

                    if (productLot.Contains("avtex_product") && productLot["avtex_product"] != null)
                    {
                        productId = productLot.GetAttributeValue<EntityReference>("avtex_product").Id;
                        tracingService.Trace("productId = " + productId.ToString());
                    }
                    else
                    {
                        return;
                    }

                    Entity product = service.Retrieve(productEntityName, productId, new ColumnSet(new string[] { "avtex_pqrteamid" }));

                    if (!product.Contains("avtex_pqrteamid") || product["avtex_pqrteamid"] == null)
                    {
                        tracingService.Trace("ERROR: Product misconfigured - Missing PQR Team");
                        return;
                    }


                    //   string todayDate = String.Format("{0:yyyy-MM-dd}", DateTime.Today);
                    //   string fetch = @"<fetch version='1.0' output-format='xml-platform' mapping='logical' distinct='true'>
                    //   <entity name='avtex_pqrteam'>
                    //   <attribute name='avtex_name' />
                    //   <attribute name='createdon' />
                    //   <attribute name='avtex_sortorder' />
                    //   <attribute name='avtex_rqapoc' />
                    //   <attribute name='avtex_rqabackuppoc' />
                    //   <attribute name='avtex_cor' />
                    //   <attribute name='avtex_co' />
                    //   <attribute name='avtex_pqrteamid' />
                    //   <order attribute='avtex_sortorder' descending='false' />
                    //<filter type='and'>
                    //     <filter type='or'>
                    //       <condition attribute='avtex_validfrom' operator='on-or-before' value='" + todayDate + @"' />
                    //       <condition attribute='avtex_validfrom' operator='null' />
                    //     </filter>
                    //     <filter type='or'>
                    //       <condition attribute='avtex_validuntil' operator='on-or-after' value='" + todayDate + @"' />
                    //       <condition attribute='avtex_validuntil' operator='null' />
                    //     </filter>
                    //   </filter>
                    //   <link-entity name='account' from='avtex_pqrteamid' to='avtex_pqrteamid' link-type='inner' alias='aa'>
                    //     <filter type='and'>
                    //       <condition attribute='accountid' operator='eq' value='" + orgId + @"' />
                    //     </filter>
                    //   </link-entity>";
                    //   /* if (productId != Guid.Empty)
                    //    {
                    //        fetch += @"<link-entity name='avtex_product' from='avtex_pqrteamid' to='avtex_pqrteamid' link-type='inner' alias='ab'>
                    //        <filter type='and'>
                    //        <condition attribute='avtex_productid' operator='eq' value='" + productId + @"' />
                    //        </filter>
                    //        </link-entity>";
                    //    }*/

                    //   fetch += "</entity></fetch>";
                    //   tracingService.Trace("FETCH = " + fetch);
                    //   EntityCollection ec = service.RetrieveMultiple(new FetchExpression(fetch));

                    // 2635
                    FilterExpression filterPqrTeam = new FilterExpression();
                    filterPqrTeam.AddCondition("avtex_pqrteamid", ConditionOperator.Equal, product.GetAttributeValue<EntityReference>("avtex_pqrteamid").Id);
                    List<Entity> pqrTeamList = FilterValidityRange(FetchMultipleRecords("avtex_pqrteam", filterPqrTeam,
                        new ColumnSet(new string[] { "avtex_rqapoc", "avtex_rqabackuppoc", "avtex_cor", "avtex_co" }), service),
                        "avtex_validfrom", "avtex_validuntil", tracingService);

                    if (pqrTeamList.Count > 0)
                    {
                        Entity pqrTeamRecord = pqrTeamList[0];
                        tracingService.Trace("pqr is not null");
                        if (pqrTeamRecord.Contains("avtex_co") && pqrTeamRecord["avtex_co"] != null)
                        {
                            productLot["avtex_co"] = pqrTeamRecord.GetAttributeValue<EntityReference>("avtex_co");
                        }

                        if (pqrTeamRecord.Contains("avtex_cor") && pqrTeamRecord["avtex_cor"] != null)
                        {
                            productLot["avtex_cor"] = pqrTeamRecord.GetAttributeValue<EntityReference>("avtex_cor");
                        }

                        if (pqrTeamRecord.Contains("avtex_rqapoc") && pqrTeamRecord["avtex_rqapoc"] != null)
                        {
                            productLot["avtex_rqapoc"] = pqrTeamRecord.GetAttributeValue<EntityReference>("avtex_rqapoc");
                        }

                        if (pqrTeamRecord.Contains("avtex_rqabackuppoc") && pqrTeamRecord["avtex_rqabackuppoc"] != null)
                        {
                            productLot["avtex_rqabackuppoc"] = pqrTeamRecord.GetAttributeValue<EntityReference>("avtex_rqabackuppoc");
                        }
                    }
                    else
                    {
                        tracingService.Trace("PCR Team is null");
                    }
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

        #region helpers
        // Added by AAL for 2635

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
