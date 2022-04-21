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

namespace Launch_WorkflowStep_Notification
{
    public class LaunchWorkflowstepNotificationActivity : CodeActivity
    {
        #region Input Parameters
        [Input("Flow Environment Variable (schema name)")]
        [RequiredArgument]
        public InArgument<string> FlowVariable { get; set; }

        #endregion


        protected override void Execute(CodeActivityContext executionContext)
        {
            ITracingService tracer = executionContext.GetExtension<ITracingService>();
            IWorkflowContext context = executionContext.GetExtension<IWorkflowContext>();
            IOrganizationServiceFactory serviceFactory = executionContext.GetExtension<IOrganizationServiceFactory>();
            IOrganizationService service = serviceFactory.CreateOrganizationService(context.UserId);

            try
            {
                // get value of environment variable
                string variableName = this.FlowVariable.Get(executionContext);
                string variableValue = "";

                if (!string.IsNullOrEmpty(variableName))
                {
                    FilterExpression filterDefinition = new FilterExpression();
                    filterDefinition.AddCondition("schemaname", ConditionOperator.Equal, variableName);
                    var definitionRecord = FetchMultipleRecords("environmentvariabledefinition", filterDefinition, new ColumnSet(new string[] { "defaultvalue" }), service).FirstOrDefault();
                    if (definitionRecord != null)
                    {
                        // get current value if available
                        FilterExpression filterValue = new FilterExpression();
                        filterValue.AddCondition("environmentvariabledefinitionid", ConditionOperator.Equal, definitionRecord.Id);
                        var valueRecord = FetchMultipleRecords("environmentvariablevalue", filterValue, new ColumnSet(new string[] { "value" }), service).FirstOrDefault();
                        if (valueRecord != null)
                        {
                            variableValue = valueRecord.GetAttributeValue<string>("value");
                        }
                        if (string.IsNullOrEmpty(variableValue))
                        {
                            variableValue = definitionRecord.GetAttributeValue<string>("defaultvalue");
                        }
                    }
                    if (!string.IsNullOrEmpty(variableValue))
                    {
                        // get teamId
                        FilterExpression filterTeam = new FilterExpression();
                        filterTeam.AddCondition("name", ConditionOperator.Equal, "DRIVe - Contracting Officer");
                        var teamRecord = FetchMultipleRecords("team", filterTeam, new ColumnSet(false), service).FirstOrDefault();
                        if (teamRecord != null)
                        {
                            Guid teamId = teamRecord.Id;
                            // Create object to serialize
                            string payload = "{\"entityId\":\"" + context.PrimaryEntityId.ToString()+ "\",\"teamId\":\""+teamId.ToString()+"\"}";
                            tracer.Trace(payload);
                            HttpWebRequest flowRequest = (HttpWebRequest)WebRequest.Create(variableValue);
                            flowRequest.Method = "POST";
                            flowRequest.ContentType = "application/json";
                            flowRequest.ContentLength = payload.Length;
                            flowRequest.UserAgent = "Mozilla/5.0 (compatible; MSIE 9.0; Windows NT 6.1; WOW64; Trident/5.0)";
                            flowRequest.AllowAutoRedirect = false;
                            Stream flowStream = flowRequest.GetRequestStream();
                            byte[] flowInput = Encoding.UTF8.GetBytes(payload);
                            flowStream.Write(flowInput, 0, flowInput.Length);
                            flowStream.Close();
                            WebResponse flowResponse = flowRequest.GetResponse();
                            flowResponse.Close();
                            tracer.Trace(flowResponse.ToString());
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


        #endregion
    }
}