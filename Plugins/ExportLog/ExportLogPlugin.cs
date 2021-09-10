using Microsoft.Crm.Sdk.Messages;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Runtime.Serialization.Json;

namespace ExportLog
{
    public class ExportLogPlugin : IPlugin
    {
        public Dictionary<string, RetrieveEntityResponse> attributeEntityMetadata = new Dictionary<string, RetrieveEntityResponse>();
        public Dictionary<string, RetrieveEntityResponse> relationshipEntityMetadata = new Dictionary<string, RetrieveEntityResponse>();
        public List<AdHocNaming> passedOptionalNaming = new List<AdHocNaming>();
        #region Secure/Unsecure Configuration Setup
        private string _secureConfig = null;
        private string _unsecureConfig = null;

        public ExportLogPlugin(string unsecureConfig, string secureConfig)
        {
            _secureConfig = secureConfig;
            _unsecureConfig = unsecureConfig;
        }
        #endregion

        #region properties

        public static string pagingCookie { get; set; }

        #endregion
        /// <summary>
        /// Generic export
        /// Entity: ExportLog  (avtex_exportlog)
        /// Trigger: Comma separated string on column avtex_filename:
        /// Column 1 - "automated" (this is the actual trigger, so it's fixed and should be there all the time)
        /// Column 2 - Report name as it should show in filename, email subject, etc. Accepted values: "Lot Review Approval"
        /// Column 3 - Full name of email target. Won't send an email if empty (Assumption: Target will be a licensed user in Dynamics)
        /// 
        /// </summary>
        /// <param name="serviceProvider"></param>
        public void Execute(IServiceProvider serviceProvider)
        {
            ITracingService tracer = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
            IPluginExecutionContext context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
            IOrganizationServiceFactory factory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            IOrganizationService service = factory.CreateOrganizationService(context.UserId);
            Entity entity = (Entity)context.InputParameters["Target"];
            try
            {
                
                tracer.Trace("ExportLog Started {0}", DateTime.Now);
                
                var viewName = "";
                if (entity.Contains("avtex_viewname") && entity.GetAttributeValue<string>("avtex_viewname") != "")
                {
                    viewName = entity.GetAttributeValue<string>("avtex_viewname");
                }
                //
                if (context.Stage == (int)PluginStages.PreOperation && (context.MessageName == "Create"))
                {
                    if (entity.Contains("avtex_filename") && entity.GetAttributeValue<string>("avtex_filename").Substring(0, 9) == "automated")
                    {
                        //Parse trigger
                        var trigger = entity.GetAttributeValue<string>("avtex_filename").Split(',');
                        string reportName = "";
                        if (trigger.Length > 1)
                        {
                            reportName = trigger[1];
                        }
                        //
                        var targetEntity = "";
                       
                        var userName = "";
                        if (trigger.Length >= 3)
                        {
                            userName = trigger[2];
                        }
                        switch (reportName)
                        {
                            case "Lot Review Approval":
                                targetEntity = "avtex_productlotreview";
                                viewName = "Lot Review Export-BARDA BRAIN";
                                break;

                        }

                        tracer.Trace("Manual Launch");
                        entity["avtex_filename"] = string.Format("{0}_Manual_{1}.csv", reportName, DateTime.Now.ToString("yyyyMMdd"));
                        // Backward compatibility
                        GenerateCSV(viewName, targetEntity, entity, userName, Guid.Empty, new EntityReference("account"), new EntityReference("account"), context.UserId, reportName, service, tracer);
                    }
                    if (entity.Contains("avtex_filename") && entity.Contains("avtex_entityname") && entity.Contains("avtex_userid") && entity["avtex_userid"] != null)
                    {
                        
                        // for single user
                        tracer.Trace("Launcher: For User");
                        GenerateCSV(viewName, entity.GetAttributeValue<string>("avtex_entityname"), entity, "", entity.GetAttributeValue<EntityReference>("avtex_userid").Id, new EntityReference("account"), new EntityReference("account"), context.UserId, entity.GetAttributeValue<string>("avtex_filename"), service, tracer);
                    }
                    if (entity.Contains("avtex_filename") && entity.Contains("avtex_entityname") && entity.Contains("avtex_accountid") && entity["avtex_accountid"] != null)
                    {
                        // for manufacturer
                        tracer.Trace("Launcher: For Manufacturer");
                        GenerateCSV(viewName, entity.GetAttributeValue<string>("avtex_entityname"), entity, "", Guid.Empty, entity.GetAttributeValue<EntityReference>("avtex_accountid"), new EntityReference("account"), context.UserId, entity.GetAttributeValue<string>("avtex_filename"), service, tracer);
                    }
                    // Export to BARDA
                    if (entity.Contains("avtex_filename") && entity.Contains("avtex_entityname") && entity.Contains("avtex_parentorganizationid") && entity["avtex_parentorganizationid"] != null)
                    {
                        // for manufacturer
                        tracer.Trace("Launcher: For BARDA");
                        GenerateCSV(viewName, entity.GetAttributeValue<string>("avtex_entityname"), entity, "", Guid.Empty, new EntityReference("account"), entity.GetAttributeValue<EntityReference>("avtex_parentorganizationid"), context.UserId, entity.GetAttributeValue<string>("avtex_filename"), service, tracer);
                    }

                }
            }
            catch (Exception e)
            {
                // Generate event log
                FilterExpression filterType = new FilterExpression();
                filterType.AddCondition("avtex_name", ConditionOperator.Equal, "System Health");
                var systemHealthId = FetchMultipleRecords("avtex_eventlogtype", filterType, new ColumnSet(false), service).FirstOrDefault();
                if (systemHealthId != null)
                {
                    tracer.Trace("===== Writing Event Log =====");
                    Entity newEventLog = new Entity("avtex_eventlog");
                    newEventLog.Attributes.Add("avtex_eventlogtypeid", new EntityReference() { Id = systemHealthId.Id, LogicalName = systemHealthId.LogicalName });
                    string messageIntro = "This is an automated message from the BARDA Dynamics 365 system to alert you that an export log record has failed. <br><br><span style='font-weight:bold;'>Dynamics Trace Log Message:</span>";
                    string failedFile = string.Format(" File Name: {0} -", entity.GetAttributeValue<string>("avtex_filename"));
                    newEventLog.Attributes.Add("avtex_message", string.Format("{0}{1}{2}", messageIntro, failedFile, e.Message));
                    newEventLog.Attributes.Add("avtex_name", string.Format("Export data Failed: {0}", DateTime.UtcNow));
                    newEventLog.Attributes.Add("avtex_filename", entity.GetAttributeValue<string>("avtex_filename"));
                    var newLogId = service.Create(newEventLog);
                    tracer.Trace("New event log {0}", newLogId);

                }
            }
        }

