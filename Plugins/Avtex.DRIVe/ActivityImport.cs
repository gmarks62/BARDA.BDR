using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;

namespace Avtex.DRIVe
{
    public class ActivityImport : IPlugin
    {
        public string LogString = string.Empty;
        public ITracingService TracingService;
        public void Execute(IServiceProvider serviceProvider)
        {
            TracingService = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
            var context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
            IOrganizationServiceFactory serviceFactory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            IOrganizationService svc = serviceFactory.CreateOrganizationService(context.UserId);

            if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is Entity)
            {
                AddLogMessage("Begin Execution");
                var entity = (Entity)context.InputParameters["Target"];
                if(!IsValidRow(entity, svc))
                {
                    AddLogMessage($"Row does not contain necessary fields for processing: Exiting");
                    UpdateLogForRow(entity.Id, svc);
                    return;
                }

                var activityType = (string)entity["avtex_activitytype"];
                var activityStatusLabel = (string)entity["avtex_activitystatus"];
                var subject = string.Empty;
                var contactWith = string.Empty;
                var regardingContact = string.Empty;
                var regardingOrganization = string.Empty;
                var activityOwner = string.Empty;
                var priority = string.Empty;
                var description = string.Empty;
                var deliverable = string.Empty;
                var attachments = string.Empty;
                var startDate = DateTime.MinValue;
                var dueDate = DateTime.MinValue;
                var completeDate = DateTime.MinValue;
                var techWatchDate = DateTime.MinValue;

                if (entity.Contains("avtex_subject")) subject = (string)entity["avtex_subject"];
                if (entity.Contains("avtex_contactwith")) contactWith = (string)entity["avtex_contactwith"];
                if (entity.Contains("avtex_regardingcontact")) regardingContact = (string)entity["avtex_regardingcontact"];
                if (entity.Contains("avtex_regardingorganization")) regardingOrganization = (string)entity["avtex_regardingorganization"];
                if (entity.Contains("avtex_activityowner")) activityOwner = (string)entity["avtex_activityowner"];
                if (entity.Contains("avtex_priority")) priority = (string)entity["avtex_priority"];
                if (entity.Contains("avtex_description")) description = (string)entity["avtex_description"];
                if (entity.Contains("avtex_deliverable")) deliverable = (string)entity["avtex_deliverable"];
                if (entity.Contains("avtex_attachments")) attachments = (string)entity["avtex_attachments"];
                if (entity.Contains("avtex_startdate")) startDate = (DateTime)entity["avtex_startdate"];
                if (entity.Contains("avtex_duedate")) dueDate = (DateTime)entity["avtex_duedate"];
                if (entity.Contains("avtex_completedate")) completeDate = (DateTime)entity["avtex_completedate"];
                if (entity.Contains("avtex_techwatchdate")) techWatchDate = (DateTime)entity["avtex_techwatchdate"];
                if (entity.Contains("avtex_techwatchdate")) techWatchDate = (DateTime)entity["avtex_techwatchdate"];


                //@TODO: Need to set meeting type: could be TechWatch

                var contactWithRef = GetContactByImportId(contactWith, svc);
                var regardingContactRef = GetContactByImportId(regardingContact, svc);
                var regardingOrganizationRef = GetOrganizationByImportId(regardingOrganization, svc);
                var activityOwnerRef = GetUserByName(activityOwner, svc);

                var activityStatus = ActivityData.ActivityStatuses.Open;
                switch(activityStatusLabel)
                {
                    case "Open":
                        activityStatus = ActivityData.ActivityStatuses.Open;
                        break;

                    case "Canceled":
                        activityStatus = ActivityData.ActivityStatuses.Canceled;
                        break;

                    case "Completed":
                        activityStatus = ActivityData.ActivityStatuses.Completed;
                        break;

                    case "Scheduled":
                        activityStatus = ActivityData.ActivityStatuses.Scheduled;
                        break;
                }

                var prioritycode = new OptionSetValue(0);
                switch(priority.ToLower())
                {
                    case "low":
                        prioritycode = new OptionSetValue(0);
                        break;
                    case "normal":
                        prioritycode = new OptionSetValue(1);
                        break;
                    case "high":
                        prioritycode = new OptionSetValue(2);
                        break;
                }

                if (contactWithRef != null)
                {
                    AddLogMessage($"contactWithRef: {contactWithRef.Id}");
                    entity["avtex_contactwithlookup"] = new EntityReference("contact", contactWithRef.Id);
                }

                if (regardingContactRef != null)
                {
                    AddLogMessage($"regardingContactRef: {regardingContactRef.Id}");
                    entity["avtex_regardingcontactlookup"] = new EntityReference("contact", regardingContactRef.Id);
                }

                if (regardingOrganizationRef != null)
                {
                    AddLogMessage($"regardingOrganizationRef: {regardingOrganizationRef.Id}");
                    entity["avtex_regardingorganizationlookup"] = new EntityReference("account", regardingOrganizationRef.Id);
                }

                if (activityOwnerRef != null)
                {
                    AddLogMessage($"activityOwnerRef: {activityOwnerRef.Id}");
                    entity["owninguser"] = new EntityReference("systemuser", activityOwnerRef.Id);
                }
                else
                {
                    AddLogMessage($"No BARDA Owner found: Exiting.");
                    UpdateLogForRow(entity.Id, svc);
                    return;
                }

                if (activityType == string.Empty)
                {
                    AddLogMessage($"activityType is empty: Exiting");
                    UpdateLogForRow(entity.Id, svc);
                    return;
                }
                ActivityData.ActivityTypes activityTypeRef = ActivityData.ActivityTypes.Appointment;

                /*
                switch (activityType.ToLower())
                {
                    case "appointment":
                        activityTypeRef = ActivityData.ActivityTypes.Appointment;
                        break;
                    case "email":
                        activityTypeRef = ActivityData.ActivityTypes.Email;
                        break;
                    case "phone call (incoming)":
                        activityTypeRef = ActivityData.ActivityTypes.IncomingPhoneCall;
                        break;
                    case "phone call (outgoing)":
                        activityTypeRef = ActivityData.ActivityTypes.OutgoingPhoneCall;
                        break;
                    case "task":
                        activityTypeRef = ActivityData.ActivityTypes.Task;
                        break;
                }
                */
                if(activityTypeRef == ActivityData.ActivityTypes.None)
                {
                    AddLogMessage($"activityType is not set: Exiting");
                    UpdateLogForRow(entity.Id, svc);
                    return;
                }

                var activityData = new ActivityData
                {
                    ActivityOwner = activityOwnerRef,
                    ActivityType = activityTypeRef,
                    Attachments = attachments,
                    CompleteDate = completeDate,
                    ContactWith = contactWithRef,
                    Deliverables = deliverable,
                    Description = description,
                    DueDate = dueDate,
                    Priority = prioritycode,
                    RegardingContact = regardingContactRef,
                    RegardingOrganization = regardingOrganizationRef,
                    StartDate = startDate,
                    Subject = subject,
                    TechWatchDate = techWatchDate,
                    ActivityStatus = activityStatus
                };


                switch(activityData.ActivityType)
                {
                    case ActivityData.ActivityTypes.Appointment:
                        AddLogMessage($"activityType is appointment");
                        CreateNewAppointment(activityData, entity.Id, svc);
                        break;
                    case ActivityData.ActivityTypes.Email:
                        AddLogMessage($"activityType is email: Not implemented");
                        break;
                    case ActivityData.ActivityTypes.IncomingPhoneCall:
                        AddLogMessage($"activityType is phone call - incoming: Not implemented");
                        break;
                    case ActivityData.ActivityTypes.OutgoingPhoneCall:
                        AddLogMessage($"activityType is phone call - outgoing: Not implemented");
                        break;
                    case ActivityData.ActivityTypes.Task:
                        AddLogMessage($"activityType is task: Not implemented");
                        break;
                }
                AddLogMessage($"Execution Complete");
                UpdateLogForRow(entity.Id, svc);
            }
        }


