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
    public class deleteContactReferralSources : CodeActivity
    {
        [Input("Contact")]
        [RequiredArgument]
        [ReferenceTarget("contact")]
        public InArgument<EntityReference> contact { get; set; }
      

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
                if (this.contact.Get(executionContext) != null)
                {


                    QueryExpression query = new QueryExpression("avtex_referralsource");
                    query.NoLock = true;
                    query.ColumnSet = new ColumnSet("avtex_referralsourceid");
                    query.Criteria.AddCondition("avtex_contact", ConditionOperator.Equal, this.contact.Get(executionContext).Id);

                    EntityCollection referrals = service.RetrieveMultiple(query);
                    tracingService.Trace("Count referrals Records " + referrals.Entities.Count.ToString());

                    if (referrals != null)
                    {
                        if (referrals.Entities.Count > 0)
                        {
                           
                            foreach (Entity referral in referrals.Entities)
                            {
                                service.Delete("avtex_referralsource", referral.Id);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new InvalidPluginExecutionException("An error occurred in deleteContactReferralSources workflow assembly.", ex);

            }
        }


    }
}