        #region helpers
        public void GenerateCSV(string viewName, string targetEntity, Entity entity, string userName, Guid targetUserId, EntityReference accountId, EntityReference parentAccountId, Guid sourceUserId, string reportName, IOrganizationService service, ITracingService tracer)
        {
            string passedFetchXml = "";
            string passedLayoutXml = "";
            
            if (entity.Contains("avtex_optionalnaming") && !string.IsNullOrEmpty(entity.GetAttributeValue<string>("avtex_optionalnaming")) )
            {
                using (var ms = new MemoryStream(Encoding.Unicode.GetBytes(entity.GetAttributeValue<string>("avtex_optionalnaming"))))
                {
                    DataContractJsonSerializer namingJSON = new DataContractJsonSerializer(typeof(List<AdHocNaming>));
                    List<AdHocNaming> namingList = (List<AdHocNaming>)namingJSON.ReadObject(ms);
                    foreach (var adHocName in namingList)
                    {
                        passedOptionalNaming.Add(adHocName);
                        tracer.Trace(string.Format("{0} - {1} - {2}", adHocName.EntityName, adHocName.AttributeName, adHocName.AdHocName));
                    }
                }
            }
            // - ExecuteMultipleRequest not recommended
            //ExecuteMultipleRequest timestampRequest = new ExecuteMultipleRequest();
            //timestampRequest.Settings = new ExecuteMultipleSettings() { ContinueOnError = true, ReturnResponses = true };
            //timestampRequest.Requests = new OrganizationRequestCollection();
            if (!string.IsNullOrEmpty(viewName))
            {
                // Fetch View
                FilterExpression filterQuery = new FilterExpression();
                filterQuery.AddCondition("name", ConditionOperator.Equal, viewName);
                filterQuery.AddCondition("returnedtypecode", ConditionOperator.Equal, targetEntity);
                filterQuery.AddCondition("statecode", ConditionOperator.Equal, 0);
                var lotExportView = FetchMultipleRecords("savedquery", filterQuery, new ColumnSet(new string[] { "fetchxml", "layoutxml" }), service).FirstOrDefault();
                if (lotExportView != null)
                {
                    tracer.Trace("View '{0}' found", viewName);
                    passedFetchXml = lotExportView.GetAttributeValue<string>("fetchxml");
                    passedLayoutXml = lotExportView.GetAttributeValue<string>("layoutxml");
                }
            }
            if (string.IsNullOrEmpty(viewName) && entity.Contains("avtex_fetchxml") && entity.GetAttributeValue<string>("avtex_fetchxml")!= "" && entity.Contains("avtex_layoutxml") && entity.GetAttributeValue<string>("avtex_layoutxml") != "")
            {
                tracer.Trace("Direct fetchhxml use");
                passedFetchXml = entity.GetAttributeValue<string>("avtex_fetchxml");
                passedLayoutXml = entity.GetAttributeValue<string>("avtex_layoutxml");
            }

            if (!string.IsNullOrEmpty(passedFetchXml))
            {
                tracer.Trace("fetchXml has data");
                //// Get metadata for current entity's attributes
                //RetrieveEntityRequest entityRequest = new RetrieveEntityRequest();
                //entityRequest.LogicalName = targetEntity;
                //entityRequest.EntityFilters = EntityFilters.Attributes;
                //entityRequest.RetrieveAsIfPublished = false;
                //RetrieveEntityResponse entityResponse = (RetrieveEntityResponse)service.Execute(entityRequest);
                // Fetch all records associated to view

                int currentPage = 1;
                pagingCookie = "";
                StringBuilder sbCsv = new StringBuilder();
                int records = 1;
                string[] attributeType = new string[0];
                // Build header
                XmlDocument layoutXml = new XmlDocument();
                layoutXml.LoadXml(passedLayoutXml);
                List<string> headerList = new List<string>();
                foreach (XmlNode singleNode in layoutXml.GetElementsByTagName("cell"))
                {
                    headerList.Add(singleNode.Attributes["name"].Value);
                    tracer.Trace("Cell name:{0}", singleNode.Attributes["name"].Value);
                }
                // Inject filter (account) if needed
                string correctedFetchXml = passedFetchXml;
                tracer.Trace("Original size : {0}", correctedFetchXml.Length);
                tracer.Trace("FetchXml {0}", correctedFetchXml);
                if (accountId.Id != Guid.Empty)
                {
                    tracer.Trace("Manufacturer processing");
                    // Look for N:1 to product
                    var productColumn = GetLookupColumnName("avtex_product", "account", service, tracer);
                    if (!string.IsNullOrEmpty(productColumn))
                    {
                        tracer.Trace("Done with GetLookupColumnName, column= {0}", productColumn);
                        if (correctedFetchXml.IndexOf(@"link-entity name=""avtex_product""") == -1)
                        {
                            correctedFetchXml = ComplexAppendAccount(correctedFetchXml, accountId, productColumn, true, targetEntity, entity, tracer);
                        }
                        else
                        {
                            correctedFetchXml = ComplexAppendAccount(correctedFetchXml, accountId, productColumn, false, targetEntity, entity, tracer);
                        }
                        tracer.Trace("After injection : {0}", correctedFetchXml.Length);
                        tracer.Trace(correctedFetchXml);
                    }
                    else
                    {
                        tracer.Trace("Exported entity missing lookup to avtex_product");
                    }


                    //// Scenario: Account belongs to entity being exported
                    //if (correctedFetchXml.IndexOf(@"link-entity name=""account""") == -1)
                    //{
                    //    tracer.Trace("Linked Entity NOT found");
                    //    var accountColumn = GetLookupColumnName(targetEntity, accountId.LogicalName, service, tracer);
                    //    tracer.Trace("Done with GetOrganizationColumnName, column= {0}", accountColumn);
                    //    correctedFetchXml = SimpleAppendAccount(correctedFetchXml, accountId, accountColumn, tracer);
                    //    tracer.Trace("After injection : {0}", correctedFetchXml.Length);
                    //    tracer.Trace(correctedFetchXml);
                    //}
                    //else
                    //{
                    //    // Scenario: Account belongs to a lookup (parent) of entity exported
                    //    tracer.Trace("Unsupported");

                    //}
                }

                while (true)
                {
                    string xml = CreateXml(correctedFetchXml, pagingCookie, currentPage, 1000);
                    // Excute the fetch query and get the xml result.
                    RetrieveMultipleRequest fetchRequest = new RetrieveMultipleRequest
                    {
                        Query = new FetchExpression(xml)
                    };
                    EntityCollection returnCollection = ((RetrieveMultipleResponse)service.Execute(fetchRequest)).EntityCollection;
                    var fetchedData = returnCollection.Entities;
                    tracer.Trace("Data fetched");
                    foreach (var currentRecord in fetchedData)
                    {
                        // Build header on 1st iteration
                        if (records == 1)
                        {
                            tracer.Trace("Building the header");
                            //var headerArray = currentRecord.Attributes.Select(x => x.Key).ToArray();
                            //var headerString = String.Join(",", headerArray);
                            // build header
                            string[] headers = new string[headerList.Count];
                            attributeType = new string[headerList.Count];
                            int headerCount = 0;
                            string typeName = "";
                            foreach (var singleAttribute in headerList)
                            {
                                var displayName = "";
                                if (singleAttribute.IndexOf(".") == -1)
                                {
                                    displayName = GetSingleAttributeLabel(targetEntity, singleAttribute, service, tracer);
                                    typeName = attributeEntityMetadata[targetEntity].EntityMetadata.Attributes.Where(x => x.LogicalName == singleAttribute).Select(x => x.AttributeType.Value.ToString().ToLower()).FirstOrDefault();
                                }
                                else
                                {
                                    // attribute from a lookup entity
                                    var decomposedAttribute = singleAttribute.Split('.');
                                    // assumption that format is alias.attribute
                                    var alias = decomposedAttribute[0];
                                    var foreignAttribute = decomposedAttribute[1];
                                    tracer.Trace("Getting foreign entity name");
                                    var foreignEntity = GetForeignEntity(correctedFetchXml, alias);
                                    tracer.Trace("Getting foreign column name- Entity {0}, attribute {1}", foreignEntity, foreignAttribute);
                                    displayName = GetSingleAttributeLabel(foreignEntity, foreignAttribute, service, tracer);
                                    typeName = attributeEntityMetadata[foreignEntity].EntityMetadata.Attributes.Where(x => x.LogicalName == foreignAttribute).Select(x => x.AttributeType.Value.ToString().ToLower()).FirstOrDefault();
                                }
                                headers[headerCount] = displayName;
                                attributeType[headerCount] = typeName;
                                tracer.Trace("Label: {0} Type: {1}", displayName, typeName);
                                // change to display name
                                headerCount++;
                            }
                            sbCsv.AppendLine(String.Join(",", headers));
                        }
                        // add contents to CSV
                        //var dataArray = currentRecord.Attributes.Select(x => x.Value.ToString()).ToArray();
                        List<string> dataArray = new List<string>();
                        var attributeCount = 0;
                        foreach (var singleAttribute in headerList)
                        {
                            tracer.Trace("Value for {0} Type: {1}", singleAttribute, attributeType[attributeCount]);
                            if (currentRecord.Contains(singleAttribute) && currentRecord[singleAttribute] != null)
                            {
                                if (singleAttribute.IndexOf(".") == -1)
                                {
                                    switch (attributeType[attributeCount])
                                    {
                                        case "datetime":
                                            dataArray.Add(((DateTime)currentRecord[singleAttribute]).ToString("yyyy/MM/dd").Substring(0,10));
                                            break;
                                        case "picklist":
                                            var picklistLabel = GetOptionSetValueLabel(targetEntity, singleAttribute, ((OptionSetValue)currentRecord[singleAttribute]).Value, service);
                                            dataArray.Add(picklistLabel);
                                            break;
                                        case "lookup":
                                            dataArray.Add(currentRecord.GetAttributeValue<EntityReference>(singleAttribute).Id.ToString());
                                            break;
                                        default:
                                            dataArray.Add(EncodeStringForCSV(currentRecord[singleAttribute].ToString()));
                                            break;
                                    }
                                }
                                else
                                {
                                    switch (attributeType[attributeCount])
                                    {
                                        case "datetime":
                                            dataArray.Add(((DateTime)((AliasedValue)currentRecord[singleAttribute]).Value).ToString("yyyy/MM/dd").Substring(0, 10));
                                            break;
                                        case "picklist":
                                            var picklistLabel = GetOptionSetValueLabel(targetEntity, singleAttribute, ((OptionSetValue)((AliasedValue)currentRecord[singleAttribute]).Value).Value, service);
                                            dataArray.Add(picklistLabel);
                                            break;
                                        case "lookup":
                                            dataArray.Add(((EntityReference)((AliasedValue)currentRecord[singleAttribute]).Value).Id.ToString());
                                            break;
                                        default:
                                            dataArray.Add(EncodeStringForCSV(((AliasedValue)currentRecord[singleAttribute]).Value.ToString()));
                                            break;
                                    }
                                }
                            }
                            else
                            {
                                dataArray.Add("");
                            }
                            attributeCount++;
                        }
                        var data = String.Join(",", dataArray);
                        //tracer.Trace("Content: {0}", data);
                        sbCsv.AppendLine(data);
                        records++;
                        // Save timestamp if available
                        if (entity.Contains("avtex_exporttimestampfield"))
                        {
                            Entity updatedExportSource = new Entity(currentRecord.LogicalName);
                            updatedExportSource[entity.GetAttributeValue<string>("avtex_exporttimestampfield")] = DateTime.Now.ToUniversalTime();
                            updatedExportSource.Id = currentRecord.Id;
                            UpdateRequest exportSourceRequest = new UpdateRequest();
                            exportSourceRequest.Target = updatedExportSource;
                            //timestampRequest.Requests.Add(exportSourceRequest); - ExecuteMultipleRequest not recommended
                            service.Execute(exportSourceRequest);
                        }
                        //
                    }
                    if (returnCollection.MoreRecords)
                    {
                        // Increment the page number to retrieve the next page.
                        currentPage++;
                        pagingCookie = returnCollection.PagingCookie;// missing in MSFT code
                    }
                    else
                    {
                        // If no more records in the result nodes, exit the loop.
                        break;
                    }

                }
                entity["avtex_body"] = sbCsv.ToString();
                // Email generation - DEPRECATED FOR ACCOUNTS (Note: The routine does workonly that we are using Box now)
                List<Entity> sourceList = new List<Entity>();
                List<Entity> destinationList = new List<Entity>();
                if (!string.IsNullOrEmpty(userName) && sbCsv.ToString().Length > 0)
                {
                    // get target ID

                    FilterExpression filterUser = new FilterExpression();
                    filterUser.AddCondition("fullname", ConditionOperator.Equal, userName);
                    var targetUser = FetchMultipleRecords("systemuser", filterUser, new ColumnSet(false), service).FirstOrDefault();
                    if (targetUser != null)
                    {
                        GenerateEmail(destinationList, sourceList, reportName, targetUser, sourceUserId, entity, sbCsv, service, tracer);

                    }
                }
                if (string.IsNullOrEmpty(userName) && sbCsv.ToString().Length > 0 && targetUserId != Guid.Empty)
                {
                    var targetUser = new Entity() { LogicalName = "systemuser", Id = targetUserId };
                    GenerateEmail(destinationList, sourceList, reportName, targetUser, sourceUserId, entity, sbCsv, service, tracer);
                }
                //if (string.IsNullOrEmpty(userName) && sbCsv.ToString().Length > 0 && targetUserId == Guid.Empty && accountId.Id != Guid.Empty)
                //{
                //    var targetUser = new Entity() { LogicalName = accountId.LogicalName, Id = accountId.Id };
                //    GenerateEmail(destinationList, sourceList, reportName, targetUser, sourceUserId, entity, sbCsv, service, tracer);
                //}


                // Cleanup
                if (sbCsv.ToString().Length <= 0)
                {
                    DeleteEmptyRecord(entity, service);
                }
                
            }
        }

