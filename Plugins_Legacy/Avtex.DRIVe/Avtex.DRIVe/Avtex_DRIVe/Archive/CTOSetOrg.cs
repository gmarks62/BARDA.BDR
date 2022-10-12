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
    //DEPRECATED
    public class CTOSetOrg : IPlugin
    {
        public void Execute(IServiceProvider serviceProvider)
        {
            /*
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

                if(!entity.Contains("avtex_selectedorgid"))
                {
                    tracingService.Trace($"Record does not contain the selected org id (avtex_selectedorgid)");
                    return;
                }

                var selectedOrgId = (string)entity["avtex_selectedorgid"];
                var orgGuid = Guid.Empty;
                Guid.TryParse(selectedOrgId, out orgGuid);
                if(orgGuid == Guid.Empty)
                {
                    tracingService.Trace($"Unable to parse specified org id '{selectedOrgId}'");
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

                if (preImage.Contains("avtex_organization"))
                {
                    tracingService.Trace($"Error: pre-image already contains an Organization. exiting");
                    return;
                }

                var contact = (EntityReference)preImage["avtex_contact"];
                var contactId = contact.Id;

                tracingService.Trace($"pre-image contact id: {contactId}");

                var accountReference = new EntityReference("account", orgGuid);

                entity["avtex_organization"] = accountReference;
                try
                {
                    service.Update(entity);
                    tracingService.Trace($"CTO updated");

                    var relationship = new Relationship("contact_customer_accounts");
                    var referenceCollection = new EntityReferenceCollection
                    {
                        accountReference
                    };

                    service.Associate("contact", contactId, relationship, referenceCollection);
                    tracingService.Trace($"relationship created");
                }
                catch (Exception ex)
                {
                    tracingService.Trace($"Unable to update CTO: {ex.Message}");
                }
            }
            */
        }
    }
}