        private void CreateNewAppointment(ActivityData activityData, Guid entityId, IOrganizationService svc)
        {
            AddLogMessage($"Begin CreateNewAppointment");
            var newAppointment = new Entity("appointment");
            newAppointment["subject"] = activityData.Subject;
            newAppointment["prioritycode"] = activityData.Priority;
            if (activityData.StartDate != DateTime.MinValue)
            {
                newAppointment["scheduledstart"] = activityData.StartDate;
            }
            newAppointment["description"] = activityData.Description;
            newAppointment["avtex_deliverables"] = activityData.Deliverables;
            newAppointment["avtex_attachments"] = activityData.Attachments;
            newAppointment["createdby"] = activityData.ActivityOwner;
            if (activityData.CompleteDate != DateTime.MinValue)
            {
                newAppointment["scheduledend"] = activityData.CompleteDate;
            }

            if (activityData.DueDate != DateTime.MinValue)
            {
                newAppointment["avtex_duedate"] = activityData.DueDate;
            }
            newAppointment["avtex_activityimport"] = new EntityReference("avtex_activityimport", entityId);
            AddLogMessage($"StateCode: {activityData.ActivityStatus} = {(int)activityData.ActivityStatus}");
            newAppointment["statecode"] = new OptionSetValue((int)activityData.ActivityStatus);

            switch((int)activityData.ActivityStatus)
            {
                case 1://Completed
                    newAppointment["statuscode"] = new OptionSetValue((int)3);
                    break;
                case 2://Canceled
                    newAppointment["statuscode"] = new OptionSetValue((int)4);
                    break;
            }

            AddLogMessage($"activityStatus is set");

            if (activityData.TechWatchDate != DateTime.MinValue)
            {
                AddLogMessage($"Activity Data contains a Tech Watch Date");
                newAppointment["avtex_techwatchdate"] = activityData.TechWatchDate;
                newAppointment["avtex_selectmeetingtypeid"] = new EntityReference("avtex_meetingtype", new Guid("4c8e4390-ca59-ea11-a99c-001dd8009f4b"));
            }

            AddLogMessage($"Setting requiredattendees");

            var rec = new EntityCollection();
            //BARDA Owner
            var apsu = new Entity("activityparty");
            apsu["partyid"] = new EntityReference("systemuser", activityData.ActivityOwner.Id);
            rec.Entities.Add(apsu);
            newAppointment["requiredattendees"] = rec;

            if (activityData.ContactWith != null)
            {
                newAppointment["avtex_contactwith"] = new EntityReference("contact", activityData.ContactWith.Id);
                AddLogMessage($"Setting contactwith");
            }

            //these are disabled so that we don't mass email related contacts during bulk import
            /*
            var ec = new EntityCollection();

            if (activityData.RegardingContact != null)
            {
                AddLogMessage($"Has 'regardingcontact'");
                //Regarding Contact
                var apRC = new Entity("activityparty");
                apRC["partyid"] = new EntityReference("contact", activityData.RegardingContact.Id);
                ec.Entities.Add(apRC);
            }


            if (activityData.ContactWith != null)
            {
                AddLogMessage($"Has 'contactwith'");
                //Contact With
                var apCW = new Entity("activityparty");
                apCW["partyid"] = new EntityReference("contact", activityData.ContactWith.Id);
                ec.Entities.Add(apCW);
            }

            newAppointment["optionalattendees"] = ec;
            */

            AddLogMessage($"activity parties created");


            if (activityData.RegardingOrganization != null)
            {
                AddLogMessage($"regarding organization");
                newAppointment["regardingobjectid"] = new EntityReference("account", activityData.RegardingOrganization.Id);
            }
            else if (activityData.RegardingContact != null)
            {
                AddLogMessage($"regarding 'regardingcontact'");
                newAppointment["regardingobjectid"] = new EntityReference("contact", activityData.RegardingContact.Id);
            }
            else if (activityData.ContactWith != null)
            {
                AddLogMessage($"regarding 'contactwith'");
                newAppointment["regardingobjectid"] = new EntityReference("contact", activityData.ContactWith.Id);
            }
            else
            {
                AddLogMessage($"No suitable 'regardingobjectid' value in record: Exiting");
                UpdateLogForRow(entityId, svc);
                return;
            }
            svc.Create(newAppointment);
            AddLogMessage($"Created new appointment");
        }

