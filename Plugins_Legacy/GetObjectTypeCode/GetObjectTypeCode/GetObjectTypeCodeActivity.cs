using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Workflow;
using System;
using System.Activities;

namespace GetObjectTypeCode
{
    public class GetObjectTypeCodeActivity : CodeActivity
    {
        #region parameters

        [Input("Entity Name")]
        [RequiredArgument]
        public InArgument<string> EntityName { get; set; }

        [Output("Object Type Code")]
        public OutArgument<int> ObjectTypeCode { get; set; }

        #endregion

        protected override void Execute(CodeActivityContext executionContext)
        {
            ITracingService tracer = executionContext.GetExtension<ITracingService>();
            IWorkflowContext context = executionContext.GetExtension<IWorkflowContext>();
            IOrganizationServiceFactory serviceFactory = executionContext.GetExtension<IOrganizationServiceFactory>();
            IOrganizationService service = serviceFactory.CreateOrganizationService(context.UserId);

            try
            {
                RetrieveEntityResponse entityResponse = new RetrieveEntityResponse();
                RetrieveEntityRequest entityRequest = new RetrieveEntityRequest();
                entityRequest.LogicalName = this.EntityName.Get(executionContext); ;
                tracer.Trace("Entity Name received: {0}", entityRequest.LogicalName);
                entityRequest.EntityFilters = EntityFilters.Entity;
                entityRequest.RetrieveAsIfPublished = false;
                entityResponse = (RetrieveEntityResponse)service.Execute(entityRequest);
                this.ObjectTypeCode.Set(executionContext, entityResponse.EntityMetadata.ObjectTypeCode.Value);
                tracer.Trace("OTC found: {0}", this.ObjectTypeCode.Get(executionContext));
            }
            catch (Exception e)
            {
                throw new InvalidPluginExecutionException(e.Message);
            }
        }
    }
}