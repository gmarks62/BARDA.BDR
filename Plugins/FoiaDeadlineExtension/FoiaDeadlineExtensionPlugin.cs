using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FOIADeadlineExtension
{
    public class FOIADeadlineExtensionPlugin : IPlugin
    {
        #region Secure/Unsecure Configuration Setup
        private string _secureConfig = null;
        private string _unsecureConfig = null;

        public FOIADeadlineExtensionPlugin(string unsecureConfig, string secureConfig)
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
                if (context.Stage == (int)PluginStages.PreOperation && context.MessageName == "Create")
                {
                    if (entity.Contains("avtex_foiarequestid") && entity.Contains("avtex_extension"))
                    {
                        tracer.Trace("Parent ID & extended days found");
                        FilterExpression filterFoiaRequest = new FilterExpression();
                        filterFoiaRequest.AddCondition("statecode", ConditionOperator.Equal, 0);// active foia requests only
                        filterFoiaRequest.AddCondition("avtex_foiarequestid", ConditionOperator.Equal, entity.GetAttributeValue<EntityReference>("avtex_foiarequestid").Id);
                        var parentFoiaRequest = FetchMultipleRecords("avtex_foiarequest", filterFoiaRequest, new ColumnSet(new string[] { "avtex_deadline" }), service).FirstOrDefault();
                        if (parentFoiaRequest != null)
                        {
                            tracer.Trace("Parent Foia Request found");
                            entity["avtex_currentdeadline"] = parentFoiaRequest.GetAttributeValue<DateTime>("avtex_deadline");
                            // calculate new deadline
                            entity["avtex_reviseddeadline"] = AddBusinessDays(parentFoiaRequest.GetAttributeValue<DateTime>("avtex_deadline"), entity.GetAttributeValue<int>("avtex_extension"), service);
                            // Propagate new deadline to parent foia request 
                            Entity updatedFoiaRequest = new Entity("avtex_foiarequest");
                            updatedFoiaRequest["avtex_deadline"] = entity["avtex_reviseddeadline"];
                            updatedFoiaRequest.Id = entity.GetAttributeValue<EntityReference>("avtex_foiarequestid").Id;
                            service.Update(updatedFoiaRequest);
                            tracer.Trace("Parent updated");
                            // Propagate new deadline to associated tasks
                            FilterExpression filterFoiaTask = new FilterExpression();
                            filterFoiaTask.AddCondition("statecode", ConditionOperator.Equal, 0);// active foia tasks only
                            filterFoiaTask.AddCondition("regardingobjectid", ConditionOperator.Equal, entity.GetAttributeValue<EntityReference>("avtex_foiarequestid").Id);
                            List<Entity> taskList = FetchMultipleRecords("avtex_foiatask", filterFoiaTask, new ColumnSet(false), service);
                            foreach(var singleTask in taskList)
                            {
                                Entity updatedFoiaTask = new Entity("avtex_foiatask");
                                updatedFoiaTask["scheduledend"] = entity["avtex_reviseddeadline"];
                                updatedFoiaTask.Id = singleTask.Id;
                                service.Update(updatedFoiaTask);
                            }
                            tracer.Trace("Tasks updated {0}", taskList.Count);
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