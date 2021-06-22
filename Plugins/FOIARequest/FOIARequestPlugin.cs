using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FOIARequest
{
    public class FOIARequestPlugin : IPlugin
    {
        #region Secure/Unsecure Configuration Setup
        private string _secureConfig = null;
        private string _unsecureConfig = null;

        public FOIARequestPlugin(string unsecureConfig, string secureConfig)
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
                Entity entity = new Entity();
                Entity requestType = new Entity();
                if (context.Stage == (int)PluginStages.PostOperation && (context.MessageName == "Associate"))
                {
                    tracer.Trace("Started association");
                    foreach (var parameter in context.InputParameters)
                    {
                        tracer.Trace("{0}:{1}", parameter.Key, parameter.Value.ToString());
                    }
                    if (context.InputParameters.Contains("Relationship"))
                    {
                        var targetEntityReference = (EntityReference)context.InputParameters["Target"];
                        tracer.Trace("Relate to: {0}", targetEntityReference.LogicalName);
                        if (targetEntityReference.LogicalName == "avtex_foiarequest" && context.InputParameters["Relationship"] is Relationship)
                        {
                            string relationshipName = ((Relationship)context.InputParameters["Relationship"]).SchemaName;
                            if (((EntityReferenceCollection)context.InputParameters["RelatedEntities"]).Count > 0)
                            {

                                EntityReference relatedEntityReference = ((EntityReferenceCollection)context.InputParameters["RelatedEntities"])[0];
                                tracer.Trace("Relates to: {0}", relatedEntityReference.LogicalName);
                                if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is EntityReference
                                    && relatedEntityReference.LogicalName == "systemuser")
                                {
                                    entity = service.Retrieve(targetEntityReference.LogicalName, targetEntityReference.Id, new ColumnSet(new string[] { "avtex_requesttasktype", "avtex_osnumber", "avtex_subject" }));
                                    requestType = service.Retrieve("avtex_foiarequesttype", entity.GetAttributeValue<EntityReference>("avtex_requesttasktype").Id, new ColumnSet(new string[] { "avtex_defaultcotaskdueindays" }));
                                    switch (relationshipName)
                                    {
                                        case "avtex_foiarequest_NN_systemuser_CO":
                                            tracer.Trace("Adding CO");
                                            CreateFOIATask(entity, requestType, "CO Research", "CO", relatedEntityReference, targetEntityReference, service);
                                            break;
                                        case "avtex_foiarequest_NN_systemuser_COR":
                                            tracer.Trace("Adding COR");
                                            CreateFOIATask(entity, requestType, "COR Research", "COR", relatedEntityReference, targetEntityReference, service);
                                            break;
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