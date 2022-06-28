using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Runtime.Serialization.Json;
using Microsoft.Crm.Sdk.Messages;

namespace ImportLog
{
    public class ImportLogPlugin : IPlugin
    {
        public string OrganizationId { get; set; }
        // 2563
        public bool DeactiveIfEdit { get; set; } = false;
        //
        #region Secure/Unsecure Configuration Setup
        private string _secureConfig = null;
        private string _unsecureConfig = null;

        public ImportLogPlugin(string unsecureConfig, string secureConfig)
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
            Entity entity = (Entity)context.InputParameters["Target"];
            try
            {
                
                StringBuilder executionLog = new StringBuilder();
                if (context.Stage == (int)PluginStages.PreOperation && (context.MessageName == "Create" || context.MessageName == "Update"))
                {
                    if (entity.Contains("avtex_body") && entity["avtex_body"] != null)
                    {
                        // Parse header
                        string header = entity.GetAttributeValue<string>("avtex_body").Split(new[] { '\r', '\n' }).FirstOrDefault();
                        tracer.Trace("Header parsed");
                        executionLog.AppendLine("Header parsed");
                        // Fetch import header  record
                        FilterExpression filterHeader = new FilterExpression();
                        filterHeader.AddCondition("statecode", ConditionOperator.Equal, 0);
                        // future add validity range
                        filterHeader.AddCondition("avtex_header", ConditionOperator.Equal, header);
                        var fetchedHeader = FetchMultipleRecords("avtex_importheader", filterHeader, new ColumnSet(new string[] { "avtex_name", "avtex_entityname", "avtex_uniqueid", "avtex_order" }), "avtex_order", OrderType.Ascending, service);

                        foreach (var singleHeader in fetchedHeader)
                        {
                            tracer.Trace("Header found: {0}", singleHeader.GetAttributeValue<string>("avtex_name"));
                            executionLog.AppendLine(string.Format("Header processed - {0}", singleHeader.GetAttributeValue<string>("avtex_name")));
                            executionLog.AppendLine("-------------------");
                            //
                            ProcessMapping(singleHeader, entity, header, executionLog, tracer, service);

                        }
                        if (fetchedHeader.Count == 0)
                        {
                            tracer.Trace("Header not found");
                            executionLog.AppendLine(header);
                            executionLog.AppendLine("Header NOT found");
                        }
                        entity["avtex_executionlog"] = executionLog.ToString();
                    }
                }


            }
            catch (Exception e)
            {
                //// Generate event log
                //FilterExpression filterType = new FilterExpression();
                //filterType.AddCondition("avtex_name", ConditionOperator.Equal, "System Health");
                //var systemHealthId = FetchMultipleRecords("avtex_eventlogtype", filterType, new ColumnSet(false), service).FirstOrDefault();
                //if (systemHealthId != null)
                //{
                //    tracer.Trace("===== Writing Event Log =====");
                //    Entity newEventLog = new Entity("avtex_eventlog");
                //    newEventLog.Attributes.Add("avtex_eventlogtypeid", new EntityReference() { Id = systemHealthId.Id, LogicalName = systemHealthId.LogicalName });
                //    string messageIntro = "This is an automated message from the BARDA Dynamics 365 system to alert you that an import log record has failed. <br><br><span style='font-weight:bold;'>Dynamics Trace Log Message:</span>";
                //    string failedFile = string.Format("File Name: {0} -", entity.GetAttributeValue<string>("avtex_filename"));
                //    newEventLog.Attributes.Add("avtex_message", string.Format("{0}{1}{2}", messageIntro, failedFile, e.Message));
                //    newEventLog.Attributes.Add("avtex_name", string.Format("Import data Failed: {0}", DateTime.UtcNow));
                //    newEventLog.Attributes.Add("avtex_filename", entity.GetAttributeValue<string>("avtex_filename"));
                //    var newLogId = service.Create(newEventLog);
                //    tracer.Trace("New event log {0}", newLogId);

                //}
                throw new Exception(e.Message);
            }
        }

