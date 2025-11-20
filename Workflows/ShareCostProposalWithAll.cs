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

namespace ShareCostProposalWithAll
{
    public class ShareCostProposalWithAllActivity : CodeActivity
    {
        protected override void Execute(CodeActivityContext executionContext)
        {
            ITracingService tracer = executionContext.GetExtension<ITracingService>();
            IWorkflowContext context = executionContext.GetExtension<IWorkflowContext>();
            IOrganizationServiceFactory serviceFactory = executionContext.GetExtension<IOrganizationServiceFactory>();
            IOrganizationService service = serviceFactory.CreateOrganizationService(context.UserId);

            try
            {
                Entity entity = service.Retrieve(context.PrimaryEntityName, context.PrimaryEntityId, new ColumnSet(new string[] { "av_submissionid" }));
                if ((!entity.Contains("av_submissionid") ? false : entity["av_submissionid"] != null))
                {
                    string attributeValue = "";
                    FilterExpression filterExpression = new FilterExpression();
                    filterExpression.AddCondition("schemaname", ConditionOperator.Equal, new object[] { "avtex_IGCE_Document_Finder_Flow_Url" });
                    Entity entity1 = this.FetchMultipleRecords("environmentvariabledefinition", filterExpression, new ColumnSet(new string[] { "defaultvalue" }), service).FirstOrDefault<Entity>();
                    if (entity1 != null)
                    {
                        FilterExpression filterExpression1 = new FilterExpression();
                        filterExpression1.AddCondition("environmentvariabledefinitionid", ConditionOperator.Equal, new object[] { entity1.Id });
                        Entity entity2 = this.FetchMultipleRecords("environmentvariablevalue", filterExpression1, new ColumnSet(new string[] { "value" }), service).FirstOrDefault<Entity>();
                        if (entity2 != null)
                        {
                            attributeValue = entity2.GetAttributeValue<string>("value");
                        }
                        if (string.IsNullOrEmpty(attributeValue))
                        {
                            attributeValue = entity1.GetAttributeValue<string>("defaultvalue");
                        }
                    }
                    if (!string.IsNullOrEmpty(attributeValue))
                    {
                        Guid id = entity.GetAttributeValue<EntityReference>("av_submissionid").Id;
                        string str = string.Concat("{\"SubmissionId\":\"", id.ToString(), "\"}");
                        tracer.Trace(str, Array.Empty<object>());
                        HttpWebRequest length = (HttpWebRequest)WebRequest.Create(attributeValue);
                        length.Method = "POST";
                        length.ContentType = "application/json";
                        length.ContentLength = (long)str.Length;
                        length.UserAgent = "Mozilla/5.0 (compatible; MSIE 9.0; Windows NT 6.1; WOW64; Trident/5.0)";
                        length.AllowAutoRedirect = false;
                        Stream requestStream = length.GetRequestStream();
                        byte[] bytes = Encoding.UTF8.GetBytes(str);
                        requestStream.Write(bytes, 0, (int)bytes.Length);
                        requestStream.Close();
                        WebResponse response = length.GetResponse();
                        Stream responseStream = response.GetResponseStream();
                        StreamReader streamReader = new StreamReader(responseStream, Encoding.GetEncoding("utf-8"));
                        char[] chrArray = new char[256];
                        int num = streamReader.Read(chrArray, 0, 256);
                        StringBuilder stringBuilder = new StringBuilder();
                        string str1 = "";
                        while (num > 0)
                        {
                            stringBuilder.Append(new string(chrArray, 0, num));
                            num = streamReader.Read(chrArray, 0, 256);
                        }
                        str1 = stringBuilder.ToString();
                        streamReader.Close();
                        response.Close();
                        tracer.Trace(str1, Array.Empty<object>());
                        if (str1.IndexOf("true") != -1)
                        {
                            tracer.Trace("At least one IGCE Document found", Array.Empty<object>());
                            FilterExpression filterExpression2 = new FilterExpression();
                            filterExpression2.AddCondition("name", ConditionOperator.Equal, new object[] { "Reviewer" });
                            Entity entity3 = this.FetchMultipleRecords("connectionrole", filterExpression2, new ColumnSet(false), service).FirstOrDefault<Entity>();
                            FilterExpression filterExpression3 = new FilterExpression();
                            filterExpression3.AddCondition("statecode", ConditionOperator.Equal, new object[] { 0 });
                            filterExpression3.AddCondition("avtex_submissionid", ConditionOperator.Equal, new object[] { entity.GetAttributeValue<EntityReference>("av_submissionid").Id });
                            List<Entity> entities = this.FetchMultipleRecords("avtex_costproposal", filterExpression3, new ColumnSet(false), service);
                            tracer.Trace("Cost Proposal header fetched", Array.Empty<object>());
                            FilterExpression filterExpression4 = new FilterExpression();
                            filterExpression4.AddCondition("statecode", ConditionOperator.Equal, new object[] { 0 });
                            filterExpression4.AddCondition("av_submissionid", ConditionOperator.Equal, new object[] { entity.GetAttributeValue<EntityReference>("av_submissionid").Id });
                            List<Entity> entities1 = this.FetchMultipleRecords("av_workflowstepassignment", filterExpression4, new ColumnSet(new string[] { "av_assignedtouserid" }), service);
                            tracer.Trace("Reviewers fetched", Array.Empty<object>());
                            foreach (Entity entity4 in entities)
                            {
                                foreach (Entity entity5 in entities1)
                                {
                                    bool flag = false;
                                    FilterExpression filterExpression5 = new FilterExpression();
                                    filterExpression5.AddCondition("record1id", ConditionOperator.Equal, new object[] { entity4.Id });
                                    filterExpression5.AddCondition("record2id", ConditionOperator.Equal, new object[] { entity5.GetAttributeValue<EntityReference>("av_assignedtouserid").Id });
                                    if (entity3 != null)
                                    {
                                        filterExpression5.AddCondition("record2roleid", ConditionOperator.Equal, new object[] { entity3.Id });
                                    }
                                    if (this.FetchMultipleRecords("connection", filterExpression5, new ColumnSet(false), service).FirstOrDefault<Entity>() != null)
                                    {
                                        flag = true;
                                    }
                                    if (!flag)
                                    {
                                        Entity entityReference = new Entity("connection");
                                        entityReference["record1id"] = new EntityReference()
                                        {
                                            LogicalName = entity4.LogicalName,
                                            Id = entity4.Id
                                        };
                                        entityReference["record2id"] = new EntityReference()
                                        {
                                            LogicalName = "systemuser",
                                            Id = entity5.GetAttributeValue<EntityReference>("av_assignedtouserid").Id
                                        };
                                        if (entity3 != null)
                                        {
                                            entityReference["record2roleid"] = new EntityReference()
                                            {
                                                LogicalName = entity3.LogicalName,
                                                Id = entity3.Id
                                            };
                                        }
                                        service.Create(entityReference);
                                    }
                                }
                                tracer.Trace("Reviewers can access Cost Proposal now", Array.Empty<object>());
                            }
                        }
                    }
                }
            }
            catch (Exception exception)
            {
                throw new InvalidPluginExecutionException(exception.Message);
            }
        }

        public List<Entity> FetchMultipleRecords(string entityName, FilterExpression filter, ColumnSet columnset, IOrganizationService crmService)
        {
            List<Entity> entities = new List<Entity>();
            if (!string.IsNullOrEmpty(entityName))
            {
                RetrieveMultipleRequest retrieveMultipleRequest = new RetrieveMultipleRequest();
                QueryExpression queryExpression = new QueryExpression()
                {
                    EntityName = entityName,
                    ColumnSet = columnset,
                    Criteria = filter,
                    NoLock = true
                };
                retrieveMultipleRequest.Query = queryExpression;
                RetrieveMultipleResponse retrieveMultipleResponse = (RetrieveMultipleResponse)crmService.Execute(retrieveMultipleRequest);
                entities = retrieveMultipleResponse.EntityCollection.Entities.ToList<Entity>();
            }
            return entities;
        }
    }
}