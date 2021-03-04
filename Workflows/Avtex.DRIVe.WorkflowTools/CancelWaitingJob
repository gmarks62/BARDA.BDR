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
using System.Linq;

namespace Avtex.DRIVe.WorkflowTools
{
    public class CancelWaitingJob : CodeActivity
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
               

                    //Guid mainRecId = ((Entity)context.InputParameters["Target"]).Id;
                    String _RecordURL = this.recordURL.Get(executionContext);

                    if (_RecordURL == null || _RecordURL == "")
                    {
                        return;
                    }
                  
                    string[] urlParts = _RecordURL.Split("?".ToArray());
                    string[] urlParams = urlParts[1].Split("&".ToCharArray());

                    string ID = urlParams[1].Replace("id=", "");

                    EntityCollection relatedRecords = fetchRelatedRecords(service, ID, tracingService, this.entityName.Get(executionContext), this.jobName.Get(executionContext));
                        if (relatedRecords != null)
                        {
                            int count = relatedRecords.Entities.Count;

                            if (relatedRecords.Entities.Count > 0)
                            {
                                tracingService.Trace("There are " + relatedRecords.Entities.Count.ToString() + " records to run workflow");
                                int length = relatedRecords.Entities.Count;
                          //  throw new InvalidPluginExecutionException("stop");
                            for (int i = 0; i < length; i++)
                                {
                                    Entity recordToRun = service.Retrieve(relatedRecords[i].LogicalName, relatedRecords[i].Id, new ColumnSet("createdon"));
                                    Entity operation = new Entity("asyncoperation")
                                    {
                                        Id = relatedRecords[i].Id
                                    };

                                    operation["statecode"] = new OptionSetValue(3);
                                    operation["statuscode"] = new OptionSetValue(32);

                                    service.Update(operation);
                                }

                            }
                        }
                    
                
            }
            catch (Exception ex)
            {
                throw new InvalidPluginExecutionException("Error: " + ex);
            }
            return;
        }

        private EntityCollection fetchRelatedRecords(IOrganizationService service, string parentId, ITracingService tracing,string entityLogicalName, string asyncJobName)
        {
            string fetch = @"<fetch mapping='logical'>
                             <entity name='asyncoperation'>
    <attribute name='asyncoperationid' />
    <order attribute='createdon' descending='false' />
     <filter type='and'>
        <condition attribute='statuscode' operator='eq' value='10' />
        <condition attribute = 'name' operator= 'eq' value = '"+ asyncJobName+@"' />
        <condition attribute='regardingobjectid' operator='eq' uitype='"+entityLogicalName+@"' value='" + parentId + @"' />
    </filter>
  </entity>
</fetch>";
            tracing.Trace(fetch);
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
        [Input("Job Name")]
        [RequiredArgument]
        public InArgument<string> jobName { get; set; }

        [Input("Entity logical name")]
        [RequiredArgument]
        public InArgument<string> entityName { get; set; }

        [Input("Regarding Object URL")]
        [RequiredArgument]
        public InArgument<string> recordURL { get; set; }
        #endregion
    }
}