        public string GetForeignEntity(string correctedFetchXml, string alias)
        {
            string foreignEntity = "";
            StringReader stringReader = new StringReader(correctedFetchXml);
            XmlTextReader reader = new XmlTextReader(stringReader);

            // Load document
            XmlDocument doc = new XmlDocument();
            doc.Load(reader);
            var linkArray = doc.GetElementsByTagName("link-entity");


            foreach(XmlNode singleElement in linkArray)
            {
                foreach (XmlAttribute nameAttribute in singleElement.Attributes)
                {
                    if (nameAttribute.Name == "alias" && nameAttribute.Value == alias)
                    {
                        foreach(XmlAttribute valueAttribute in singleElement.Attributes)
                        {
                            if (valueAttribute.Name == "name")
                            {
                                foreignEntity = valueAttribute.Value;
                            }
                        }
                        break;
                    }

                }
            }
            return foreignEntity;
        }

        public void DeleteEmptyRecord(Entity entity, IOrganizationService service)
        {
            // Create bulkdelete job
            FilterExpression filterScheduler = new FilterExpression();
            string keyField = string.Format("{0}id", entity.LogicalName);
            filterScheduler.AddCondition(keyField, ConditionOperator.Equal, entity.Id);

            QueryExpression query = new QueryExpression
            {
                EntityName = entity.LogicalName,
                ColumnSet = new ColumnSet(false),
                Criteria = filterScheduler,
                NoLock = true
            };
            BulkDeleteRequest request = new BulkDeleteRequest()
            {
                JobName = "Cleanup Empty ExportLog",
                QuerySet = new[] { query },
                StartDateTime = DateTime.UtcNow.AddMinutes(3),
                SendEmailNotification = false,
                ToRecipients = new Guid[] { },
                CCRecipients = new Guid[] { },
                RecurrencePattern = String.Empty
            };
            service.Execute(request);
        }

