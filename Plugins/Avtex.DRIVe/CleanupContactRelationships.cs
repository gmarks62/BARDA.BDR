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
    /*
     * This plugin should run on update of a avtex_contacttoorganization record
     * When a contact chooses the Organization to link to:
     * 1. Query for all of the Organizations that have the same @domain as the approved email on the record
     * 2. For each Organization found (that is not the org they chose), remove the relationship between the Contact and Organization
     * This is used to clean up the Contact relationships that were created to allow them to link to orgs.
     */
    public class CleanupContactRelationships : IPlugin
    {
        public void Execute(IServiceProvider serviceProvider)
        {
            var tracingService = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
            var context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
            IOrganizationServiceFactory serviceFactory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            IOrganizationService service = serviceFactory.CreateOrganizationService(context.UserId);

            if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is Entity entity)
            {
                tracingService.Trace($"Begin Execution");

                if(context.Depth > 1)
                {
                    tracingService.Trace($"Depth is {context.Depth}. exiting");
                    return;
                }

                tracingService.Trace($"Depth: {context.Depth}");

                if(entity.LogicalName != "avtex_contacttoorganization")
                {
                    tracingService.Trace($"Entity must be 'avtex_contacttoorganization'");
                    return;
                }

                var preImage = (context.PreEntityImages != null && context.PreEntityImages.Contains("preimage")) ? context.PreEntityImages["preimage"] : null;

                if (preImage == null)
                {
                    tracingService.Trace($"Error: Cannot find pre-image");
                    return;
                }

                if (!preImage.Contains("avtex_contact"))
                {
                    tracingService.Trace($"Error: Cannot find Contact EntityRef in pre-image");
                    return;
                }

                if (!entity.Contains("avtex_emailaddressapproved"))
                {
                    tracingService.Trace($"Error: Cannot find email address approved field");
                    return;
                }

                if (!preImage.Contains("avtex_emailaddress"))
                {
                    tracingService.Trace($"Error: Cannot find email address in preimage");
                    return;
                }

                var contact = (EntityReference)preImage["avtex_contact"];
                var contactId = contact.Id;
                var contactEmail = (string)preImage["avtex_emailaddress"];
                var selectedOrganization = (EntityReference)entity["avtex_organization"];
                var emailIsApproved = (bool)entity["avtex_emailaddressapproved"];

                tracingService.Trace($"Pre-image Contact ID: {contactId}");
                tracingService.Trace($"Pre-image Email: {contactEmail}");
                tracingService.Trace($"Entity Organization: {selectedOrganization.Id}");

                if (!emailIsApproved)
                {
                    tracingService.Trace($"Error: Email address is not approved");
                    return;
                }

                var splitEmail = contactEmail.Split('@');
                if(splitEmail.Length != 2)
                {
                    tracingService.Trace($"Error: Unable to split email {contactEmail}");

                }

                var emailDomain = $"@{splitEmail[1]}"; //e.g. "@contoso.com"

                /*
                var query = new QueryExpression
                {
                    EntityName = "account",
                    NoLock = true,
                    ColumnSet = new ColumnSet(true)//@TODO make false
                };

                tracingService.Trace($"Searching organizations for %{emailDomain}%");

                query.Criteria = new FilterExpression();
                query.Criteria.AddCondition("avtex_emailaddressrollup", ConditionOperator.Like, $"%{emailDomain}%");
                var data = service.RetrieveMultiple(query).Entities;

                var relationshipCount = 0;
                foreach(var record in data)
                {
                    var accountReference = new EntityReference("account", record.Id);
                    var relationship = new Relationship("contact_customer_accounts");
                    var referenceCollection = new EntityReferenceCollection
                    {
                        accountReference
                    };
                    service.Associate("contact", contactId, relationship, referenceCollection);
                    tracingService.Trace($"Creating relationship to Organization '{record.Id}'");
                    relationshipCount++;
                }
                tracingService.Trace($"Created {relationshipCount} relationships.");
                */
            }
        }
    }
}
