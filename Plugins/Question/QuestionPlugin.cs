using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Query;
using Microsoft.Crm.Sdk.Messages;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using Microsoft.Win32;

namespace Question
{
    public class QuestionPlugin : IPlugin
    {
        #region Secure/Unsecure Configuration Setup
        private string _secureConfig = null;
        private string _unsecureConfig = null;

        public QuestionPlugin(string unsecureConfig, string secureConfig)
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

                // DEPRECATED : Replication of connections of parent question template
                //if (context.Stage == (int)PluginStages.PostOperation && (context.MessageName == "Update"))
                //{
                //    if (entity.Contains("av_response"))
                //    {
                //        preimage = (from x in context.PreEntityImages
                //                    select x.Value).FirstOrDefault();
                //        var actualResponse = GetOptionSetValueLabel("av_question", "av_response", entity.GetAttributeValue<OptionSetValue>("av_response").Value, service);
                //        switch (actualResponse)
                //        {
                //            case "Yes":
                //                AddConnectionToParent(context.PrimaryEntityName, context.PrimaryEntityId, preimage, service);
                //                break;
                //            case "No":
                //                if (preimage.Contains("av_response") && GetOptionSetValueLabel("av_question", "av_response", preimage.GetAttributeValue<OptionSetValue>("av_response").Value, service) == "Yes")
                //                {
                //                    RemoveConnectionFromParent(context.PrimaryEntityName, context.PrimaryEntityId, preimage, service);
                //                }
                //                break;
                //        }
                //    }
                //}