        public void GenerateEmail(List<Entity> destinationList, List<Entity> sourceList, string reportName, Entity targetUser, Guid sourceUserId, Entity entity, StringBuilder sbCsv, IOrganizationService service, ITracingService tracer)
        {
            Entity newEmail = new Entity("email");
            var destinationParty = new Entity("activityparty");
            destinationParty.Attributes.Add("partyid", new EntityReference() { LogicalName = targetUser.LogicalName, Id = targetUser.Id });
            destinationList.Add(destinationParty);
            var sourceParty = new Entity("activityparty");
            sourceParty.Attributes.Add("partyid", new EntityReference() { LogicalName = "systemuser", Id = sourceUserId });
            sourceList.Add(destinationParty);
            newEmail["from"] = sourceList.ToArray();
            newEmail["to"] = destinationList.ToArray();
            //newEmail["regardingobjectid"] = new EntityReference() { LogicalName = context.PrimaryEntityName, Id = context.PrimaryEntityId };
            newEmail["subject"] = string.Format("{0} - {1}", reportName, DateTime.Now.ToString("yyyyMMdd"));
            newEmail["description"] = "Please find your report in the attached file";
            var newEmailId = service.Create(newEmail);
            tracer.Trace("Email created");
            // Create attachment 
            Entity newAttachment = new Entity("activitymimeattachment");
            newAttachment["activitysubject"] = entity["avtex_filename"];
            newAttachment["objectid"] = new EntityReference() { LogicalName = "email", Id = newEmailId };
            newAttachment["objecttypecode"] = 4202;
            newAttachment["mimetype"] = "application/vnd.ms-excel";
            newAttachment["filename"] = entity["avtex_filename"];
            newAttachment["filesize"] = sbCsv.ToString().Length;
            newAttachment["body"] = Convert.ToBase64String(Encoding.ASCII.GetBytes(sbCsv.ToString()));
            service.Create(newAttachment);
            tracer.Trace("Attachment created");
        }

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

