using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Query;
using Microsoft.Xrm.Sdk.Workflow;
using System;
using System.Activities;
using System.Collections.Generic;
using System.Linq;

namespace FOIATaskCreation_CO_COR_Research
{
    public class FOIATaskCreation_CO_COR_ResearchActivity : CodeActivity
    {
        protected override void Execute(CodeActivityContext executionContext)
        {
            ITracingService tracer = executionContext.GetExtension<ITracingService>();
            IWorkflowContext context = executionContext.GetExtension<IWorkflowContext>();
            IOrganizationServiceFactory serviceFactory = executionContext.GetExtension<IOrganizationServiceFactory>();
            IOrganizationService service = serviceFactory.CreateOrganizationService(context.UserId);

            try
            {
                tracer.Trace("CO/COR Research task Creation starts");
                // fetch parent FOIA Request
                Entity parentRequest = service.Retrieve(context.PrimaryEntityName, context.PrimaryEntityId, new ColumnSet(new string[] { "avtex_osnumber", "avtex_requesttasktype", "avtex_subject" }));
                // fetch request type
                Entity requestType = service.Retrieve("avtex_foiarequesttype", parentRequest.GetAttributeValue<EntityReference>("avtex_requesttasktype").Id, new ColumnSet(new string[] { "avtex_defaultcotaskdueindays" }));
                //
                tracer.Trace("Fetched request and type");
                FilterExpression filterCO = new FilterExpression();
                filterCO.AddCondition("avtex_foiarequestid", ConditionOperator.Equal, context.PrimaryEntityId);
                List<Entity> associatedCO = FetchMultipleRecords("avtex_foiarequest_nn_systemuser_co", filterCO, new ColumnSet(new string[] { "systemuserid" }), service);
                FilterExpression filterCOR = new FilterExpression();
                filterCOR.AddCondition("avtex_foiarequestid", ConditionOperator.Equal, context.PrimaryEntityId);
                List<Entity> associatedCOR = FetchMultipleRecords("avtex_foiarequest_nn_systemuser_cor", filterCOR, new ColumnSet(new string[] { "systemuserid" }), service);
                tracer.Trace("About to create");
                // generate CO Research Tasks
                foreach (Entity singleCO in associatedCO)
                {
                    CreateFOIATask(parentRequest, requestType, "CO/COR Research", "CO", new EntityReference() { LogicalName = "systemuser", Id = singleCO.GetAttributeValue<Guid>("systemuserid") }, new EntityReference() { LogicalName = context.PrimaryEntityName, Id = context.PrimaryEntityId }, service);
                }
                tracer.Trace("{0} CO Research tasks created", associatedCO.Count);
                // generate COR Research Tasks
                foreach (Entity singleCOR in associatedCOR)
                {
                    CreateFOIATask(parentRequest, requestType, "CO/COR Research", "COR", new EntityReference() { LogicalName = "systemuser", Id = singleCOR.GetAttributeValue<Guid>("systemuserid") }, new EntityReference() { LogicalName = context.PrimaryEntityName, Id = context.PrimaryEntityId }, service);
                }
                tracer.Trace("{0} COR Research tasks created", associatedCOR.Count);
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

        public void CreateFOIATask(Entity foiaRequest, Entity type, string stage, string role, EntityReference userReference, EntityReference requestReference, IOrganizationService service)
        {
            // calculate due date
            DateTime nextDueDate = AddBusinessDays(DateTime.UtcNow, type.GetAttributeValue<int>("avtex_defaultcotaskdueindays"), service);
            // create entity
            Entity newTask = new Entity("avtex_foiatask");
            newTask["scheduledend"] = nextDueDate;
            newTask["avtex_stage"] = stage;
            newTask["avtex_stagerole"] = role;
            newTask["subject"] = string.Format("{0} - FOIA Request - {1}", stage, foiaRequest.GetAttributeValue<string>("avtex_subject"));
            newTask["ownerid"] = userReference;
            newTask["regardingobjectid"] = requestReference;

            //User Story #8550 - GLM - 07/09/2024
            int taskTypeValue = getOptionSetValue("avtex_foiatask", "avtex_foiatasktype", "CO/COR Research Task", service);
            OptionSetValue osvTaskType = new OptionSetValue(taskTypeValue);
            newTask["avtex_foiatasktype"] = osvTaskType;
            //end user story 8550

            // save
            service.Create(newTask);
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

        private int getOptionSetValue(string entityName, string attributeName, string optionsetText, IOrganizationService service)
        {
            int optionSetValue = 0;
            RetrieveAttributeRequest retrieveAttributeRequest = new RetrieveAttributeRequest();
            retrieveAttributeRequest.EntityLogicalName = entityName;
            retrieveAttributeRequest.LogicalName = attributeName;
            retrieveAttributeRequest.RetrieveAsIfPublished = true;

            RetrieveAttributeResponse retrieveAttributeResponse =
              (RetrieveAttributeResponse)service.Execute(retrieveAttributeRequest);
            PicklistAttributeMetadata picklistAttributeMetadata =
              (PicklistAttributeMetadata)retrieveAttributeResponse.AttributeMetadata;

            OptionSetMetadata optionsetMetadata = picklistAttributeMetadata.OptionSet;

            foreach (OptionMetadata optionMetadata in optionsetMetadata.Options)
            {
                if (optionMetadata.Label.UserLocalizedLabel.Label.ToLower() == optionsetText.ToLower())
                {
                    optionSetValue = optionMetadata.Value.Value;
                    return optionSetValue;
                }

            }
            return optionSetValue;
        }


        #endregion
    }
}