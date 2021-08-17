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
    public class GetDocumentLocationRelativeURL : CodeActivity
    {
        #region "Input/Output"
        [RequiredArgument]
        [Input("Entity logical name")]
        public InArgument<string> RegardingEntityName { get; set; }

        [RequiredArgument]
        [Input("Record GUID")]
        public InArgument<string> RecordID { get; set; }

        [Output("Relative URL")]
        public OutArgument<string> RelativeURL { get; set; }
        #endregion


        protected override void Execute(CodeActivityContext executionContext)
        {
            string entityName = this.RegardingEntityName.Get(executionContext);
            string recordId = this.RecordID.Get(executionContext);

            Common objCommon = new Common(executionContext);
            string fetch = @"<fetch mapping='logical' distinct='true'>
 <entity name='sharepointdocumentlocation'>
    <attribute name='name' />
    <attribute name='relativeurl' />
    <attribute name='regardingobjectid' />
    <order attribute='name' descending='false' />
    <filter type='and'>
      <condition attribute='regardingobjectid' operator='eq' uitype='"+ entityName+@"' value='"+ recordId+@"' />
    </filter>
  </entity>
</fetch> ";


            string url = "";
            var result = objCommon.service.RetrieveMultiple(new FetchExpression(fetch));
            if (result.Entities != null)
            {
                if (result.Entities.Count > 0)
                {
                    url = result.Entities[0].Contains("relativeurl") && result.Entities[0]["relativeurl"] != null ? result.Entities[0].GetAttributeValue<string>("relativeurl") : "";
                }
            }

            this.RelativeURL.Set(executionContext, url);

        }
    }
}

