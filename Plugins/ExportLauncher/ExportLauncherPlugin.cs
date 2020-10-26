using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ExportLauncher
{
    public class ExportLauncherPlugin : IPlugin
    {
        #region Secure/Unsecure Configuration Setup
        private string _secureConfig = null;
        private string _unsecureConfig = null;

        public ExportLauncherPlugin(string unsecureConfig, string secureConfig)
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
                Entity entity = (Entity)context.InputParameters["Target"];
                Entity preimage = new Entity();
                string individualFilter = "";
                if (context.Stage == (int)PluginStages.PreOperation && (context.MessageName == "Update"))
                {
                    if (entity.Contains("avtex_lastrequested") && entity["avtex_lastrequested"] != null)
                    {
                        if (entity.Contains("avtex_lastidlaunched") && entity["avtex_lastidlaunched"] != null)
                        {
                            individualFilter = entity.GetAttributeValue<string>("avtex_lastidlaunched");
                        }

                        if (context.PreEntityImages.Contains("preimage") && context.PreEntityImages["preimage"] is Entity)

                        {
                            preimage = (Entity)context.PreEntityImages["preimage"];
                            if ((preimage.Contains("avtex_viewname") || preimage.Contains("avtex_fetchxml") || preimage.Contains("avtex_layoutxml")) 
                                && preimage.Contains("avtex_entityname"))
                            {
                                string passedViewName = "";
                                string passedFetchXml = "";
                                string passedLayoutXml = "";
                                bool containsTimestamp = false;
                                if (preimage.Contains("avtex_viewname"))
                                {
                                    passedViewName = preimage.GetAttributeValue<string>("avtex_viewname");
                                }
                                if (preimage.Contains("avtex_fetchxml"))
                                {
                                    passedFetchXml = preimage.GetAttributeValue<string>("avtex_fetchxml");
                                }
                                if (preimage.Contains("avtex_layoutxml"))
                                {
                                    passedLayoutXml = preimage.GetAttributeValue<string>("avtex_layoutxml");
                                }
                                if (preimage.Contains("avtex_exporttimestampfield"))
                                {
                                    containsTimestamp = true;
                                }
                                // Verify if target user exists
                                if (preimage.Contains("avtex_userid"))
                                {
                                    Entity newExportLog = new Entity("avtex_exportlog");
                                    newExportLog["avtex_userid"] = preimage.GetAttributeValue<EntityReference>("avtex_userid");
                                    newExportLog["avtex_entityname"] = preimage.GetAttributeValue<string>("avtex_entityname");
                                    newExportLog["avtex_viewname"] = passedViewName;
                                    newExportLog["avtex_fetchxml"] = passedFetchXml;
                                    newExportLog["avtex_layoutxml"] = passedLayoutXml;
                                    newExportLog["avtex_filename"] = string.Format("{0}_Individual_{1}.csv", preimage.GetAttributeValue<string>("avtex_name"), DateTime.Now.ToString("yyyyMMddHHmmss"));
                                    if (containsTimestamp)
                                    {
                                        newExportLog["avtex_exporttimestampfield"] = preimage.GetAttributeValue<string>("avtex_exporttimestampfield");
                                    }
                                    service.Create(newExportLog);
                                }
                                // Verify if export is for parent organization
                                if (preimage.Contains("avtex_accountid"))
                                {
                                    Entity newExportLog = new Entity("avtex_exportlog");
                                    newExportLog["avtex_parentorganizationid"] = preimage.GetAttributeValue<EntityReference>("avtex_accountid");
                                    newExportLog["avtex_entityname"] = preimage.GetAttributeValue<string>("avtex_entityname");
                                    newExportLog["avtex_viewname"] = passedViewName;
                                    newExportLog["avtex_fetchxml"] = passedFetchXml;
                                    newExportLog["avtex_layoutxml"] = passedLayoutXml;
                                    newExportLog["avtex_filename"] = string.Format("{0}_BB_{1}.csv", preimage.GetAttributeValue<string>("avtex_name"), DateTime.Now.ToString("yyyyMMddHHmmss"));
                                    if (containsTimestamp)
                                    {
                                        newExportLog["avtex_exporttimestampfield"] = preimage.GetAttributeValue<string>("avtex_exporttimestampfield");
                                    }
                                    service.Create(newExportLog);
                                }
                                // Verify if there are any manufacturers associated 
                                FilterExpression filterConnection = new FilterExpression();
                                filterConnection.AddCondition("record1id", ConditionOperator.Equal, context.PrimaryEntityId);
                                var connectionArray = FetchMultipleRecords("connection", filterConnection, new ColumnSet(new string[] { "record2id" }), service);
                                foreach (var singleAccount in connectionArray)
                                {
                                    if (singleAccount.GetAttributeValue<EntityReference>("record2id").LogicalName == "account")
                                    {
                                        Entity newExportLog = new Entity("avtex_exportlog");
                                        newExportLog["avtex_accountid"] = singleAccount.GetAttributeValue<EntityReference>("record2id");
                                        newExportLog["avtex_entityname"] = preimage.GetAttributeValue<string>("avtex_entityname");
                                        newExportLog["avtex_viewname"] = passedViewName;
                                        newExportLog["avtex_fetchxml"] = passedFetchXml;
                                        newExportLog["avtex_layoutxml"] = passedLayoutXml;
                                        Entity accountRecord = service.Retrieve(singleAccount.GetAttributeValue<EntityReference>("record2id").LogicalName, singleAccount.GetAttributeValue<EntityReference>("record2id").Id, new ColumnSet(new string[] { "name" }));
                                        newExportLog["avtex_filename"] = string.Format("{0}_{1}_{2}.csv", preimage.GetAttributeValue<string>("avtex_name"), DateTime.Now.ToString("yyyyMMddHHmmss"), accountRecord.GetAttributeValue<string>("name"));
                                        if (!string.IsNullOrEmpty(individualFilter))
                                        {
                                            newExportLog["avtex_filterindividualid"] = individualFilter;
                                        }
                                        if (containsTimestamp)
                                        {
                                            newExportLog["avtex_exporttimestampfield"] = preimage.GetAttributeValue<string>("avtex_exporttimestampfield");
                                        }
                                        service.Create(newExportLog);
                                    }
                                }
                            }
                        }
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