        public string ComplexAppendAccount(string xml, EntityReference accountId, string ColumnName, bool addParentLink, string targetEntity, Entity entity, ITracingService tracer)
        {
            StringReader stringReader = new StringReader(xml);
            XmlTextReader reader = new XmlTextReader(stringReader);

            // Load document
            XmlDocument doc = new XmlDocument();
            doc.Load(reader);
            XmlAttributeCollection attributes = doc.DocumentElement.Attributes;
            XmlNode newCondition = doc.CreateNode(XmlNodeType.Element, "condition", null);
            XmlAttribute newAttribute = doc.CreateAttribute("attribute");
            newAttribute.Value = ColumnName;
            XmlAttribute newOperator = doc.CreateAttribute("operator");
            newOperator.Value = "eq";
            XmlAttribute newUitype = doc.CreateAttribute("uitype");
            newUitype.Value = accountId.LogicalName;
            XmlAttribute newValue = doc.CreateAttribute("value");
            newValue.Value = "{" + accountId.Id.ToString() + "}";

            newCondition.Attributes.Append(newAttribute);
            newCondition.Attributes.Append(newOperator);
            newCondition.Attributes.Append(newUitype);
            newCondition.Attributes.Append(newValue);
            XmlNode filterNode = doc.CreateNode(XmlNodeType.Element, "filter", null);
            filterNode.AppendChild(newCondition);
            if(!addParentLink)
            {
                XmlNodeList linkArray = doc.GetElementsByTagName("link-entity");
                foreach(XmlNode singleLink in linkArray)
                {
                    XmlAttributeCollection linkAttributes = singleLink.Attributes;
                    foreach(XmlAttribute singleLinkAttribute in linkAttributes)
                    {
                        if (singleLinkAttribute.Name == "name" && singleLinkAttribute.Value == "avtex_product")
                        {
                            bool linkTypeFound = false;
                            foreach(XmlAttribute typeAttribute in linkAttributes)
                            {
                                if(typeAttribute.Name == "link-type")
                                {
                                    // make it inner
                                    typeAttribute.Value = "inner";
                                    linkTypeFound = true;
                                    break;
                                }
                            }
                            if (!linkTypeFound)
                            {
                                XmlAttribute linkType = doc.CreateAttribute("link-type");
                                linkType.Value = "inner";
                                singleLink.Attributes.Append(linkType);
                            }
                            singleLink.AppendChild(filterNode);

                            break;
                        }
                    }
                }
            }
            else
            {
                XmlNode newLink = doc.CreateNode(XmlNodeType.Element, "link-entity", null);
                XmlAttribute linkType = doc.CreateAttribute("link-type");
                linkType.Value = "inner";
                newLink.Attributes.Append(linkType);
                XmlAttribute linkName = doc.CreateAttribute("name");
                linkName.Value = "avtex_product";
                newLink.Attributes.Append(linkName);
                XmlAttribute linkFrom = doc.CreateAttribute("from");
                linkFrom.Value = "avtex_productid";
                newLink.Attributes.Append(linkFrom);
                XmlAttribute linkTo = doc.CreateAttribute("to");
                linkTo.Value = "avtex_product";
                newLink.Attributes.Append(linkTo);
            
                newLink.AppendChild(filterNode);
                XmlNodeList entityArray = doc.GetElementsByTagName("entity");
                // Assumption that it always find one
                entityArray[0].AppendChild(newLink);
            }
            // Check if execution shouls be batch or for 1 record
            if (entity.Contains("avtex_filterindividualid"))
            {
                XmlNodeList entityTag = doc.GetElementsByTagName("entity");
                // Assume that it's always there
                bool conditionAdded = false;
                XmlNode newConditionSingleExport = doc.CreateNode(XmlNodeType.Element, "condition", null);
                XmlAttribute columnName = doc.CreateAttribute("attribute");
                columnName.Value = targetEntity + "id";
                XmlAttribute colOperator = doc.CreateAttribute("operator");
                colOperator.Value = "eq";
                XmlAttribute colValue = doc.CreateAttribute("value");
                colValue.Value = "{" + entity.GetAttributeValue<string>("avtex_filterindividualid") + "}";
                newConditionSingleExport.Attributes.Append(columnName);
                newConditionSingleExport.Attributes.Append(colOperator);
                newConditionSingleExport.Attributes.Append(colValue);

                foreach (XmlNode simpleNode in entityTag[0].ChildNodes)
                {
                    if (simpleNode.Name == "filter")
                    {
                      
                        simpleNode.AppendChild(newConditionSingleExport);
                        conditionAdded = true;
                        break;
                    }
                }
                if (!conditionAdded)
                {
                    XmlNode newFilter = doc.CreateNode(XmlNodeType.Element, "filter", null);
                    XmlAttribute newFilterType = doc.CreateAttribute("type");
                    newFilterType.Value = "and";
                    newFilter.AppendChild(newConditionSingleExport);
                    entityTag[0].AppendChild(newFilter);
                }
            }
            //
            StringBuilder sb = new StringBuilder(1024);
            StringWriter stringWriter = new StringWriter(sb);

            XmlTextWriter writer = new XmlTextWriter(stringWriter);
            doc.WriteTo(writer);
            writer.Close();

            return sb.ToString();
        }

