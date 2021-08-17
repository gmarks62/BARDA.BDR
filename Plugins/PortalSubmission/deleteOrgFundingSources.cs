using System;
using System.Collections;
using System.Activities;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Query;
using Microsoft.Xrm.Sdk.Workflow;
using Microsoft.Crm.Sdk.Messages;
using System.Collections.Generic;
using System.Text;
using System.Security.Cryptography;
using Microsoft.Xrm.Sdk.Metadata;
using System.Globalization;

namespace PortalSubmission
{
    public class deleteOrgFundingSources : CodeActivity
    {
        [Input("Organization")]
        [RequiredArgument]
        [ReferenceTarget("account")]
        public InArgument<EntityReference> organization { get; set; }


        protected override void Execute(CodeActivityContext executionContext)
        {
            try
            {


                ITracingService tracingService = executionContext.GetExtension<ITracingService>();
                //Create the context
                IWorkflowContext context = executionContext.GetExtension<IWorkflowContext>();
                IOrganizationServiceFactory serviceFactory = executionContext.GetExtension<IOrganizationServiceFactory>();
                IOrganizationService service = serviceFactory.CreateOrganizationService(context.UserId);
                tracingService.Trace("");
                if (this.organization.Get(executionContext) != null)
                {


                    QueryExpression query = new QueryExpression("avtex_existingfederalfunding");
                    query.NoLock = true;
                    query.ColumnSet = new ColumnSet("avtex_existingfederalfundingid");
                    query.Criteria.AddCondition("avtex_organizationid", ConditionOperator.Equal, this.organization.Get(executionContext).Id);

                    EntityCollection fundinSources = service.RetrieveMultiple(query);
                    tracingService.Trace("Count funding sources " + fundinSources.Entities.Count.ToString());

                    if (fundinSources != null)
                    {
                        if (fundinSources.Entities.Count > 0)
                        {

                            foreach (Entity fundingSource in fundinSources.Entities)
                            {
                                service.Delete("avtex_existingfederalfunding", fundingSource.Id);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new InvalidPluginExecutionException("An error occurred in deleteOrgFundingSources workflow assembly.", ex);

            }
        }


    }
}
