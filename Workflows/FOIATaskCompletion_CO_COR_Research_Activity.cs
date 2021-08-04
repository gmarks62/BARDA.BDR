using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Workflow;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Activities;
using System.Collections.Generic;
using Microsoft.Xrm.Sdk.Messages;
using System.Linq;

namespace FOIATaskCompletion_CO_COR_Research
{
    public class FOIATaskCompletion_CO_COR_Research_Activity : CodeActivity
    {
        protected override void Execute(CodeActivityContext executionContext)
        {
            // Called by: "FOIA Task - Set Task Completed On Request" on task completion
            //
            ITracingService tracer = executionContext.GetExtension<ITracingService>();
            IWorkflowContext context = executionContext.GetExtension<IWorkflowContext>();
            IOrganizationServiceFactory serviceFactory = executionContext.GetExtension<IOrganizationServiceFactory>();
            IOrganizationService service = serviceFactory.CreateOrganizationService(context.UserId);

            try
            {
                Entity entity = service.Retrieve(context.PrimaryEntityName, context.PrimaryEntityId, new ColumnSet(new string[] { "regardingobjectid", "avtex_stage", "avtex_stagerole" }));
                if ((entity.GetAttributeValue<string>("avtex_stage") == "CO/COR Research" && entity.GetAttributeValue<string>("avtex_stagerole") == "CO") 
                    || (entity.GetAttributeValue<string>("avtex_stage") == "CO/COR Research" && entity.GetAttributeValue<string>("avtex_stagerole") == "COR"))
                {
                    tracer.Trace("Verifying completion, role: {0}", entity.GetAttributeValue<string>("avtex_stagerole"));
                    // Get ALL FOIA Tasks for the current stage
                    FilterExpression filterTasks = new FilterExpression();
                    filterTasks.AddCondition("regardingobjectid", ConditionOperator.Equal, entity.GetAttributeValue<EntityReference>("regardingobjectid").Id);
                    filterTasks.AddCondition("avtex_stage", ConditionOperator.Equal, entity.GetAttributeValue<string>("avtex_stage"));
                    filterTasks.AddCondition("avtex_stagerole", ConditionOperator.Equal, entity.GetAttributeValue<string>("avtex_stagerole"));
                    filterTasks.AddCondition("activityid", ConditionOperator.NotEqual, context.PrimaryEntityId);
                    bool allCompleted = true; // in case only one is available
                    var additionalTasks = FetchMultipleRecords(context.PrimaryEntityName, filterTasks, new ColumnSet(new string[] { "statuscode" }), service);
                    if (additionalTasks.Count > 0)
                    {
                        foreach(Entity singleTask in additionalTasks)
                        {
                            if (singleTask.GetAttributeValue<OptionSetValue>("statuscode").Value != 2)
                            {
                                // at least 1 is not completed
                                allCompleted = false;
                                break;
                            }
                        }
                    }
                    if (allCompleted)
                    {
                        Entity updateFOIARequest = new Entity("avtex_foiarequest");
                        updateFOIARequest.Id = entity.GetAttributeValue<EntityReference>("regardingobjectid").Id;
                        switch (entity.GetAttributeValue<string>("avtex_stagerole"))
                        {
                            case "CO":
                                updateFOIARequest["avtex_coresearchcomplete"] = true;
                                break;
                            case "COR":
                                updateFOIARequest["avtex_corresearchcomplete"] = true;
                                break;
                        }
                        service.Update(updateFOIARequest);
                        tracer.Trace("Updated FOIA Request - All tasks completed");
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
            try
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
                return fetchedRecords;
            }
            catch (Exception e)
            {
                //tracer.Trace("FetchMultipleRecords BOMBED, no retrieveResponse created: " + e.Message);
                throw new Exception(e.Message);
            }
        }
        #endregion
    }
}