        public string EncodeStringForCSV(string input)
        {
            string encoded = "";
            if (!string.IsNullOrEmpty(input))
            {
                encoded = input;
                encoded = encoded.Replace("\r", "");
                encoded = encoded.Replace("\n", "");
                if (encoded.IndexOf(",")!=-1)
                {
                    encoded = "\""+encoded+"\"";
                }
            }

            return encoded;
        }

        public string SimpleAppendAccount(string xml, EntityReference accountId, string ColumnName, ITracingService tracer)
        {
            StringReader stringReader = new StringReader(xml);
            XmlTextReader reader = new XmlTextReader(stringReader);

            // Load document
            XmlDocument doc = new XmlDocument();
            doc.Load(reader);
            XmlAttributeCollection attributes = doc.DocumentElement.Attributes;
            XmlNode newFilter = doc.CreateNode(XmlNodeType.Element, "condition", null);
            XmlAttribute newAttribute = doc.CreateAttribute("attribute");
            newAttribute.Value = ColumnName;
            XmlAttribute newOperator = doc.CreateAttribute("operator");
            newOperator.Value = "eq";
            XmlAttribute newUitype = doc.CreateAttribute("uitype");
            newUitype.Value = accountId.LogicalName;
            XmlAttribute newValue = doc.CreateAttribute("value");
            newValue.Value = "{" + accountId.Id.ToString() + "}";

            newFilter.Attributes.Append(newAttribute);
            newFilter.Attributes.Append(newOperator);
            newFilter.Attributes.Append(newUitype);
            newFilter.Attributes.Append(newValue);
            XmlNode filterNode = doc.CreateNode(XmlNodeType.Element, "filter", null);
            bool filterFound = false;

            var filterArray = doc.GetElementsByTagName("filter");


            for (var i = 0; i < filterArray.Count; i++)
            {
                if (filterArray[i].Name == "filter")
                {
                    filterNode = filterArray[i];
                    filterFound = true;
                    break;
                }
            }

            if (!filterFound)
            {
                tracer.Trace("Crash and Burn, need to create filter under entity");
                return "";
            }
            filterNode.AppendChild(newFilter);

            StringBuilder sb = new StringBuilder(1024);
            StringWriter stringWriter = new StringWriter(sb);

            XmlTextWriter writer = new XmlTextWriter(stringWriter);
            doc.WriteTo(writer);
            writer.Close();

            return sb.ToString();
        }