        private EntityReference GetUserByName(string name, IOrganizationService svc)
        {
            var query = new QueryExpression
            {
                EntityName = "systemuser",
                NoLock = true,
                ColumnSet = new ColumnSet(false)
            };

            query.Criteria = new FilterExpression();
            query.Criteria.AddCondition("fullname", ConditionOperator.Equal, name);
            var result = svc?.RetrieveMultiple(query)?.Entities?.FirstOrDefault();

            if (result != null)
            {
                return new EntityReference("systemuser", result.Id);
            }
            return null;
        }

        private EntityReference GetOrganizationByName(string name, IOrganizationService svc)
        {
            var query = new QueryExpression
            {
                EntityName = "account",
                NoLock = true,
                ColumnSet = new ColumnSet(false)
            };

            query.Criteria = new FilterExpression();
            query.Criteria.AddCondition("name", ConditionOperator.Equal, name);
            var result = svc?.RetrieveMultiple(query)?.Entities?.FirstOrDefault();
            if (result != null)
            {
                return new EntityReference("account", result.Id);
            }
            return null;
        }

        private EntityReference GetOrganizationByImportId(string importid, IOrganizationService svc)
        {
            var query = new QueryExpression
            {
                EntityName = "account",
                NoLock = true,
                ColumnSet = new ColumnSet(false)
            };

            query.Criteria = new FilterExpression();
            query.Criteria.AddCondition("avtex_organizationimportid", ConditionOperator.Equal, importid);
            var result = svc?.RetrieveMultiple(query)?.Entities?.FirstOrDefault();
            if (result != null)
            {
                return new EntityReference("account", result.Id);
            }
            return null;
        }


