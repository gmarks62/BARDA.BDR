
using System;
using System.Activities;
using System.Collections;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Query;
using Microsoft.Xrm.Sdk.Workflow;
using Microsoft.Crm.Sdk.Messages;
using System.Collections.Generic;
using System.Text;
using System.Net;
using Microsoft.Xrm.Sdk.Metadata;

namespace Avtex.DRIVe.WorkflowTools
{
    public class RunWorkflowRelatedActivity : CodeActivity
    {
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
                if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is Entity && context.Depth <= 1 && this.workflowToRun.Get(executionContext) != null)
                {
                    Guid mainRecId = ((Entity)context.InputParameters["Target"]).Id;

                    EntityCollection relatedRecords = fetchRelatedRecords(service, mainRecId.ToString(), ((Entity)context.InputParameters["Target"]).LogicalName, tracingService, this.relatedEntityName.Get(executionContext), this.filter.Get(executionContext));
                    if (relatedRecords != null)
                    {
                        int count = relatedRecords.Entities.Count;

                        if (relatedRecords.Entities.Count > 0)
                        {
                            tracingService.Trace("There are " + relatedRecords.Entities.Count.ToString() + " records to run workflow");
                            int length = relatedRecords.Entities.Count;
                            if (relatedRecords.Entities.Count > this.maxCount.Get(executionContext))
                            {
                                length = this.maxCount.Get(executionContext);
                                this.needNextBatch.Set(executionContext, true);
                            }
                            else
                            {
                                this.needNextBatch.Set(executionContext, false);
                            }
                            for (int i = 0; i < length; i++)
                            {
                                Entity recordToRun = service.Retrieve(relatedRecords[i].LogicalName, relatedRecords[i].Id, new ColumnSet("createdon"));
                                ExecuteWorkflowRequest request = new Microsoft.Crm.Sdk.Messages.ExecuteWorkflowRequest()
                                {
                                    WorkflowId = this.workflowToRun.Get(executionContext).Id,
                                    EntityId = recordToRun.Id
                                };
                                service.Execute(request);
                            }

                        }
                        else
                        {
                            this.needNextBatch.Set(executionContext, false);
                        }
                    }
                    else
                    {
                        this.needNextBatch.Set(executionContext, false);
                    }
                }
                else
                {
                    this.needNextBatch.Set(executionContext, false);
                }
            }
            catch (Exception ex)
            {
                throw new InvalidPluginExecutionException("Error: " + ex);
            }
            return;
        }

        private EntityCollection fetchRelatedRecords(IOrganizationService service, string parentId, string parentEntityName, ITracingService tracing, string entityName, string filter)
        {
            string fetch = @"<fetch mapping='logical'>
                             <entity name='" + entityName + @"'>
    <attribute name='activityid' />
    <order attribute='createdon' descending='false' />
     <filter type='and'>'" + filter + @"'
      <condition attribute='regardingobjectid' operator='eq' uitype='" + parentEntityName + @"' value='" + parentId + @"' />
    </filter>
  </entity>
</fetch>";

            var result = service.RetrieveMultiple(new FetchExpression(fetch));
            if (result.Entities != null)
            {
                tracing.Trace("result not null");
                tracing.Trace(result.Entities.Count.ToString());
                if (result.Entities.Count <= 0)
                {
                    return null;
                }

                return result;
            }
            else
            {
                return null;
            }

        }

        #region Input/Output Parameters


        [Input("Child workflow")]
        [RequiredArgument]
        [ReferenceTarget("workflow")]
        public InArgument<EntityReference> workflowToRun { get; set; }

        [Input("Activity Entity Logical Name")]
        [RequiredArgument]
        public InArgument<string> relatedEntityName { get; set; }

        [Input("Fetch XML Filter on activity")]
        [RequiredArgument]
        public InArgument<string> filter { get; set; }

        [Input("Maximum no. of records to run")]
        [RequiredArgument]
        public InArgument<int> maxCount { get; set; }

        [Output("Need to run next batch?")]
        public OutArgument<bool> needNextBatch { get; set; }
        #endregion
    }
}

