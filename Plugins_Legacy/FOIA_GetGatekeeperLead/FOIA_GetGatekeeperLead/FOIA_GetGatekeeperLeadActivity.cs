using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Query;
using Microsoft.Xrm.Sdk.Workflow;
using System;
using System.Activities;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;

namespace FOIA_GetGatekeeperLead
{
    public class FOIA_GetGatekeeperLeadActivity : CodeActivity
    {
        #region Input Parameters        
        [Input("Default Gatekeeper Lead ID")]
        [ReferenceTarget("avtex_defaultGatekeeperLeadID")]
        [RequiredArgument]
        public InArgument<string> DefaultGatekeeperLeadID { get; set; }

        [Output("Lead Email")]
        public OutArgument<string> LeadEmail { get; set; }

        #endregion

        protected override void Execute(CodeActivityContext executionContext)
        {
            ITracingService tracer = executionContext.GetExtension<ITracingService>();
            IWorkflowContext context = executionContext.GetExtension<IWorkflowContext>();
            IOrganizationServiceFactory serviceFactory = executionContext.GetExtension<IOrganizationServiceFactory>();
            IOrganizationService service = serviceFactory.CreateOrganizationService(context.UserId);

            try
            {
                String defaultGatekeeperLeadID = this.DefaultGatekeeperLeadID.Get(executionContext);

                if (!String.IsNullOrEmpty(defaultGatekeeperLeadID))
                {
                    
                    String internalEmailAddress = "";

                    tracer.Trace("Default Gatekeeper Lead ID: " + defaultGatekeeperLeadID);

                    if (!string.IsNullOrEmpty(defaultGatekeeperLeadID))
                    {
                        FilterExpression filterDefinition = new FilterExpression();
                        filterDefinition.AddCondition("fullname", ConditionOperator.Equal, defaultGatekeeperLeadID);
                        var userRecord = FetchMultipleRecords("systemuser", filterDefinition, new ColumnSet(new string[] { "internalemailaddress" }), service).FirstOrDefault();

                        if (userRecord != null)
                        {
                            tracer.Trace("systemuser record was found");
                            internalEmailAddress = userRecord.GetAttributeValue<string>("internalemailaddress");
                            tracer.Trace("internal email address is " + internalEmailAddress);
                        }
                        else
                            tracer.Trace("systemuser record not found");
                    }

                    LeadEmail.Set(executionContext, internalEmailAddress);
                }
            }
            catch (Exception e)
            {
                throw new InvalidPluginExecutionException(e.Message);
            }        
        }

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
    }
}