        private void ProcessMapping(Entity retrievedHeader, Entity entity, string header, StringBuilder executionLog, ITracingService tracer, IOrganizationService service)
        {

            // Look if record is new
            FilterExpression filterUniqueId = new FilterExpression();
            string[] uniqueIdFields = new string[0];
            if (!string.IsNullOrEmpty(retrievedHeader.GetAttributeValue<string>("avtex_uniqueid")))
            {
                uniqueIdFields = retrievedHeader.GetAttributeValue<string>("avtex_uniqueid").Split(',');

            }
            // Get associated mappings
            FilterExpression filterMapping = new FilterExpression();
            filterMapping.AddCondition("statecode", ConditionOperator.Equal, 0);
            filterMapping.AddCondition("avtex_importheaderid", ConditionOperator.Equal, retrievedHeader.Id);
            List<Entity> fetchedMappings = FetchMultipleRecords("avtex_importmapping", filterMapping, new ColumnSet(new string[] { "avtex_isrequiredoncreation", "avtex_sourcecolumn", "avtex_targetcolumn", "avtex_targetlookupcolumn" }), service);
            // Get metadata for current entity's attributes
            RetrieveEntityRequest entityRequest = new RetrieveEntityRequest();
            entityRequest.LogicalName = retrievedHeader.GetAttributeValue<string>("avtex_entityname");
            entityRequest.EntityFilters = EntityFilters.Attributes;
            entityRequest.RetrieveAsIfPublished = false;
            RetrieveEntityResponse entityResponse = (RetrieveEntityResponse)service.Execute(entityRequest);

            // Parse CSV
            var parsedCSV = entity.GetAttributeValue<string>("avtex_body").Split(new[] { '\r', '\n' });
            for (var i = 1; i < parsedCSV.Length; i++)
            {
                filterUniqueId = new FilterExpression();
                var parsedLine = ProcessLine(parsedCSV[i], header.Split(','));
                if (parsedLine.Count > 0)
                {
                    if (parsedLine.Count == 1 && parsedLine.First().Key == "ERROR")
                    {
                        executionLog.AppendLine(parsedLine.First().Value);// bubble up offending line
                        tracer.Trace(parsedLine.First().Value);
                    }
                    else
                    {
                        Entity upsertedFromImportLog = new Entity(retrievedHeader.GetAttributeValue<string>("avtex_entityname"));
                        // Mapping composite fields
                        var compositeFieldList = fetchedMappings.Where(x => x.GetAttributeValue<string>("avtex_sourcecolumn").IndexOf("+") != -1).Select(x => x);
                        foreach (var singleComposite in compositeFieldList)
                        {
                            //Parse Values from CSV line
                            var fieldsForComposite = singleComposite.GetAttributeValue<string>("avtex_sourcecolumn").Split('+');
                            var compositeValue = "";
                            foreach (var field4Composite in fieldsForComposite)
                            {
                                tracer.Trace("Compositing: {0}", field4Composite);
                                var single4Composite = parsedLine.Where(x => x.Key == field4Composite).Select(x => x.Value).FirstOrDefault();

                                if (single4Composite != null && retrievedHeader.GetAttributeValue<string>("avtex_entityname") == "avtex_replenishmentline" && field4Composite == "Awardee")
                                {
                                    // 1611 - Adding uniqueness using GUID of account
                                    // Assumption: No duplicate names in Account (Organization)
                                    FilterExpression filterAwardee = new FilterExpression();
                                    filterAwardee.AddCondition("name", ConditionOperator.Equal, single4Composite);
                                    var accountAwarded = FetchMultipleRecords("account", filterAwardee, new ColumnSet(false), service).FirstOrDefault();
                                    if (accountAwarded != null)
                                    {
                                        single4Composite = accountAwarded.Id.ToString();
                                    }

                                }

                                if (single4Composite != null)
                                {
                                    compositeValue += single4Composite;
                                }

                            }

                            Dictionary<string, string> compositeColumn = new Dictionary<string, string>();
                            compositeColumn.Add(singleComposite.GetAttributeValue<string>("avtex_sourcecolumn"), compositeValue);
                            tracer.Trace("Composite Value to pass: {0} to {1}", compositeValue, compositeColumn.First().Key);
                            MapColumn(upsertedFromImportLog, compositeColumn.First(), retrievedHeader, fetchedMappings, entityResponse, tracer, uniqueIdFields, filterUniqueId, service);
                        }
                        // Simple Mapping
                        tracer.Trace("About to start mapping {0} record", retrievedHeader.GetAttributeValue<string>("avtex_entityname"));
                        foreach (var singleColumn in parsedLine)
                        {
                            if (singleColumn.Key == "Organization Import ID")
                            {
                                OrganizationId = singleColumn.Key;
                            }
                            //executionLog.AppendLine(string.Format("{0}: {1}", singleColumn.Key, singleColumn.Value));
                            MapColumn(upsertedFromImportLog, singleColumn, retrievedHeader, fetchedMappings, entityResponse, tracer, uniqueIdFields, filterUniqueId, service);
                        }
                       

                        // Verify if UPDATE
                        if (!string.IsNullOrEmpty(retrievedHeader.GetAttributeValue<string>("avtex_uniqueid")))
                        {
                            bool IsOkToCreateOrUpdate = true;
                            //whole line = parsedCSV[i]
                            var requiredColumns = fetchedMappings.Where(x => x.GetAttributeValue<bool>("avtex_isrequiredoncreation")).Select(x => x);
                            foreach (var requiredColumn in requiredColumns)
                            {
                                if (requiredColumn.Contains("avtex_targetcolumn"))
                                {
                                    if (!upsertedFromImportLog.Contains(requiredColumn.GetAttributeValue<string>("avtex_targetcolumn")) 
                                        || upsertedFromImportLog[requiredColumn.GetAttributeValue<string>("avtex_targetcolumn")] == null 
                                        || Convert.ToString(upsertedFromImportLog[requiredColumn.GetAttributeValue<string>("avtex_targetcolumn")]) == string.Empty)
                                    {
                                        IsOkToCreateOrUpdate = false;
                                        executionLog.AppendLine(string.Format("Warning: Line missing required '{0}' - '{1}'", requiredColumn.GetAttributeValue<string>("avtex_targetcolumn"), parsedCSV[i].Substring(0, 50) + "..."));
                                        tracer.Trace("Warning: Line missing required '{0}' - '{1}'", requiredColumn.GetAttributeValue<string>("avtex_targetcolumn"), parsedCSV[i].Substring(0,50) + "...");
                                        break;
                                    }

                                }
                                else
                                {
                                    // need to inspect targetlookupcolumn
                                    if (requiredColumn.Contains("avtex_targetlookupcolumn"))
                                    {
                                        using (var ms = new MemoryStream(Encoding.Unicode.GetBytes(requiredColumn.GetAttributeValue<string>("avtex_targetlookupcolumn"))))
                                        {
                                            DataContractJsonSerializer linkerRecord = new DataContractJsonSerializer(typeof(Linker));
                                            Linker linkerObject = (Linker)linkerRecord.ReadObject(ms);
                                            if (!upsertedFromImportLog.Contains(linkerObject.SourceSyncColumn) 
                                                || upsertedFromImportLog[linkerObject.SourceSyncColumn] == null 
                                                || Convert.ToString(upsertedFromImportLog[linkerObject.SourceSyncColumn]) == string.Empty)
                                            {
                                                IsOkToCreateOrUpdate = false;
                                                executionLog.AppendLine(string.Format("Update Warning: Line missing required '{0}' - '{1}'", linkerObject.SourceSyncColumn, parsedCSV[i].Substring(0, 50) + "..."));
                                                tracer.Trace("Update Warning: Line missing required '{0}' - '{1}'", linkerObject.SourceSyncColumn, parsedCSV[i].Substring(0, 50)+"...");
                                                break;
                                            }
                                        }
                                    }
                                }
                            }
                            if (IsOkToCreateOrUpdate)
                            {
                                tracer.Trace("Begin create/update record routine");
                                string[] mappedFields = upsertedFromImportLog.Attributes.Select(x => x.Key).ToArray(); // get existing attributes to see if an update is really needed
                                
                                //
                                // Special case Composite keys
                                // Depots (since Awardee is part of the key but doesn't map directly to any columns, we need to use parentid
                                if (retrievedHeader.GetAttributeValue<string>("avtex_entityname") == "customeraddress")
                                {
                                    if (!upsertedFromImportLog.Contains("parentid"))
                                    {
                                        tracer.Trace("Adding parentid to mappings for '{0}'", OrganizationId);
                                        // Populate parentid
                                        FilterExpression filterAddressWithDepot = new FilterExpression();
                                        filterAddressWithDepot.AddCondition("avtex_organizationimportid", ConditionOperator.Equal, OrganizationId);
                                        var associatedDepot = FetchMultipleRecords("account", filterAddressWithDepot, new ColumnSet(false), service).FirstOrDefault();
                                        if (associatedDepot != null)
                                        {
                                            upsertedFromImportLog["parentid"] = new EntityReference() { LogicalName = "account", Id = associatedDepot.Id };
                                        }
                                    }
                                    filterUniqueId.AddCondition("parentid", ConditionOperator.Equal, upsertedFromImportLog.GetAttributeValue<EntityReference>("parentid").Id);
                                }
                                // Decomposing filter
                                tracer.Trace("Components of search filter next ...");
                                foreach (var component in filterUniqueId.Conditions)
                                {
                                    tracer.Trace(component.AttributeName);
                                }
                                //

                                var oldRecord = FetchMultipleRecords(retrievedHeader.GetAttributeValue<string>("avtex_entityname"), filterUniqueId, new ColumnSet(mappedFields), service).FirstOrDefault();
                                if (oldRecord == null)
                                {
                                    // Insert
                                    tracer.Trace("CREATING {0}", retrievedHeader.GetAttributeValue<string>("avtex_entityname"));
                                    // Special cases
                                    switch (retrievedHeader.GetAttributeValue<string>("avtex_entityname"))
                                    {
                                        case "customeraddress":
                                            if (!upsertedFromImportLog.Contains("avtex_depotid") || string.IsNullOrEmpty(upsertedFromImportLog.GetAttributeValue<string>("avtex_depotid")))
                                            {
                                                tracer.Trace("Composite key needed");
                                                string newDepotId = "";
                                                // 1611
                                                if (upsertedFromImportLog.Contains("parentid") && upsertedFromImportLog.GetAttributeValue<EntityReference>("parentid").LogicalName == "account")
                                                {
                                                    newDepotId += upsertedFromImportLog.GetAttributeValue<EntityReference>("parentid").Id.ToString();
                                                }
                                                // end 1611
                                                // 1883
                                                if (upsertedFromImportLog.Contains("name"))
                                                {
                                                    newDepotId += upsertedFromImportLog.GetAttributeValue<string>("name");
                                                }
                                                // end 1883
                                                if (upsertedFromImportLog.Contains("line1"))
                                                {
                                                    newDepotId += upsertedFromImportLog.GetAttributeValue<string>("line1");
                                                }
                                                if (upsertedFromImportLog.Contains("line2"))
                                                {
                                                    newDepotId += upsertedFromImportLog.GetAttributeValue<string>("line2");
                                                }
                                                if (upsertedFromImportLog.Contains("postalcode"))
                                                {
                                                    newDepotId += upsertedFromImportLog.GetAttributeValue<string>("postalcode");
                                                }
                                                upsertedFromImportLog["avtex_depotid"] = newDepotId;
                                                tracer.Trace("Depot Id mapped: {0}", newDepotId);
                                            }
                                            else
                                            {
                                                tracer.Trace("Composite key NOT needed");
                                                
                                            }
                                            break;
                                    }
                                  
                                    tracer.Trace("About to create new {0}", retrievedHeader.GetAttributeValue<string>("avtex_entityname"));
                                    // US3752
                                    if (upsertedFromImportLog.LogicalName == "avtex_productlotshipment")
                                    {
                                        //upsertedFromImportLog["importsequencenumber"] = (int)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
                                        upsertedFromImportLog["avtex_crudsource"] = "Import";
                                    }
                                    // end US3752
                                    var newId = service.Create(upsertedFromImportLog);
                                    tracer.Trace("Successfully created {0}", retrievedHeader.GetAttributeValue<string>("avtex_entityname"));
                                    executionLog.AppendLine(string.Format("{2} with id {0} created. Source '{1}'", newId, parsedCSV[i].Substring(0,50) + "...", upsertedFromImportLog.LogicalName));
                                    tracer.Trace("{2} with id {0} created. Source '{1}'", newId, parsedCSV[i].Substring(0, 50) + "...", upsertedFromImportLog.LogicalName);
                                }
                                else
                                {
                                    bool verifiedUpdateNeeded = false;
                                    string oldData = "";
                                    foreach(var singleOldData in oldRecord.Attributes)
                                    {
                                        oldData += string.Format("{0}:{1}|", singleOldData.Key, singleOldData.Value);
                                    }
                                    tracer.Trace("OLD: {0}", oldData);
                                    string updatedData = "";
                                    foreach (var singleNewData in upsertedFromImportLog.Attributes)
                                    {
                                        updatedData += string.Format("{0}:{1}|", singleNewData.Key, singleNewData.Value);
                                    }
                                    tracer.Trace("NEW: {0}", updatedData);

                                    foreach (var updateAttribute in upsertedFromImportLog.Attributes)
                                    {
                                        if ((!oldRecord.Contains(updateAttribute.Key)  && updateAttribute.Value != null)
                                            || (oldRecord.Contains(updateAttribute.Key)  && oldRecord[updateAttribute.Key] == null )
                                            || ( updateAttribute.Value == null && oldRecord.Contains(updateAttribute.Key) && oldRecord[updateAttribute.Key] != null) 
                                            || (oldRecord.Contains(updateAttribute.Key) && !updateAttribute.Value.Equals(oldRecord[updateAttribute.Key])))
                                        {
                                            tracer.Trace("Trigger field {0}", updateAttribute.Key);
                                            verifiedUpdateNeeded = true;
                                            break;
                                        }
                                    }
                                    if (verifiedUpdateNeeded)
                                    {
                                        // US3752
                                        if (upsertedFromImportLog.LogicalName == "avtex_productlotshipment")
                                        {
                                            upsertedFromImportLog["avtex_crudsource"] = "Import";
                                        }
                                        // end US3752
                                        upsertedFromImportLog.Id = oldRecord.Id;
                                        service.Update(upsertedFromImportLog);
                                        executionLog.AppendLine(string.Format("{2} with id {0} updated. Source '{1}'", oldRecord.Id, parsedCSV[i].Substring(0, 50) + "...", upsertedFromImportLog.LogicalName));
                                        tracer.Trace("{2} with id {0} updated. Source '{1}'", oldRecord.Id, parsedCSV[i].Substring(0, 50) + "...", upsertedFromImportLog.LogicalName);
                                        // 2563
                                        if (DeactiveIfEdit)
                                        {
                                            // Deprecated request
                                            //SetStateRequest deactivateRequest = new SetStateRequest();
                                            //deactivateRequest.State = new OptionSetValue(1);
                                            //deactivateRequest.Status = new OptionSetValue(2);
                                            //deactivateRequest.EntityMoniker = upsertedFromImportLog.ToEntityReference();
                                            //service.Execute(deactivateRequest);
                                            //
                                            UpdateRequest deactivateRequest = new UpdateRequest();
                                            upsertedFromImportLog["statecode"] = new OptionSetValue(1);
                                            upsertedFromImportLog["statuscode"] = new OptionSetValue(2);
                                            deactivateRequest.Target = upsertedFromImportLog;
                                            service.Execute(deactivateRequest);
                                            executionLog.AppendLine("Record Deactivated");
                                            tracer.Trace("Record Deactivated");
                                            // reset
                                            DeactiveIfEdit = false;
                                        }
                                        //
                                    }
                                    else
                                    {
                                        tracer.Trace("{2} with id {0} untouched. Source '{1}'", oldRecord.Id, parsedCSV[i].Substring(0, 50) + "...", upsertedFromImportLog.LogicalName);
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }

        private void MapColumn(Entity upsertedImportLog, KeyValuePair<string, string> singleColumn, Entity dynamicHeader, List<Entity> fetchedMappings, RetrieveEntityResponse entityResponse, ITracingService tracer, string[] uniqueIdField, FilterExpression filterUniqueId, IOrganizationService service)
        {
            string targetColumnType = "";
            // Get column in Dynamics
            bool singleMapping = (singleColumn.Key.IndexOf("+") == -1); // No plus sign in source field
            var targetColumnRecord = fetchedMappings.Where(x => x.GetAttributeValue<string>("avtex_sourcecolumn") == singleColumn.Key).Select(x => x).FirstOrDefault();
            if (targetColumnRecord != null || !singleMapping)
            {
                if (targetColumnRecord != null)
                {

                    if (targetColumnRecord.Contains("avtex_targetcolumn") && targetColumnRecord.GetAttributeValue<string>("avtex_targetcolumn") != "")
                    {
                        targetColumnType = entityResponse.EntityMetadata.Attributes.Where(x => x.LogicalName == targetColumnRecord.GetAttributeValue<string>("avtex_targetcolumn")).Select(x => x.AttributeType.Value.ToString().ToLower()).FirstOrDefault();
                        tracer.Trace("Mapping {0} onto {1} Type: {2}", singleColumn.Key, targetColumnRecord.GetAttributeValue<string>("avtex_targetcolumn"), targetColumnType);
                    }
                    else
                    {
                        tracer.Trace("No primary mapping for {0} proceeding to lookup mapping.", singleColumn.Key);
                    }
                }
                if (singleMapping)
                {
                    if (!string.IsNullOrEmpty(singleColumn.Value))
                    {
                        tracer.Trace("received value not null: {0} Type: {1}", singleColumn.Value, targetColumnType);
                        switch (targetColumnType)
                        {
                            case "":
                                tracer.Trace("No target column to map but value '{0}' used in filter", singleColumn.Value);
                                break;
                            case "boolean":
                                if (singleColumn.Value.ToLower() == "yes" || singleColumn.Value.ToLower() == "y" || singleColumn.Value.ToLower() == "true" || singleColumn.Value.ToLower() == "1")
                                {
                                    upsertedImportLog[targetColumnRecord.GetAttributeValue<string>("avtex_targetcolumn")] = true;
                                }
                                else
                                {
                                    upsertedImportLog[targetColumnRecord.GetAttributeValue<string>("avtex_targetcolumn")] = true;
                                }
                                break;
                            case "integer":
                                upsertedImportLog[targetColumnRecord.GetAttributeValue<string>("avtex_targetcolumn")] = Convert.ToInt32(singleColumn.Value);
                                break;
                            case "bigint":
                                upsertedImportLog[targetColumnRecord.GetAttributeValue<string>("avtex_targetcolumn")] = Convert.ToSingle(singleColumn.Value);
                                break;
                            case "double":
                                upsertedImportLog[targetColumnRecord.GetAttributeValue<string>("avtex_targetcolumn")] = Convert.ToDouble(singleColumn.Value);
                                break;
                            case "money":
                                decimal decimalValue = 0;
                                if (decimal.TryParse(singleColumn.Value, out decimalValue))
                                {
                                    upsertedImportLog[targetColumnRecord.GetAttributeValue<string>("avtex_targetcolumn")] = new Money(decimalValue);
                                }
                                break;
                            case "decimal":
                                upsertedImportLog[targetColumnRecord.GetAttributeValue<string>("avtex_targetcolumn")] = Convert.ToDecimal(singleColumn.Value);
                                break;
                            case "datetime":
                                DateTime datetimeValue;
                                if (DateTime.TryParse(singleColumn.Value, out datetimeValue))
                                {
                                    upsertedImportLog[targetColumnRecord.GetAttributeValue<string>("avtex_targetcolumn")] = datetimeValue;
                                }
                                break;
                            case "picklist":
                                // assumption: that we get the label (not the value)
                                var optionsetValue = GetOptionSetValueValue(dynamicHeader.GetAttributeValue<string>("avtex_entityname"), targetColumnRecord.GetAttributeValue<string>("avtex_targetcolumn"), singleColumn.Value, service);
                                upsertedImportLog[targetColumnRecord.GetAttributeValue<string>("avtex_targetcolumn")] = new OptionSetValue() { Value = optionsetValue };
                                break;
                            case "lookup":
                                tracer.Trace("Crash & Burn: We're not supposed to receive lookup fields in import");
                                break;
                            case "string":
                            case "memo":
                                upsertedImportLog[targetColumnRecord.GetAttributeValue<string>("avtex_targetcolumn")] = singleColumn.Value;
                                break;
                            case "state":
                                if (singleColumn.Value.ToString().ToLower() == "inactive")
                                {
                                    DeactiveIfEdit = true;
                                }
                                break;
                        }


                        // Additional mapping
                        Linker linkerObject = new Linker();
                        Entity linkedRecord = new Entity();
                        if (targetColumnRecord.Contains("avtex_targetlookupcolumn") && targetColumnRecord.GetAttributeValue<string>("avtex_targetlookupcolumn") != "")
                        {
                            tracer.Trace("Additional Single (lookup) Mapping");
                            using (var ms = new MemoryStream(Encoding.Unicode.GetBytes(targetColumnRecord.GetAttributeValue<string>("avtex_targetlookupcolumn"))))
                            {
                                DataContractJsonSerializer linkerRecord = new DataContractJsonSerializer(typeof(Linker));
                                linkerObject = (Linker)linkerRecord.ReadObject(ms);
                                tracer.Trace("deserialized single mapping OK");
                                FilterExpression filterLinker = new FilterExpression();
                                //NOT All entities have this-->   filterLinker.AddCondition("statecode", ConditionOperator.Equal, 0);
                                if (targetColumnType != "")
                                {
                                    tracer.Trace("Just confirming type : {0}", targetColumnType);
                                    if (upsertedImportLog.Contains(targetColumnRecord.GetAttributeValue<string>("avtex_targetcolumn")))
                                    {
                                        filterLinker.AddCondition(linkerObject.LookupLinkColumn, ConditionOperator.Equal, upsertedImportLog[targetColumnRecord.GetAttributeValue<string>("avtex_targetcolumn")]);
                                    }
                                    else
                                    {
                                        if (!String.IsNullOrEmpty(singleColumn.Value))
                                        {
                                            tracer.Trace("upsertedImportLog didn't map {0} - Using raw string value: {1}", targetColumnRecord.GetAttributeValue<string>("avtex_targetcolumn"), singleColumn.Value);
                                            filterLinker.AddCondition(linkerObject.LookupLinkColumn, ConditionOperator.Equal, singleColumn.Value);
                                        }
                                    }
                                }
                                else
                                {
                                    tracer.Trace("Special mapping. Adding to filter {0} : {1}", linkerObject.LookupLinkColumn, singleColumn.Value);
                                    filterLinker.AddCondition(linkerObject.LookupLinkColumn, ConditionOperator.Equal, singleColumn.Value);
                                }
                                string[] columns = new string[0];
                                bool oneColumn = true;
                                if (linkerObject.LookupFetchColumn.IndexOf(",") == -1)
                                {
                                    linkedRecord = FetchMultipleRecords(linkerObject.LookupEntity, filterLinker, new ColumnSet(new string[] { linkerObject.LookupFetchColumn }), service).FirstOrDefault();
                                }
                                else
                                {
                                    columns = linkerObject.LookupFetchColumn.Split(',');
                                    linkedRecord = FetchMultipleRecords(linkerObject.LookupEntity, filterLinker, new ColumnSet(columns), service).FirstOrDefault();
                                    oneColumn = false;
                                }

                                if (linkedRecord != null)
                                {
                                    tracer.Trace("Related entity {0} fetched data", linkerObject.LookupEntity);
                                    if (oneColumn)
                                    {
                                        tracer.Trace("additional mapping found");
                                        var synchedColumnType = entityResponse.EntityMetadata.Attributes.Where(x => x.LogicalName == linkerObject.SourceSyncColumn).Select(x => x.AttributeType.Value.ToString().ToLower()).FirstOrDefault();
                                        tracer.Trace("additional mapping type: {0}", synchedColumnType);
                                        if (synchedColumnType != "lookup")
                                        {
                                            upsertedImportLog[linkerObject.SourceSyncColumn] = linkedRecord[linkerObject.LookupFetchColumn];
                                        }
                                        else
                                        {
                                            upsertedImportLog[linkerObject.SourceSyncColumn] = new EntityReference() { LogicalName = linkerObject.LookupEntity, Id = (Guid)linkedRecord[linkerObject.LookupFetchColumn] };
                                        }
                                        tracer.Trace("{0} mapped with {1}", linkerObject.SourceSyncColumn, linkerObject.LookupFetchColumn);
                                    }
                                    else
                                    {
                                        if (linkerObject.SourceSyncColumn.IndexOf(",") == -1)
                                        {
                                            // case composite - ASSUMPTION: All fields converted to string, no complex data types
                                            string compositeValue = "";
                                            foreach (var singleValue in columns)
                                            {
                                                if (linkedRecord.Contains(singleValue))
                                                {
                                                    tracer.Trace("special mapping, currently processing: {0}", singleValue);
                                                    compositeValue = compositeValue + linkedRecord[singleValue].ToString() + " ";
                                                }
                                            }
                                            upsertedImportLog[linkerObject.SourceSyncColumn] = compositeValue;
                                            tracer.Trace("Final composite value: {0}", compositeValue);
                                        }
                                        else
                                        {
                                            tracer.Trace("UNSUPPORTED - Multiple source and Multiple target");
                                        }
                                    }
                                }
                                else
                                {
                                    tracer.Trace("Related entity didn't find any matches for {0}", singleColumn.Value);
                                }
                            }
                        }
                        // Populate uniqueId Filter
                        if (uniqueIdField.Length > 0 && !string.IsNullOrEmpty(singleColumn.Key))
                        {
                            tracer.Trace("Populating uniqueId filter - Key: {0} Value: {1}", singleColumn.Key, singleColumn.Value);
                            tracer.Trace("uniqueIdField={0}", uniqueIdField);
                            if (Array.IndexOf(uniqueIdField, singleColumn.Key) >= 0)
                            {
                                if (targetColumnRecord.Contains("avtex_targetcolumn") && !string.IsNullOrEmpty(targetColumnRecord.GetAttributeValue<string>("avtex_targetcolumn")) && upsertedImportLog.Contains(targetColumnRecord.GetAttributeValue<string>("avtex_targetcolumn")))
                                {
                                    tracer.Trace("Added to filter: {0}:{1}", targetColumnRecord.GetAttributeValue<string>("avtex_targetcolumn"), singleColumn.Value);
                                    filterUniqueId.AddCondition(targetColumnRecord.GetAttributeValue<string>("avtex_targetcolumn"), ConditionOperator.Equal, upsertedImportLog[targetColumnRecord.GetAttributeValue<string>("avtex_targetcolumn")]);
                                }
                                else
                                {
                                    // #1611
                                    // Mapping without target column and a linker object means that a lookup field has been mapped
                                    // Therefore, we need to add the condition to the filter
                                    if (!string.IsNullOrEmpty(linkerObject.LookupEntity))
                                    {
                                        tracer.Trace("lookup filter added to condition: {0} - {1}", linkerObject.SourceSyncColumn,((EntityReference)upsertedImportLog[linkerObject.SourceSyncColumn]).Id);
                                        filterUniqueId.AddCondition(linkerObject.SourceSyncColumn, ConditionOperator.Equal, ((EntityReference)upsertedImportLog[linkerObject.SourceSyncColumn]).Id);
										
                                    }
                                    
                                }
                            }
                        }
                    }
                    else
                    {
                        // Assumption: That CSV files provide incremental content.

                        if (targetColumnRecord.Contains("avtex_targetcolumn") && targetColumnRecord.GetAttributeValue<string>("avtex_targetcolumn") != "")
                        {
                            // Exclude DepotId since there's no valid case where it would ever be deleted
                            if (targetColumnRecord.GetAttributeValue<string>("avtex_targetcolumn") != "avtex_depotid")
                            {
                                tracer.Trace("Clearing column {0}", targetColumnRecord.GetAttributeValue<string>("avtex_targetcolumn"));
                                upsertedImportLog[targetColumnRecord.GetAttributeValue<string>("avtex_targetcolumn")] = null;
                            }
                        }
                    }
                }
                else
                {
                    // Composite mapping
                    if (targetColumnRecord.Contains("avtex_targetlookupcolumn") && targetColumnRecord.GetAttributeValue<string>("avtex_targetlookupcolumn") != "")
                    {
                        tracer.Trace("Additional Composite Mapping");
                        using (var ms = new MemoryStream(Encoding.Unicode.GetBytes(targetColumnRecord.GetAttributeValue<string>("avtex_targetlookupcolumn"))))
                        {
                            DataContractJsonSerializer linkerRecord = new DataContractJsonSerializer(typeof(Linker));
                            Linker linkerObject = (Linker)linkerRecord.ReadObject(ms);
                            tracer.Trace("deserialized composite mapping OK");
                            if (linkerObject.LookupFetchColumn.IndexOf(",") != -1)
                            {
                                var searchCompositeArray = linkerObject.LookupFetchColumn.Split(',');
                                string searchCompositeValue = "";
                                foreach (var singleMember in searchCompositeArray)
                                {
                                    if (upsertedImportLog.Contains(singleMember))
                                    {
                                        searchCompositeValue += Convert.ToString(upsertedImportLog[singleMember]);
                                    }
                                }
                                // In case the fetcgh columns are not mapped we should've received the actual search value in the KeyValuePair
                                if (string.IsNullOrEmpty(searchCompositeValue))
                                {
                                    searchCompositeValue = singleColumn.Value;
                                }

                                if (!string.IsNullOrEmpty(searchCompositeValue))
                                {
                                    //FilterExpression filterLinker = new FilterExpression();
                                    //filterLinker.AddCondition(linkerObject.LookupLinkColumn, ConditionOperator.Equal, searchCompositeValue);
                                    //var linkedRecord = FetchMultipleRecords(linkerObject.LookupEntity, filterLinker, new ColumnSet(false), service).FirstOrDefault();
                                    //if (linkedRecord != null)
                                    //{
                                        tracer.Trace("Ready for composite mapping: {0}", searchCompositeValue);
                                        upsertedImportLog[linkerObject.SourceSyncColumn] = searchCompositeValue;
                                    //}
                                }
                            }
                        }
                    }
                }
            }
        }
        #region Helpers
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

        public List<Entity> FetchMultipleRecords(string entityName, FilterExpression filter, ColumnSet columnset, string sort, OrderType sortType, IOrganizationService crmService)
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
                query.AddOrder(sort, sortType);
                retrieveRequest.Query = query;
                RetrieveMultipleResponse retrieveResponse = (RetrieveMultipleResponse)crmService.Execute(retrieveRequest);
                fetchedRecords = retrieveResponse.EntityCollection.Entities.ToList();
            }
            return fetchedRecords;
        }

        public Dictionary<string, string> ProcessLine(string input, string[] header)
        {
            Dictionary<string, string> parsed = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(input))
            {
                var columns = input.Split(',');
                List<string> correctedColumns = new List<string>();
                int counter = 0;
                string concatenated = "";
                bool openQuote = false;
                foreach (var single in columns)
                {
                    if (string.IsNullOrEmpty(single) || single.IndexOf('"') == -1)
                    {
                        if (!openQuote)
                        {
                            if (!string.IsNullOrEmpty(concatenated))
                            {
                                // flush concatenated
                                correctedColumns.Add(concatenated.Substring(0, concatenated.Length - 1));
                            }
                            correctedColumns.Add(single);
                            concatenated = "";
                        }
                        else
                        {
                            concatenated += PrepareConcatenated(single) + ",";
                        }
                    }
                    else
                    {
                        if (single.IndexOf('"') != -1)
                        {
                            openQuote = true;
                            concatenated += PrepareConcatenated(single) + ",";
                            if (Convert.ToChar(single.Substring(single.Length - 1)) == '"')
                            {
                                // flush concatenated
                                correctedColumns.Add(concatenated.Substring(0, concatenated.Length - 1));
                                concatenated = "";
                                openQuote = false;
                            }

                        }
                    }
                }
                // Verify if content matches header

                if (correctedColumns.Count == header.Length)
                {
                    foreach (var corrected in correctedColumns)
                    {
                        parsed.Add(header[counter], corrected);
                        counter++;
                    }
                }
                else
                {
                    parsed.Add("ERROR", string.Format("Line '{0}' could not be processed", input));
                }
            }
            return parsed;
        }

        public string PrepareConcatenated(string value)
        {
            string formatted = "";
            if (!string.IsNullOrEmpty(value))
            {
                if (Convert.ToChar(value.Substring(0, 1)) != '"' && Convert.ToChar(value.Substring(value.Length - 1)) != '"')
                {
                    formatted = value;
                }
                if (Convert.ToChar(value.Substring(0, 1)) == '"' && Convert.ToChar(value.Substring(value.Length - 1)) != '"')
                {
                    formatted = value.Substring(1);
                }
                if (Convert.ToChar(value.Substring(0, 1)) != '"' && Convert.ToChar(value.Substring(value.Length - 1)) == '"')
                {
                    formatted = value.Substring(0, value.Length - 1);
                }
                if (Convert.ToChar(value.Substring(0, 1)) == '"' && Convert.ToChar(value.Substring(value.Length - 1)) == '"')
                {
                    formatted = value.Substring(1, value.Length - 2);
                }
            }
            return formatted;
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

        public class Linker
        {
            public string LookupEntity { get; set; }
            public string LookupLinkColumn { get; set; }
            public string LookupFetchColumn { get; set; }
            public string SourceSyncColumn { get; set; }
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