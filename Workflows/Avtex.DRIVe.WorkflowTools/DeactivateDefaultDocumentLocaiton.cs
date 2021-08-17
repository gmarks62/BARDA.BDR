

using System;
using System.Collections.Generic;using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Activities;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Workflow;
using Microsoft.Crm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata.Query;
using Microsoft.Xrm.Sdk.Query;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Avtex.DRIVe.WorkflowTools;

namespace Avtex.DRIVe.WorkflowTools
{
    public class DeactivateDefaultDocumentLocation : CodeActivity
    {
        #region "Input/Output"
        [RequiredArgument]
        [Input("Entity logical name")]
        public InArgument<string> RegardingEntityName { get; set; }

        [RequiredArgument]
        [Input("Record GUID")]
        public InArgument<string> RecordID { get; set; }

        #endregion


        protected override void Execute(CodeActivityContext executionContext)
        {
            string entityName = this.RegardingEntityName.Get(executionContext);
            string recordId = this.RecordID.Get(executionContext);

            Common objCommon = new Common(executionContext);
            objCommon.tracingService.Trace("entityName: " + entityName);
            objCommon.tracingService.Trace("recordId: " + recordId);
            string fetch = @"<fetch mapping='logical' distinct='true'>
 <entity name='sharepointdocumentlocation'>
    <attribute name='sharepointdocumentlocationid' />
    <attribute name='relativeurl' />
    <attribute name='regardingobjectid' />
    <order attribute='name' descending='false' />
    <filter type='and'>
      <condition attribute='regardingobjectid' operator='eq' uitype='" + entityName + @"' value='" + recordId + @"' />
      <condition attribute='createdbyname' operator='like' value='SYSTEM%' />
    </filter>
  </entity>
</fetch> ";



            var result = objCommon.service.RetrieveMultiple(new FetchExpression(fetch));
            if (result.Entities != null)
            {
                foreach (Entity docLocation in result.Entities)
                {
                    deactivateRecord(docLocation, objCommon.service);
                }

            }
        }

        private void deactivateRecord(Entity docLocation, IOrganizationService crmservice)
        {
            try
            {

                SetStateRequest objSetStateRequest = new SetStateRequest()
                {
                    EntityMoniker = new EntityReference(docLocation.LogicalName, docLocation.Id),
                    State = new OptionSetValue(1),
                    Status = new OptionSetValue(2),
                };
                crmservice.Execute(objSetStateRequest);
            }
            catch (System.Exception ex)
            {
                throw new InvalidPluginExecutionException("Error deactivating document location: " + ex.ToString());
            }
        }
    }
}