        public static string CreateXml(string xml, string cookie, int page, int count)
        {
            StringReader stringReader = new StringReader(xml);
            XmlTextReader reader = new XmlTextReader(stringReader);

            // Load document
            XmlDocument doc = new XmlDocument();
            doc.Load(reader);

            return CreateXml(doc, cookie, page, count);
        }

        public static string CreateXml(XmlDocument doc, string cookie, int page, int count)
        {
            XmlAttributeCollection attrs = doc.DocumentElement.Attributes;
            //if (cookie != null)
            if (cookie != null)
            {
                XmlAttribute pagingAttr = doc.CreateAttribute("paging-cookie");
                pagingAttr.Value = cookie;
                attrs.Append(pagingAttr);
            }

            XmlAttribute pageAttr = doc.CreateAttribute("page");
            pageAttr.Value = System.Convert.ToString(page);
            attrs.Append(pageAttr);

            XmlAttribute countAttr = doc.CreateAttribute("count");
            countAttr.Value = System.Convert.ToString(count);
            attrs.Append(countAttr);

            StringBuilder sb = new StringBuilder(1024);
            StringWriter stringWriter = new StringWriter(sb);

            XmlTextWriter writer = new XmlTextWriter(stringWriter);
            doc.WriteTo(writer);
            writer.Close();

            return sb.ToString();
        }