                // COI verification
                if (context.Stage == (int)PluginStages.PostOperation && (context.MessageName == "Update"))
                {
                    preimage = (from x in context.PreEntityImages
                                select x.Value).FirstOrDefault();
                    EntityReference parentWorkflowTemplate = new EntityReference();
                    // Address deletions of lookup references //
                    // When parent question template is deleted
                    if (entity.Contains("av_questiontemplateid") && entity["av_questiontemplateid"] == null && preimage["av_questiontemplateid"] != null)
                    {
                        return;
                    }
                    // when parent workflow step is deleted
                    if (entity.Contains("av_workflowstepid") && entity["av_workflowstepid"] == null && preimage["av_workflowstepid"] != null)
                    {
                        return;
                    }
                    //
                    if (!entity.Contains("av_workflowstepid") || entity.GetAttributeValue<EntityReference>("av_workflowstepid") == null)
                    {
                        parentWorkflowTemplate = preimage.GetAttributeValue<EntityReference>("av_workflowstepid");
                    }
                    else
                    {
                        parentWorkflowTemplate = entity.GetAttributeValue<EntityReference>("av_workflowstepid");
                    }
                    if (parentWorkflowTemplate.LogicalName != "")
                    {
                        // Verify if parent workflowstep is the currently active one - 11/25/19
                        var associatedWorkflowStep = service.Retrieve(parentWorkflowTemplate.LogicalName, parentWorkflowTemplate.Id, new ColumnSet(new string[] { "av_iscompleted", "av_currentlyactive" }));
                        var isRecordActive = associatedWorkflowStep.GetAttributeValue<bool>("av_currentlyactive");
                        if (!isRecordActive && associatedWorkflowStep.Contains("av_iscompleted") && associatedWorkflowStep.GetAttributeValue<OptionSetValue>("av_iscompleted") != null)
                        {
                            throw new Exception("Disposition is locked. Question cannot be edited at the moment.");
                        }
                        //if (!isRecordActive && associatedWorkflowStep.GetAttributeValue<OptionSetValue>("av_iscompleted") == null)
                        //{
                        //    // Attempting to edit an inactive step
                        //    throw new Exception("Please update questions for a disposition that is currently active.");
                        //}
                        //
                        // 1624
                        // Find parent workflow step
                        if (preimage.Contains("av_workflowstepid"))
                        {
                            var parentWorkflowStep = service.Retrieve("av_workflowstep", preimage.GetAttributeValue<EntityReference>("av_workflowstepid").Id, new ColumnSet(new string[] { "av_submissionid" }));
                            // Find parent submission
                            if (parentWorkflowStep.Contains("av_submissionid"))
                            {




                                var parentSubmission = parentWorkflowStep.GetAttributeValue<EntityReference>("av_submissionid");
                                var parentSubmissionRecord = service.Retrieve(parentSubmission.LogicalName, parentSubmission.Id, new ColumnSet(new string[] { "av_submissionid", "avtex_contractingbranchchiefuserid", "avtex_programbranchchiefuserid", "avtex_contractingofficeruserid", "avtex_costreviewer", "avtex_sseb", "avtex_ssa", "avtex_tepuserid" }));

                                if (!CheckIfExcluded(new EntityReference() { LogicalName = "systemuser", Id = context.UserId }, parentSubmissionRecord, tracer))
                                {
                                    // Check if user does have a COI or needs to create one
                                    //
                                    FilterExpression filterCOI = new FilterExpression();
                                    filterCOI.AddCondition("statecode", ConditionOperator.Equal, 0);
                                    filterCOI.AddCondition("av_submissionid", ConditionOperator.Equal, parentSubmission.Id);
                                    filterCOI.AddCondition("av_userid", ConditionOperator.Equal, context.UserId);
                                    var associatedCOI = FetchMultipleRecords("av_coiassessment", filterCOI, new ColumnSet(new string[] { "avtex_overallstatus" }), service).FirstOrDefault();
                                    if (associatedCOI == null)
                                    {
                                        throw new InvalidPluginExecutionException("Cannot update question until a COI Assessment record is created for current user.");
                                    }
                                    else
                                    {
                                        if (associatedCOI.Contains("avtex_overallstatus"))
                                        {
                                            var coiStatus = GetOptionSetValueLabel("av_coiassessment", "avtex_overallstatus", associatedCOI.GetAttributeValue<OptionSetValue>("avtex_overallstatus").Value, service);
                                            if (coiStatus != "No Conflict" && coiStatus != "Override Conflict")
                                            {
                                                throw new InvalidPluginExecutionException("Cannot update question until COI is cleared.");
                                            }
                                        }
                                        else
                                        {
                                            throw new InvalidPluginExecutionException("Cannot update question until COI is cleared.");
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
                // Consolidate responses in text column
                if (context.Stage == (int)PluginStages.PreOperation && (context.MessageName == "Update"))
                {
                    if (entity.Contains("av_response") || entity.Contains("av_currencyresponse") || entity.Contains("av_datetimeresponse") || entity.Contains("av_dateresponse") ||
                        entity.Contains("av_numericrange") || entity.Contains("av_plainnumber") || entity.Contains("av_text") || 
                        entity.Contains("av_triplebooleanresponse") || entity.Contains("av_acceptabilityresponse") || entity.Contains("avtex_negotiationresponse"))
                    {
                        if (entity.Contains("av_response"))
                        {
                            if (entity.GetAttributeValue<OptionSetValue>("av_response") == null)
                            {
                                entity.Attributes.Add("av_consolidatedresponse", "");
                            }
                            else
                            {
                                entity.Attributes.Add("av_consolidatedresponse", GetOptionSetValueLabel("av_question", "av_response", entity.GetAttributeValue<OptionSetValue>("av_response").Value, service));
                            }
                        }
                        else if (entity.Contains("av_currencyresponse"))
                        {
                            entity.Attributes.Add("av_consolidatedresponse", entity.GetAttributeValue<Money>("av_currencyresponse").Value.ToString("C", CultureInfo.CurrentCulture));
                        }
                        else if (entity.Contains("av_datetimeresponse"))
                        {
                            if (entity.GetAttributeValue<DateTime>("av_datetimeresponse") == null)
                            {
                                entity.Attributes.Add("av_consolidatedresponse", "");
                            }
                            else
                            {
                                entity.Attributes.Add("av_consolidatedresponse", entity.GetAttributeValue<DateTime>("av_datetimeresponse").ToLocalTime().ToString());
                            }
                        }
                        else if (entity.Contains("av_dateresponse"))
                        {
                            if (entity.GetAttributeValue<DateTime>("av_dateresponse") == null)
                            {
                                entity.Attributes.Add("av_consolidatedresponse", "");
                            }
                            else
                            {
                                entity.Attributes.Add("av_consolidatedresponse", entity.GetAttributeValue<DateTime>("av_dateresponse").ToShortDateString());
                            }
                        }
                        else if (entity.Contains("av_numericrange"))
                        {
                            entity.Attributes.Add("av_consolidatedresponse", entity.GetAttributeValue<int>("av_numericrange").ToString());
                        }
                        else if (entity.Contains("av_plainnumber"))
                        {
                            entity.Attributes.Add("av_consolidatedresponse", entity.GetAttributeValue<int>("av_plainnumber").ToString());
                        }
                        else if (entity.Contains("av_text"))
                        {
                            entity.Attributes.Add("av_consolidatedresponse", entity.GetAttributeValue<string>("av_text"));
                        }
                        else if (entity.Contains("av_triplebooleanresponse"))
                        {
                            if (entity.GetAttributeValue<OptionSetValue>("av_triplebooleanresponse") == null)
                            {
                                entity.Attributes.Add("av_consolidatedresponse", "");
                            }
                            else
                            {
                                entity.Attributes.Add("av_consolidatedresponse", GetOptionSetValueLabel("av_question", "av_triplebooleanresponse", entity.GetAttributeValue<OptionSetValue>("av_triplebooleanresponse").Value, service));
                            }
                        }
                        else if (entity.Contains("av_acceptabilityresponse"))
                        {
                            if (entity.GetAttributeValue<OptionSetValue>("av_acceptabilityresponse") == null)
                            {
                                entity.Attributes.Add("av_consolidatedresponse", "");
                            }
                            else
                            {
                                entity.Attributes.Add("av_consolidatedresponse", GetOptionSetValueLabel("av_question", "av_acceptabilityresponse", entity.GetAttributeValue<OptionSetValue>("av_acceptabilityresponse").Value, service));
                            }
                        }
                        else if (entity.Contains("avtex_negotiationresponse"))
                        {
                            if (entity.GetAttributeValue<OptionSetValue>("avtex_negotiationresponse") == null)
                            {
                                entity.Attributes.Add("av_consolidatedresponse", "");
                            }
                            else
                            {
                                entity.Attributes.Add("av_consolidatedresponse", GetOptionSetValueLabel("av_question", "avtex_negotiationresponse", entity.GetAttributeValue<OptionSetValue>("avtex_negotiationresponse").Value, service));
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

        private void AddConnectionToParent(string primaryEntityName, Guid primaryEntityId, Entity preimage, IOrganizationService service)
        {
            // Find parent workflow step
            if (preimage.Contains("av_workflowstepid"))
            {
                var parentWorkflowStep = service.Retrieve("av_workflowstep", preimage.GetAttributeValue<EntityReference>("av_workflowstepid").Id, new ColumnSet(new string[] { "av_submissionid" }));
                // Find parent submission
                if (parentWorkflowStep.Contains("av_submissionid"))
                {
                    // Find Connections for current question
                    if (preimage.Contains("av_questiontemplateid"))
                    {
                        // Get all connections
                        FilterExpression filterConnection = new FilterExpression();
                        filterConnection.AddCondition("record1id", ConditionOperator.Equal, preimage.GetAttributeValue<EntityReference>("av_questiontemplateid").Id);
                        filterConnection.AddCondition("statecode", ConditionOperator.Equal, 0);
                        var connectionList = FetchMultipleRecords("connection", filterConnection, new ColumnSet(new string[] { "record2id", "record2objecttypecode", "name" }), service);
                        // Add connections to Submission
                        foreach (var singleConnection in connectionList)
                        {
                            Entity newConnection = new Entity("connection");
                            newConnection.Attributes.Add("name", singleConnection["name"]);
                            newConnection.Attributes.Add("record1id", new EntityReference { LogicalName = parentWorkflowStep.GetAttributeValue<EntityReference>("av_submissionid").LogicalName, Id = parentWorkflowStep.GetAttributeValue<EntityReference>("av_submissionid").Id });
                            newConnection.Attributes.Add("record2id", singleConnection["record2id"]);
                            newConnection.Attributes.Add("record2objecttypecode", singleConnection["record2objecttypecode"]);
                            service.Create(newConnection);
                        }
                    }
                }
            }
        }

        private void RemoveConnectionFromParent(string primaryEntityName, Guid primaryEntityId, Entity preimage, IOrganizationService service)
        {
            // Find parent workflow step
            if (preimage.Contains("av_workflowstepid"))
            {
                var parentWorkflowStep = service.Retrieve("av_workflowstep", preimage.GetAttributeValue<EntityReference>("av_workflowstepid").Id, new ColumnSet(new string[] { "av_submissionid" }));
                // Find parent submission
                if (parentWorkflowStep.Contains("av_submissionid"))
                {
                    // Find Connections for current question
                    if (preimage.Contains("av_questiontemplateid"))
                    {
                        // Get all connections
                        FilterExpression filterConnection = new FilterExpression();
                        filterConnection.AddCondition("record1id", ConditionOperator.Equal, preimage.GetAttributeValue<EntityReference>("av_questiontemplateid").Id);
                        filterConnection.AddCondition("statecode", ConditionOperator.Equal, 0);
                        var connectionList = FetchMultipleRecords("connection", filterConnection, new ColumnSet(new string[] { "record2id", "record2objecttypecode", "name" }), service);
                        // Remove connections from Submission
                        foreach (var singleConnection in connectionList)
                        {
                            FilterExpression filterSubmissionConnection = new FilterExpression();
                            filterSubmissionConnection.AddCondition("record2id", ConditionOperator.Equal, singleConnection.GetAttributeValue<EntityReference>("record2id").Id);
                            filterSubmissionConnection.AddCondition("record1id", ConditionOperator.Equal, parentWorkflowStep.GetAttributeValue<EntityReference>("av_submissionid").Id);
                            filterSubmissionConnection.AddCondition("record2objecttypecode", ConditionOperator.Equal, singleConnection.GetAttributeValue<OptionSetValue>("record2objecttypecode").Value);
                            var connectionRecord = FetchMultipleRecords("connection", filterSubmissionConnection, new ColumnSet(false), service).FirstOrDefault();
                            if (connectionRecord != null)
                            {
                                service.Delete("connection", connectionRecord.Id);
                            }
                        }
                    }
                }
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

        private Entity EntityMapper(Entity targetEntity, Entity sourceEntity, List<FieldMap> fieldList)
        {
            foreach (var fieldMap in fieldList)
            {
                if (sourceEntity.Contains(fieldMap.sourceField))
                {
                    // get the right type
                    switch (sourceEntity.Attributes[fieldMap.sourceField].GetType().Name)
                    {
                        case "String":
                            targetEntity.Attributes.Add(fieldMap.targetField, sourceEntity.Attributes[fieldMap.sourceField].ToString());
                            break;
                        case "OptionSetValue":
                            targetEntity.Attributes.Add(fieldMap.targetField, (OptionSetValue)sourceEntity.Attributes[fieldMap.sourceField]);
                            break;
                        case "Boolean":
                        case "bool":
                            targetEntity.Attributes.Add(fieldMap.targetField, (bool)sourceEntity.Attributes[fieldMap.sourceField]);
                            break;
                        case "EntityReference":
                            targetEntity.Attributes.Add(fieldMap.targetField, new EntityReference() { LogicalName = ((EntityReference)sourceEntity.Attributes[fieldMap.sourceField]).LogicalName, Id = ((EntityReference)sourceEntity.Attributes[fieldMap.sourceField]).Id });
                            break;
                        case "DateTime":
                            targetEntity.Attributes.Add(fieldMap.targetField, (DateTime)sourceEntity.Attributes[fieldMap.sourceField]);
                            break;
                        case "Guid":
                            targetEntity.Attributes.Add(fieldMap.targetField, (Guid)sourceEntity.Attributes[fieldMap.sourceField]);
                            break;
                        case "Decimal":
                            targetEntity.Attributes.Add(fieldMap.targetField, (Decimal)sourceEntity.Attributes[fieldMap.sourceField]);
                            break;
                        default:
                            targetEntity.Attributes.Add(fieldMap.targetField, sourceEntity.Attributes[fieldMap.sourceField]);
                            break;
                    }
                }
            }

            return targetEntity;
        }

        public void LaunchWorkflow(string workflowId, string entityId, IOrganizationService crmService)
        {
            ExecuteWorkflowRequest workflowRequest = new ExecuteWorkflowRequest();
            workflowRequest.WorkflowId = new Guid(workflowId);
            workflowRequest.EntityId = new Guid(entityId);
            ExecuteWorkflowResponse workflowResponse = (ExecuteWorkflowResponse)crmService.Execute(workflowRequest);
        }

        private List<DateTime> LoadHolidays(IOrganizationService crmService)
        {
            QueryExpression queryCalendar = new QueryExpression();
            queryCalendar.EntityName = "calendar";
            FilterExpression filterCalendar = new FilterExpression();
            filterCalendar.AddCondition("name", ConditionOperator.Equal, "Business Closure Calendar");
            queryCalendar.Criteria = filterCalendar;
            var fetchedHoliday = crmService.RetrieveMultiple(queryCalendar);
            List<DateTime> selectedHolidays = new List<DateTime>();
            if (fetchedHoliday != null)
            {
                EntityCollection holidayCollection = (EntityCollection)fetchedHoliday.Entities[0].Attributes["calendarrules"];
                foreach (Entity currentHoliday in holidayCollection.Entities)
                {
                    selectedHolidays.Add(currentHoliday.GetAttributeValue<DateTime>("effectiveintervalstart"));
                }
            }
            return selectedHolidays;
        }

        private bool IsHoliday(DateTime processedDate, List<DateTime> holidays)
        {
            bool isHoliday = false;
            //
            int holidayCount = (from d in holidays
                                where d.ToShortDateString() == processedDate.ToShortDateString()
                                select d).Count();
            if (holidayCount > 0)
            {
                isHoliday = true;
            }
            //
            return isHoliday;
        }

        private DateTime AddBusinessDays(DateTime startDate, int offset, IOrganizationService crmService)
        {
            List<DateTime> holidays = LoadHolidays(crmService);
            DateTime processedDate = startDate;
            if (offset != 0)
            {
                int days = offset;
                int direction = days < 0 ? -1 : 1;

                while (days != 0)
                {
                    processedDate = processedDate.AddDays(direction);
                    if (processedDate.DayOfWeek != DayOfWeek.Saturday && processedDate.DayOfWeek != DayOfWeek.Sunday && !IsHoliday(processedDate, holidays))
                    {
                        days -= direction;
                    }
                }
            }
            return processedDate;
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

        private bool CheckIfExcluded(EntityReference entityReference, Entity entity, ITracingService tracer)
        {
            // 1624
            bool isExcluded = false;
            List<Guid> shouldExclude = new List<Guid>();
            List<Guid> shouldInclude = new List<Guid>();
            Guid contractingBranchChief = new Guid();
            if (entity.Contains("avtex_contractingbranchchiefuserid"))
            {
                contractingBranchChief = entity.GetAttributeValue<EntityReference>("avtex_contractingbranchchiefuserid").Id;
                shouldExclude.Add(contractingBranchChief);
            }
            Guid programBranchChief = new Guid();
            if (entity.Contains("avtex_programbranchchiefuserid"))
            {
                programBranchChief = entity.GetAttributeValue<EntityReference>("avtex_programbranchchiefuserid").Id;
                shouldInclude.Add(programBranchChief);
            }
            Guid contractingOfficer = new Guid();
            if (entity.Contains("avtex_contractingofficeruserid"))
            {
                contractingOfficer = entity.GetAttributeValue<EntityReference>("avtex_contractingofficeruserid").Id;
                shouldExclude.Add(contractingOfficer);
            }
            Guid costReviewer = new Guid();
            if (entity.Contains("avtex_costreviewer"))
            {
                costReviewer = entity.GetAttributeValue<EntityReference>("avtex_costreviewer").Id;
                shouldExclude.Add(costReviewer);
            }
            Guid seeb = new Guid();
            if (entity.Contains("avtex_sseb"))
            {
                seeb = entity.GetAttributeValue<EntityReference>("avtex_sseb").Id;
                shouldInclude.Add(seeb);
            }
            Guid saa = new Guid();
            if (entity.Contains("avtex_ssa"))
            {
                saa = entity.GetAttributeValue<EntityReference>("avtex_ssa").Id;
                shouldInclude.Add(saa);
            }
            Guid tepChair = new Guid();
            if (entity.Contains("avtex_tepuserid"))
            {
                tepChair = entity.GetAttributeValue<EntityReference>("avtex_tepuserid").Id;
                shouldInclude.Add(tepChair);
            }
            IEnumerable<Guid> belongsToExcluded = from x in shouldExclude
                                                  where x.Equals(entityReference.Id)
                                                  select x;
            if (belongsToExcluded.Count() > 0)
            {
                isExcluded = true;
                tracer.Trace("Should be excluded");
            }
            IEnumerable<Guid> belongsToIncluded = from x in shouldInclude
                                                  where x.Equals(entityReference.Id)
                                                  select x;
            if (belongsToIncluded.Count() > 0)
            {
                isExcluded = false;
                tracer.Trace("Should NOT be excluded");
            }

            return isExcluded;
        }


        public enum PluginStages
        {
            PreValidation = 10,
            PreOperation = 20,
            MainOperation = 30,
            PostOperation = 40
        }

        public class RecordForWorkflow
        {
            public string recordId { get; set; }
            public string workflowId { get; set; }
        }
        public class FieldMap
        {
            public string sourceField
            {
                get;
                set;
            }
            public string targetField
            {
                get;
                set;
            }
        }

        #endregion

    }
}