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
    //Runs on create of a contact. Links the Contact to its related Organization and Meeting, if found.
    public class ContactLink : IPlugin
    {
        public void Execute(IServiceProvider serviceProvider)
        {
            var tracingService = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
            var context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
            IOrganizationServiceFactory serviceFactory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            IOrganizationService service = serviceFactory.CreateOrganizationService(context.UserId);

            if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is Entity entity)
            {
                tracingService.Trace($"Begin Execution 2");

                if(context.Depth > 2)
                {
                    tracingService.Trace($"Depth is {context.Depth}. Exiting");
                    return;
                }

                if (entity.LogicalName != "contact")
                {
                    tracingService.Trace($"Entity must be 'contact'");
                    return;
                }

                var updateContact = new Entity("contact", entity.Id);
                bool shouldUpdate = false;


                //meeting import id was specified
                if (entity.Contains("avtex_meetingimportid"))
                {
                    tracingService.Trace($"Contact contains avtex_meetingimportid");
                    var meetingImportId = (string)entity["avtex_meetingimportid"];
                    //search for a matching appointment record where avtex_appointmentnumber == avtex_meetingimportid
                    var query = new QueryExpression
                    {
                        EntityName = "appointment",
                        NoLock = true,
                        ColumnSet = new ColumnSet(false)
                    };

                    query.Criteria = new FilterExpression();
                    query.Criteria.AddCondition("avtex_meetingid", ConditionOperator.Equal, meetingImportId);
                    var data = service.RetrieveMultiple(query).Entities;

                    //if a single exact match is found, relate this contact to the appointment
                    if (data?.Count == 1)
                    {
                        tracingService.Trace($"found single matching meeting, setting avtex_originalmeeting");
                        updateContact["avtex_originalmeeting"] = new EntityReference("appointment", data[0].Id);
                        shouldUpdate = true;
                    }
                    else
                    {
                        tracingService.Trace($"Unable to find matching meeting. Results found: {data?.Count}");

                    }
                }


                var orgId = Guid.Empty;
                if (entity.Contains("avtex_organizationimportid"))
                {

                    var orgImportId = (string)entity["avtex_organizationimportid"];
                    var organization = GetOrgByImportId(service, orgImportId);

                    if (organization == null)
                    {
                        tracingService.Trace($"Cannot find organization with import id '{orgImportId}");
                    }
                    else
                    {
                        orgId = organization.Id;

                        updateContact["parentcustomerid"] = new EntityReference("account", organization.Id);
                        tracingService.Trace($"Setting contact record's 'parentcustomerid' field");
                        shouldUpdate = true;
                    }

                }

                if (shouldUpdate) //only update the contact if a meeting or org is found
                {
                    tracingService.Trace($"shouldUpdate true");
                    service.Update(updateContact);
                }

                if (orgId != Guid.Empty)
                {
                    CreateContactToOrgRecord(service, entity.Id, orgId);
                    tracingService.Trace($"Created Contact To Org record");
                }
            }
        }
        Entity GetOrgByImportId(IOrganizationService svc, string orgImportId)
        {
            var query = new QueryExpression
            {
                EntityName = "account",
                NoLock = true,
                ColumnSet = new ColumnSet(false)
            };

            query.Criteria = new FilterExpression();
            query.Criteria.AddCondition("avtex_organizationimportid", ConditionOperator.Equal, orgImportId);
            var data = svc.RetrieveMultiple(query).Entities;
            return data?.FirstOrDefault();
        }

        void CreateContactToOrgRecord(IOrganizationService svc, Guid contactId, Guid orgId)
        {
            var entity = new Entity("avtex_contacttoorganization");
            entity["avtex_name"] = " ";
            entity["avtex_contact"] = new EntityReference("contact", contactId);
            entity["avtex_organization"] = new EntityReference("account", orgId);
            svc.Create(entity);

        }
    }
}