        public string GetLookupColumnName(string targetEntity, string relatedEntity, IOrganizationService service, ITracingService tracer)
        {
            tracer.Trace("Entered GetLookupColumnName, related {0}", relatedEntity);
            string columnName = "";
            // 2300 To address multiple relationships issue
            if (relatedEntity == "account" && targetEntity == "avtex_product")
            {
                columnName = "avtex_organization";
            }
            else
            {
                // Get metadata for current entity's attributes
                RetrieveEntityRequest entityRequest = new RetrieveEntityRequest();
                RetrieveEntityResponse entityResponse = new RetrieveEntityResponse();
                if (!relationshipEntityMetadata.ContainsKey(targetEntity))
                {
                    entityRequest.LogicalName = targetEntity;
                    entityRequest.EntityFilters = EntityFilters.Relationships;
                    entityRequest.RetrieveAsIfPublished = false;
                    entityResponse = (RetrieveEntityResponse)service.Execute(entityRequest);
                    relationshipEntityMetadata.Add(targetEntity, entityResponse);
                }
                else
                {
                    entityResponse = relationshipEntityMetadata[targetEntity];
                }
                columnName = entityResponse.EntityMetadata.ManyToOneRelationships.Where(x => x.ReferencedEntity == relatedEntity).Select(x => x.ReferencingAttribute).FirstOrDefault();
            }
            tracer.Trace("Related column name: {0}", columnName);
            return columnName;
        }

        public string GetSingleAttributeLabel(string targetEntity, string attributeName, IOrganizationService service, ITracingService tracer)
        {
            string columnLabel = "";
            bool useDefault = true;
            if (passedOptionalNaming.Count > 0)
            {
                AdHocNaming nonDefaultName = passedOptionalNaming.Find(x => x.EntityName == targetEntity && x.AttributeName == attributeName);
                if (nonDefaultName != null)
                {
                    columnLabel = nonDefaultName.AdHocName;
                    useDefault = false;
                }
            }

            // Get metadata for current entity's attributes
            RetrieveEntityResponse entityResponse = new RetrieveEntityResponse();
            if (!attributeEntityMetadata.ContainsKey(targetEntity))
            {
                RetrieveEntityRequest entityRequest = new RetrieveEntityRequest();
                entityRequest.LogicalName = targetEntity;
                entityRequest.EntityFilters = EntityFilters.Attributes;
                entityRequest.RetrieveAsIfPublished = false;
                entityResponse = (RetrieveEntityResponse)service.Execute(entityRequest);
                attributeEntityMetadata.Add(targetEntity, entityResponse);
                tracer.Trace("Initialized metadata object for {0}", targetEntity);
            }
            else
            {
                entityResponse = attributeEntityMetadata[targetEntity];
            }

            if (useDefault)
            {
                columnLabel = entityResponse.EntityMetadata.Attributes.Where(x => x.LogicalName == attributeName).Select(x => x.DisplayName.LocalizedLabels[0].Label).FirstOrDefault();
            }
            tracer.Trace("Foreign column name: {0}", columnLabel);
            return columnLabel;
        }

        public string GetOptionSetValueLabel(string entityName, string attributeName, int optionsetvalue, IOrganizationService crmService)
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

        public enum PluginStages
        {
            PreValidation = 10,
            PreOperation = 20,
            MainOperation = 30,
            PostOperation = 40
        }

        public class AdHocNaming
        {
            public string EntityName { get; set; }
            public string AttributeName { get; set; }
            public string AdHocName { get; set; }
        }

        #endregion


    }
}