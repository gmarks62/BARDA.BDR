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
     * This plugin is triggered when an Organization is created by a Portal user.
     * The purpose is to create a relationship between the new Organization and the Portal user, to allow them to see/editor this Org.
     */
    public class LinkNewPortalOrgToContact : IPlugin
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

                if(entity.LogicalName != "account")
                {
                    tracingService.Trace($"Entity must be 'account'");
                    return;
                }

                if (!entity.Contains("av_portalcreatedorg"))
                {
                    tracingService.Trace($"Error: Cannot find 'portal created org' (av_portalcreatedorg) field");
                    return;
                }

                if (!entity.Contains("primarycontactid"))
                {
                    tracingService.Trace($"Error: Cannot find primary contact");
                    return;
                }

                var portalcreatedorg = (bool)entity["av_portalcreatedorg"];

                if(!portalcreatedorg)
                {
                    tracingService.Trace($"Portal created org is false.");
                    return;
                }

                var contactId = ((EntityReference)entity["primarycontactid"]).Id;
                var accountReference = new EntityReference("account", entity.Id);
                var relationship = new Relationship("avtex_contact_account_c2org");
                var referenceCollection = new EntityReferenceCollection
                {
                    accountReference
                };
                service.Associate("contact", contactId, relationship, referenceCollection);
                tracingService.Trace($"Creating relationship from Contact to Organization (avtex_contact_account_c2org) '{entity.Id}'");
            }
        }
    }
}