        private EntityReference GetContactByName(string name, IOrganizationService svc)
        {
            var query = new QueryExpression
            {
                EntityName = "contact",
                NoLock = true,
                ColumnSet = new ColumnSet(false)
            };

            query.Criteria = new FilterExpression();
            query.Criteria.AddCondition("fullname", ConditionOperator.Equal, name);

            var result = svc?.RetrieveMultiple(query)?.Entities?.FirstOrDefault();
            if (result != null)
            {
                return new EntityReference("contact", result.Id);
            }
            return null;
        }

        private EntityReference GetContactByImportId(string importid, IOrganizationService svc)
        {
            var query = new QueryExpression
            {
                EntityName = "contact",
                NoLock = true,
                ColumnSet = new ColumnSet(false)
            };

            query.Criteria = new FilterExpression();
            query.Criteria.AddCondition("avtex_contactimportid", ConditionOperator.Equal, importid);

            var result = svc?.RetrieveMultiple(query)?.Entities?.FirstOrDefault();
            if (result != null)
            {
                return new EntityReference("contact", result.Id);
            }
            return null;
        }

        private bool IsValidRow(Entity entity, IOrganizationService svc)
        {
            if (entity.LogicalName != "avtex_activityimport")
            {
                AddLogMessage($"Unhandled entity '{entity.LogicalName}': Exiting");
                UpdateLogForRow(entity.Id, svc);
                return false;
            }

            if (!entity.Contains("avtex_activitytype"))
            {
                AddLogMessage($"Row does not contain Activity Type: Exiting");
                UpdateLogForRow(entity.Id, svc);
                return false;
            }

            if (!entity.Contains("avtex_activitystatus"))
            {
                AddLogMessage($"Row does not contain Activity Status: Exiting");
                UpdateLogForRow(entity.Id, svc);
                return false;
            }
            return true;
        }

        private void UpdateLogForRow(Guid id, IOrganizationService svc)
        {
            var updateEntity = new Entity("avtex_activityimport", id);
            updateEntity["avtex_pluginlog"] = LogString;
            svc.Update(updateEntity);
        }

        private void AddLogMessage(string msg)
        {
            TracingService.Trace($"{msg}");
            LogString += $"{msg}\n";
        }
    }

    public class ActivityData
    {
        public enum ActivityTypes
        {
            None,
            Appointment,
            Email,
            IncomingPhoneCall,
            OutgoingPhoneCall,
            Task
        };

        //statecode:
        //0	  Open
        //1   Completed
        //2   Canceled
        //3   Scheduled
        public enum ActivityStatuses
        {
            Open,
            Completed,
            Canceled,
            Scheduled
        };

        public string Subject;
        public EntityReference ContactWith;
        public EntityReference RegardingOrganization;
        public EntityReference RegardingContact;
        public OptionSetValue Priority;
        public ActivityTypes ActivityType;
        public ActivityStatuses ActivityStatus;
        public EntityReference ActivityOwner;
        public DateTime StartDate;
        public DateTime DueDate;
        public DateTime CompleteDate;
        public DateTime TechWatchDate;
        public string Description;
        public string Deliverables;
        public string Attachments;
        
    }
}
